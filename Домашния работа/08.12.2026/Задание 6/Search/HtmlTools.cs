using System;
using System.Collections.Generic;
using System.Net;
using System.Text.RegularExpressions;

namespace Module5.Search
{
    // Разбор HTML: текст без тегов, ссылки и фрагмент вокруг совпадения.
    public static class HtmlTools
    {
        static readonly Regex ScriptStyle = new Regex(@"<(script|style)[^>]*>.*?</\1>", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        static readonly Regex Tags = new Regex(@"<[^>]+>", RegexOptions.Singleline);
        static readonly Regex Spaces = new Regex(@"\s+");
        static readonly Regex LinkRegex = new Regex(@"href\s*=\s*(?:""([^""]*)""|'([^']*)'|([^\s>]+))", RegexOptions.IgnoreCase);

        static readonly string[] SkipExtensions = new string[]
        {
            ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".ico", ".svg",
            ".css", ".js", ".zip", ".rar", ".7z", ".pdf", ".doc", ".docx",
            ".xls", ".xlsx", ".ppt", ".pptx", ".mp3", ".mp4", ".avi", ".exe"
        };

        public static string ToText(string html)
        {
            string text = ScriptStyle.Replace(html, " ");
            text = Tags.Replace(text, " ");
            text = WebUtility.HtmlDecode(text);
            text = Spaces.Replace(text, " ");

            return text.Trim();
        }

        public static string Snippet(string text, int index, int length)
        {
            int start = Math.Max(0, index - 120);
            int end = Math.Min(text.Length, index + length + 120);
            string snippet = text.Substring(start, end - start).Trim();

            if (start > 0)
            {
                snippet = "…" + snippet;
            }

            if (end < text.Length)
            {
                snippet = snippet + "…";
            }

            return snippet;
        }

        // Ссылки только на том же сайте и только http/https.
        public static List<string> ExtractLinks(string html, string pageUrl, string host)
        {
            List<string> links = new List<string>();
            HashSet<string> unique = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            Uri baseUri;
            if (!Uri.TryCreate(pageUrl, UriKind.Absolute, out baseUri))
            {
                return links;
            }

            foreach (Match match in LinkRegex.Matches(html))
            {
                string href = match.Groups[1].Success ? match.Groups[1].Value
                            : match.Groups[2].Success ? match.Groups[2].Value
                            : match.Groups[3].Value;

                href = WebUtility.HtmlDecode(href).Trim();

                if (href.Length == 0 || href.StartsWith("#") ||
                    href.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) ||
                    href.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase) ||
                    href.StartsWith("tel:", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                Uri absolute;
                if (!Uri.TryCreate(baseUri, href, out absolute))
                {
                    continue;
                }

                if (absolute.Scheme != Uri.UriSchemeHttp && absolute.Scheme != Uri.UriSchemeHttps)
                {
                    continue;
                }

                if (!string.Equals(absolute.Host, host, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (HasSkippedExtension(absolute.AbsolutePath))
                {
                    continue;
                }

                string clean = absolute.GetLeftPart(UriPartial.Query);

                if (unique.Add(clean))
                {
                    links.Add(clean);
                }
            }

            return links;
        }

        static bool HasSkippedExtension(string path)
        {
            string lower = path.ToLowerInvariant();

            foreach (string extension in SkipExtensions)
            {
                if (lower.EndsWith(extension))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
