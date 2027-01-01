using System;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace FlowWheel.Core
{
    /// <summary>A release package unpacked into a staging folder, ready to replace the running app.</summary>
    public sealed class StagedUpdate
    {
        public string StagingDirectory { get; init; } = "";
        public string InstallDirectory { get; init; } = "";
        public string UpdateRoot { get; init; } = "";
        public string VersionTag { get; init; } = "";
    }

    /// <summary>
    /// In-app replacement helper. A running exe cannot overwrite itself, so a small hidden
    /// PowerShell script waits for this process to exit, copies the staged FlowWheel.exe /
    /// app.ico over the install folder (keeping a backup it restores if the copy fails) and
    /// relaunches the app. The script lives in %TEMP% so the update folder can be removed
    /// after a successful copy.
    /// </summary>
    public static class UpdateInstaller
    {
        public static string GetInstallDirectory()
        {
            string? processPath = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(processPath))
            {
                string? dir = Path.GetDirectoryName(processPath);
                if (!string.IsNullOrEmpty(dir)) return dir;
            }
            return AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }

        /// <summary>%LOCALAPPDATA%\FlowWheel\Updates\&lt;tag&gt; with tag characters made safe for a folder name.</summary>
        public static string GetUpdateRoot(string tag)
        {
            string safe = (tag ?? "").Trim();
            foreach (char invalid in Path.GetInvalidFileNameChars())
                safe = safe.Replace(invalid, '_');
            while (safe.Contains("..", StringComparison.Ordinal))
                safe = safe.Replace("..", "_");
            safe = safe.Trim().TrimEnd('.');
            if (safe.Length == 0) safe = "latest";
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "FlowWheel", "Updates", safe);
        }

        /// <summary>Probes the install folder before a download starts so permission problems fail early.</summary>
        public static bool TryEnsureDirectoryWritable(string directory, out string error)
        {
            error = "";
            try
            {
                if (string.IsNullOrWhiteSpace(directory))
                {
                    error = "Install directory is empty.";
                    return false;
                }
                string probe = Path.Combine(directory, ".flowwheel-write-test-" + Guid.NewGuid().ToString("N"));
                using (File.Create(probe, 1, FileOptions.DeleteOnClose)) { }
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static string PsQuote(string value) => "'" + value.Replace("'", "''") + "'";

        /// <summary>Pure text builder so the generated helper can be asserted in headless checks.</summary>
        public static string BuildApplyScript(StagedUpdate staged, int targetPid)
        {
            string template = """
$ErrorActionPreference = 'Stop'
$targetPid = __PID__
$src = __SRC__
$dst = __DST__
$updateRoot = __ROOT__
$log = Join-Path $env:TEMP 'FlowWheel-update.log'
$bak = Join-Path $dst 'FlowWheel.exe.bak'
$exitCode = 0
try {
    # Wait for the old FlowWheel process to release its exe (max 60 s).
    $deadline = (Get-Date).AddSeconds(60)
    while ((Get-Process -Id $targetPid -ErrorAction SilentlyContinue) -and ((Get-Date) -lt $deadline)) { Start-Sleep -Milliseconds 200 }
    Start-Sleep -Milliseconds 400

    $exeDst = Join-Path $dst 'FlowWheel.exe'
    $exeSrc = Join-Path $src 'FlowWheel.exe'
    $icoSrc = Join-Path $src 'app.ico'

    if (Test-Path -LiteralPath $exeDst) { Copy-Item -LiteralPath $exeDst -Destination $bak -Force }
    Copy-Item -LiteralPath $exeSrc -Destination $exeDst -Force
    if (Test-Path -LiteralPath $icoSrc) { Copy-Item -LiteralPath $icoSrc -Destination (Join-Path $dst 'app.ico') -Force }
    Remove-Item -LiteralPath $bak -Force -ErrorAction SilentlyContinue

    Start-Process -FilePath $exeDst -WorkingDirectory $dst
    Start-Sleep -Milliseconds 400
    Remove-Item -LiteralPath $updateRoot -Recurse -Force -ErrorAction SilentlyContinue
} catch {
    $exitCode = 1
    try { Add-Content -LiteralPath $log -Value ("[{0}] update failed: {1}" -f (Get-Date -Format o), $_.Exception.Message) } catch { }
    try {
        if (Test-Path -LiteralPath $bak) {
            Copy-Item -LiteralPath $bak -Destination (Join-Path $dst 'FlowWheel.exe') -Force
            Remove-Item -LiteralPath $bak -Force -ErrorAction SilentlyContinue
        }
        $exeDst = Join-Path $dst 'FlowWheel.exe'
        if (Test-Path -LiteralPath $exeDst) { Start-Process -FilePath $exeDst -WorkingDirectory $dst }
    } catch { }
} finally {
    Remove-Item -LiteralPath $MyInvocation.MyCommand.Path -Force -ErrorAction SilentlyContinue
}
exit $exitCode
""";
            return template
                .Replace("__PID__", targetPid.ToString(System.Globalization.CultureInfo.InvariantCulture))
                .Replace("__SRC__", PsQuote(staged.StagingDirectory))
                .Replace("__DST__", PsQuote(staged.InstallDirectory))
                .Replace("__ROOT__", PsQuote(staged.UpdateRoot))
                .Replace("\r\n", "\n").Replace("\n", "\r\n");
        }

        public static string CreateApplyScript(StagedUpdate staged, int targetPid)
        {
            string scriptPath = Path.Combine(Path.GetTempPath(),
                $"FlowWheel-apply-{targetPid}-{DateTime.UtcNow.Ticks}.ps1");
            // UTF-8 with BOM: Windows PowerShell 5.1 misreads non-ASCII paths otherwise.
            File.WriteAllText(scriptPath, BuildApplyScript(staged, targetPid),
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
            return scriptPath;
        }

        /// <summary>Starts the detached helper. The caller must exit promptly so the exe unlocks.</summary>
        public static void LaunchApplyScript(StagedUpdate staged, int targetPid)
        {
            string scriptPath = CreateApplyScript(staged, targetPid);
            string powershell = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.System),
                @"WindowsPowerShell\v1.0\powershell.exe");
            if (!File.Exists(powershell)) powershell = "powershell.exe";

            var psi = new ProcessStartInfo
            {
                FileName = powershell,
                Arguments = $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -WindowStyle Hidden -File \"{scriptPath}\"",
                WorkingDirectory = Directory.Exists(staged.InstallDirectory) ? staged.InstallDirectory : Path.GetTempPath(),
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden
            };
            Process.Start(psi);
        }
    }
}
