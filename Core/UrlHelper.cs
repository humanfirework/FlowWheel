using System;
using System.Diagnostics;

namespace FlowWheel.Core
{
    /// <summary>
    /// Central safe launcher for external links. Only http/https URLs may be opened;
    /// release notes and GitHub API payloads are remote content, so never hand an
    /// arbitrary scheme (file:, javascript:, ms-settings: ...) to ShellExecute.
    /// </summary>
    public static class UrlHelper
    {
        public static bool IsSafeHttpUrl(string? url, bool httpsOnly = false)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;
            if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri)) return false;
            if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) return false;
            if (httpsOnly && uri.Scheme != Uri.UriSchemeHttps) return false;
            return true;
        }

        public static bool OpenExternal(string? url, bool httpsOnly = false)
        {
            if (!IsSafeHttpUrl(url, httpsOnly)) return false;
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = url!.Trim(),
                    UseShellExecute = true
                });
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}