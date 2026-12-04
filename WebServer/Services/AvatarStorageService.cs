using Microsoft.Extensions.Options;
using WebServer.Model;

namespace WebServer.Services
{
    public sealed record AvatarFileInfo(string FullPath, string ContentType, DateTimeOffset LastModified);

    public sealed class AvatarStorageService
    {
        private static readonly string[] SupportedExtensions = [".webp", ".jpg"];

        private readonly string baseDir;

        public AvatarStorageService(IOptions<StorageOptions> options)
        {
            string configuredDir = string.IsNullOrWhiteSpace(options.Value.AvatarDir)
                ? Path.Combine(AppContext.BaseDirectory, "data", "avatars")
                : options.Value.AvatarDir;

            // Normalize with trailing separator so StartsWith checks cannot be bypassed
            // (e.g., preventing "/var/avatars-secret" from matching "/var/avatars")
            baseDir = Path.GetFullPath(options.Value.AvatarDir)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
        }

        public string GetSafeFilePath(string fileName)
        {
            // Strip any directory components from the requested file name
            string cleanName = Path.GetFileName(fileName);
            if(string.IsNullOrWhiteSpace(cleanName))
            {
                throw new ArgumentException("Invalid file name.", nameof(fileName));
            }

            string fullPath = Path.GetFullPath(Path.Combine(baseDir, cleanName));

            if(!fullPath.StartsWith(baseDir, StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException("Path traversal attempt detected.");
            }

            return fullPath;
        }

        public AvatarFileInfo? GetAvatar(long userId)
        {
            foreach(string ext in SupportedExtensions)
            {
                string path = GetSafeFilePath($"{userId}{ext}");
                if(!File.Exists(path))
                {
                    continue;
                }

                string contentType = ext == ".webp" ? "image/webp" : "image/jpeg";
                DateTimeOffset modified = new(File.GetLastWriteTimeUtc(path));
                return new AvatarFileInfo(path, contentType, modified);
            }

            return null;
        }

        public async Task SaveAvatarAsync(long userId, byte[] data, string extension)
        {
            if(!SupportedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Unsupported avatar extension.", nameof(extension));
            }

            Directory.CreateDirectory(baseDir);

            string tempPath = GetSafeFilePath($"{userId}.{Guid.NewGuid():N}.tmp");
            string targetPath = GetSafeFilePath($"{userId}{extension.ToLowerInvariant()}");

            try
            {
                await File.WriteAllBytesAsync(tempPath, data);
                DeleteAvatar(userId);
                File.Move(tempPath, targetPath, overwrite: true);
            }
            finally
            {
                if(File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
        }

        public void DeleteAvatar(long userId)
        {
            foreach(string ext in SupportedExtensions)
            {
                string path = GetSafeFilePath($"{userId}{ext}");
                if(File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        }
    }
}