using System;
using System.Text.RegularExpressions;

namespace CardboardXR.Demos.LivingRoom
{
    public static class YouTubeLink
    {
        static readonly Regex k_Id = new("^[A-Za-z0-9_-]{6,20}$", RegexOptions.CultureInvariant);

        public static bool TryEmbedUrl(string input, out string embedUrl)
        {
            embedUrl = null;
            if (!Uri.TryCreate(input?.Trim(), UriKind.Absolute, out var uri))
                return false;
            var host = uri.Host.ToLowerInvariant();
            string id = null;
            if (host is "youtu.be" or "www.youtu.be")
                id = uri.AbsolutePath.Trim('/').Split('/')[0];
            else if (host is "youtube.com" or "www.youtube.com" or "m.youtube.com")
            {
                var parts = uri.AbsolutePath.Trim('/').Split('/');
                if (uri.AbsolutePath.Equals("/watch", StringComparison.OrdinalIgnoreCase))
                {
                    foreach (var item in uri.Query.TrimStart('?').Split('&'))
                    {
                        var pair = item.Split('=', 2);
                        if (pair.Length == 2 && pair[0] == "v")
                            id = Uri.UnescapeDataString(pair[1]);
                    }
                }
                else if (parts.Length >= 2 && parts[0] is "embed" or "shorts" or "live")
                    id = parts[1];
            }
            if (string.IsNullOrEmpty(id) || !k_Id.IsMatch(id))
                return false;
            embedUrl = $"https://www.youtube.com/embed/{id}?playsinline=1&autoplay=1";
            return true;
        }
    }
}
