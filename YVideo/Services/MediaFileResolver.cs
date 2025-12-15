using System.IO;

namespace YVideo.Services
{
    public static class MediaFileResolver
    {
        private static readonly string[] VideoExtensions =
        {
            ".mkv", ".mp4", ".avi", ".mov", ".wmv", ".m4v"
        };

        public static bool IsAvailable(string? path)
        {
            if (string.IsNullOrWhiteSpace(path)) return false;
            return File.Exists(path) || Directory.Exists(path);
        }

        public static string? ResolveMainVideoFile(string? path)
        {
            if (string.IsNullOrWhiteSpace(path)) return null;

            if (File.Exists(path))
                return path;

            if (!Directory.Exists(path))
                return null;

            var candidates = Directory.EnumerateFiles(path, "*.*", SearchOption.TopDirectoryOnly)
                .Where(f => VideoExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
                .Where(f => !Path.GetFileName(f).ToLowerInvariant().Contains("sample"))
                .OrderBy(f => f.Length)
                .ToList();

            if (candidates.Count == 0)
            {
                candidates = Directory.EnumerateFiles(path, "*.*", SearchOption.TopDirectoryOnly)
                    .Where(f => VideoExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
                    .OrderBy(f => f.Length)
                    .ToList();
            }

            return candidates.FirstOrDefault();
        }
    }
}
