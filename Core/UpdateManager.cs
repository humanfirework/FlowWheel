using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace FlowWheel.Core
{
    public static class UpdateManager
    {
        private const string GITHUB_API_URL = "https://api.github.com/repos/humanfirework/FlowWheel/releases/latest";
        private const string PreferredAssetName = "FlowWheel-Windows-x64.zip";
        private const int DownloadBufferSize = 81920;

        private static readonly HttpClient _http = CreateHttpClient();
        private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

        public enum UpdateFailure
        {
            None,
            Forbidden,
            RateLimited,
            InvalidResponse,
            Draft,
            InvalidTag,
            Canceled,
            Timeout,
            RequestFailed
        }

        public sealed class UpdateCheckResult
        {
            public bool HasUpdate { get; init; }
            public string LatestTag { get; init; } = "";
            public Version? LatestVersion { get; init; }
            public Version CurrentVersion { get; init; } = new Version(1, 0, 0);
            public string AssetName { get; init; } = "";
            public long AssetSize { get; init; }
            /// <summary>GitHub asset digest, e.g. "sha256:ab12…". Empty on older releases.</summary>
            public string AssetDigest { get; init; } = "";
            public string AssetDownloadUrl { get; init; } = "";
            public string ReleasePageUrl { get; init; } = "";
            public string ReleaseNotes { get; init; } = "";
            // Core returns a language-neutral failure kind. The UI owns localized wording.
            public UpdateFailure Failure { get; init; } = UpdateFailure.None;
            public string ErrorDetail { get; init; } = "";
        }

        public readonly record struct UpdateDownloadProgress(long BytesReceived, long TotalBytes, double BytesPerSecond)
        {
            public double Fraction => TotalBytes > 0 ? Math.Clamp(BytesReceived / (double)TotalBytes, 0.0, 1.0) : 0.0;
        }

        /// <summary>The staged FlowWheel.exe reports a different version than the release tag.</summary>
        public sealed class UpdateVersionMismatchException : IOException
        {
            public UpdateVersionMismatchException(string message) : base(message) { }
        }

        private sealed class GitHubRelease
        {
            [JsonPropertyName("tag_name")]
            public string TagName { get; set; } = "";

            [JsonPropertyName("html_url")]
            public string HtmlUrl { get; set; } = "";
            
            [JsonPropertyName("body")]
            public string Body { get; set; } = "";

            [JsonPropertyName("draft")]
            public bool Draft { get; set; }

            [JsonPropertyName("assets")]
            public GitHubAsset[]? Assets { get; set; }
        }

        private sealed class GitHubAsset
        {
            [JsonPropertyName("name")]
            public string Name { get; set; } = "";

            [JsonPropertyName("size")]
            public long Size { get; set; }

            [JsonPropertyName("digest")]
            public string? Digest { get; set; }

            [JsonPropertyName("browser_download_url")]
            public string BrowserDownloadUrl { get; set; } = "";
        }

        public static async Task<UpdateCheckResult> CheckForUpdatesAsync(CancellationToken ct = default)
        {
            var current = GetCurrentVersion();

            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Get, GITHUB_API_URL);
                using var resp = await _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);

                if (resp.StatusCode == HttpStatusCode.Forbidden)
                {
                    return new UpdateCheckResult
                    {
                        CurrentVersion = current,
                        Failure = UpdateFailure.Forbidden
                    };
                }

                if ((int)resp.StatusCode == 429)
                {
                    return new UpdateCheckResult
                    {
                        CurrentVersion = current,
                        Failure = UpdateFailure.RateLimited
                    };
                }

                resp.EnsureSuccessStatusCode();

                var json = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                var release = JsonSerializer.Deserialize<GitHubRelease>(json, JsonOptions);

                if (release == null)
                {
                    return new UpdateCheckResult { CurrentVersion = current, Failure = UpdateFailure.InvalidResponse };
                }

                if (release.Draft)
                {
                    return new UpdateCheckResult { CurrentVersion = current, Failure = UpdateFailure.Draft };
                }

                var latestTag = (release.TagName ?? "").Trim();
                if (!TryParseVersionFromTag(latestTag, out var latestVer))
                {
                    return new UpdateCheckResult
                    {
                        CurrentVersion = current,
                        LatestTag = latestTag,
                        ReleasePageUrl = release.HtmlUrl ?? "",
                        ReleaseNotes = release.Body ?? "",
                        Failure = UpdateFailure.InvalidTag
                    };
                }

                var asset = FindPreferredAsset(release.Assets);
                var hasUpdate = latestVer > current;

                return new UpdateCheckResult
                {
                    HasUpdate = hasUpdate,
                    LatestTag = latestTag,
                    LatestVersion = latestVer,
                    CurrentVersion = current,
                    AssetName = asset?.Name ?? "",
                    AssetSize = asset?.Size ?? 0,
                    AssetDigest = asset?.Digest ?? "",
                    AssetDownloadUrl = asset?.BrowserDownloadUrl ?? "",
                    ReleasePageUrl = release.HtmlUrl ?? "",
                    ReleaseNotes = release.Body ?? ""
                };
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return new UpdateCheckResult { CurrentVersion = current, Failure = UpdateFailure.Canceled };
            }
            catch (OperationCanceledException)
            {
                // HttpClient reports its ten-second Timeout as a cancellation with no user
                // cancellation requested. Do not tell the user that they canceled the check.
                return new UpdateCheckResult { CurrentVersion = current, Failure = UpdateFailure.Timeout };
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Update check failed: {ex}");
                return new UpdateCheckResult
                {
                    CurrentVersion = current,
                    Failure = UpdateFailure.RequestFailed,
                    ErrorDetail = ex.Message
                };
            }
        }

        private static HttpClient CreateHttpClient()
        {
            var handler = new HttpClientHandler
            {
                AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate
            };

            var client = new HttpClient(handler)
            {
                Timeout = TimeSpan.FromSeconds(10)
            };

            client.DefaultRequestHeaders.UserAgent.Clear();
            client.DefaultRequestHeaders.UserAgent.ParseAdd("FlowWheel-Updater");

            client.DefaultRequestHeaders.Accept.Clear();
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            client.DefaultRequestHeaders.TryAddWithoutValidation("X-GitHub-Api-Version", "2022-11-28");

            return client;
        }

        private static Version GetCurrentVersion()
        {
            var v = Assembly.GetEntryAssembly()?.GetName().Version
                    ?? Assembly.GetExecutingAssembly().GetName().Version;
            return v ?? new Version(1, 0, 0);
        }

        private static bool TryParseVersionFromTag(string tag, out Version version)
        {
            version = new Version(1, 0, 0);
            if (string.IsNullOrWhiteSpace(tag)) return false;

            var s = tag.Trim();
            if (s.StartsWith("v", StringComparison.OrdinalIgnoreCase))
                s = s.Substring(1);

            var dash = s.IndexOf('-');
            if (dash >= 0)
                s = s.Substring(0, dash);

            if (Version.TryParse(s, out var parsed) && parsed != null)
            {
                version = parsed;
                return true;
            }

            // Accept single-segment tags such as "v2" (Version.TryParse needs major.minor).
            if (int.TryParse(s, out int major) && major >= 0)
            {
                version = new Version(major, 0, 0);
                return true;
            }

            return false;
        }

        private static GitHubAsset? FindPreferredAsset(GitHubAsset[]? assets)
        {
            if (assets == null || assets.Length == 0) return null;

            foreach (var a in assets)
            {
                if (a?.Name == null) continue;
                if (a.Name.Equals(PreferredAssetName, StringComparison.OrdinalIgnoreCase))
                    return a;
            }

            foreach (var a in assets)
            {
                if (a?.Name == null) continue;
                if (a.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                    return a;
            }

            return assets[0];
        }

        private static HttpClient CreateDownloadClient()
        {
            var handler = new HttpClientHandler
            {
                AllowAutoRedirect = true,
                AutomaticDecompression = DecompressionMethods.None
            };
            var client = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
            client.DefaultRequestHeaders.UserAgent.Clear();
            client.DefaultRequestHeaders.UserAgent.ParseAdd("FlowWheel-Updater");
            client.DefaultRequestHeaders.Accept.Clear();
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/octet-stream"));
            return client;
        }

        /// <summary>
        /// Streams the preferred release zip into <paramref name="destinationZipPath"/>. The file is
        /// written to a ".part" sibling first so an interrupted download never looks complete.
        /// </summary>
        public static async Task DownloadUpdateAsync(UpdateCheckResult result, string destinationZipPath,
            IProgress<UpdateDownloadProgress>? progress, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(result.AssetDownloadUrl))
                throw new InvalidOperationException("Release has no downloadable asset.");
            if (!Uri.TryCreate(result.AssetDownloadUrl, UriKind.Absolute, out var uri)
                || !uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Update download URL must use HTTPS.");

            string? directory = Path.GetDirectoryName(destinationZipPath);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

            string partPath = destinationZipPath + ".part";
            try
            {
                using var client = CreateDownloadClient();
                using var response = await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
                response.EnsureSuccessStatusCode();

                long total = response.Content.Headers.ContentLength ?? result.AssetSize;
                await using var input = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
                await using (var output = new FileStream(partPath, FileMode.Create, FileAccess.Write, FileShare.None, DownloadBufferSize, useAsync: true))
                {
                    var buffer = new byte[DownloadBufferSize];
                    long received = 0;
                    var stopwatch = Stopwatch.StartNew();
                    long lastReportMs = -200;
                    int read;
                    while ((read = await input.ReadAsync(buffer.AsMemory(0, buffer.Length), ct).ConfigureAwait(false)) > 0)
                    {
                        await output.WriteAsync(buffer.AsMemory(0, read), ct).ConfigureAwait(false);
                        received += read;
                        long nowMs = stopwatch.ElapsedMilliseconds;
                        if (progress != null && (nowMs - lastReportMs >= 100 || (total > 0 && received >= total)))
                        {
                            lastReportMs = nowMs;
                            double seconds = Math.Max(0.001, stopwatch.Elapsed.TotalSeconds);
                            progress.Report(new UpdateDownloadProgress(received, total, received / seconds));
                        }
                    }
                    await output.FlushAsync(ct).ConfigureAwait(false);
                    if (total > 0 && received != total)
                        throw new IOException($"Incomplete download: {received} of {total} bytes.");
                }

                ct.ThrowIfCancellationRequested();
                File.Move(partPath, destinationZipPath, overwrite: true);
            }
            catch
            {
                try { if (File.Exists(partPath)) File.Delete(partPath); } catch { }
                throw;
            }
        }

        public static string ComputeSha256Hex(string filePath)
        {
            using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, DownloadBufferSize, FileOptions.SequentialScan);
            return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
        }

        /// <summary>True when the file's SHA-256 equals the GitHub asset digest ("sha256:…").</summary>
        public static bool VerifySha256(string filePath, string? expectedDigest, out string actualHex)
        {
            actualHex = ComputeSha256Hex(filePath);
            if (string.IsNullOrWhiteSpace(expectedDigest)) return false;
            string expected = expectedDigest.Trim();
            if (expected.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
                expected = expected.Substring("sha256:".Length);
            return expected.Length == 64 && actualHex.Equals(expected, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Extracts FlowWheel.exe (and app.ico when present) from the release zip into
        /// <c>{updateRoot}/staged</c>. Other archive entries, including any crafted paths, are ignored.
        /// </summary>
        public static StagedUpdate StageUpdate(string zipPath, string updateRoot, Version? expectedVersion = null)
        {
            string stagingDir = Path.Combine(updateRoot, "staged");
            if (Directory.Exists(stagingDir)) Directory.Delete(stagingDir, recursive: true);
            Directory.CreateDirectory(stagingDir);

            bool sawExe = false;
            using (var archive = ZipFile.OpenRead(zipPath))
            {
                foreach (var entry in archive.Entries)
                {
                    if (string.IsNullOrEmpty(entry.Name)) continue;
                    bool isExe = entry.Name.Equals("FlowWheel.exe", StringComparison.OrdinalIgnoreCase);
                    bool isIcon = entry.Name.Equals("app.ico", StringComparison.OrdinalIgnoreCase);
                    if (!isExe && !isIcon) continue;

                    entry.ExtractToFile(Path.Combine(stagingDir, entry.Name), overwrite: true);
                    if (isExe) sawExe = true;
                }
            }

            if (!sawExe) throw new InvalidDataException("FlowWheel.exe is missing from the update package.");
            string stagedExe = Path.Combine(stagingDir, "FlowWheel.exe");
            if (new FileInfo(stagedExe).Length == 0) throw new InvalidDataException("FlowWheel.exe in the update package is empty.");

            if (expectedVersion != null)
            {
                // Published single-file builds carry FileVersion. Debug apphost stubs (or a
                // malformed test fixture) may not expose one, so the check is best effort and
                // only rejects when a parseable version exists and disagrees with the tag.
                try
                {
                    var info = FileVersionInfo.GetVersionInfo(stagedExe);
                    if (Version.TryParse(info.FileVersion?.Split(' ')[0], out var stagedVersion))
                    {
                        var want = new Version(expectedVersion.Major, expectedVersion.Minor, Math.Max(0, expectedVersion.Build));
                        var got = new Version(stagedVersion.Major, stagedVersion.Minor, Math.Max(0, stagedVersion.Build));
                        if (got != want)
                            throw new UpdateVersionMismatchException($"Expected v{want} but the package contains v{got}.");
                    }
                }
                catch (UpdateVersionMismatchException)
                {
                    throw;
                }
                catch
                {
                    // Version metadata unavailable; package structure was already validated above.
                }
            }

            return new StagedUpdate
            {
                StagingDirectory = stagingDir,
                InstallDirectory = UpdateInstaller.GetInstallDirectory(),
                UpdateRoot = updateRoot,
                VersionTag = expectedVersion == null
                    ? ""
                    : $"v{expectedVersion.Major}.{expectedVersion.Minor}.{Math.Max(0, expectedVersion.Build)}"
            };
        }
    }
}
