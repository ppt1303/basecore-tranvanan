using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BaseCore.APIService.Controllers.Admin
{
    internal static class ImageStorageHelper
    {
        private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg",
            ".jpeg",
            ".png",
            ".gif",
            ".webp",
            ".avif"
        };

        public static string GetUploadFolder(IWebHostEnvironment env, string relativeFolder)
        {
            var webRootPath = env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot");
            var folder = Path.Combine(webRootPath, relativeFolder);

            Directory.CreateDirectory(folder);
            return folder;
        }

        public static async Task<string> SaveImageAsync(IFormFile file, string folder, string requestPath)
        {
            if (file == null || file.Length <= 0)
            {
                throw new InvalidOperationException("File không hợp lệ");
            }

            var extension = Path.GetExtension(file.FileName);
            if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
            {
                throw new InvalidOperationException("Chỉ hỗ trợ file ảnh jpg, jpeg, png, gif, webp, avif");
            }

            var fileName = $"{Guid.NewGuid()}{extension}";
            var path = Path.Combine(folder, fileName);

            using var stream = new FileStream(path, FileMode.Create);
            await file.CopyToAsync(stream);

            return $"{requestPath.TrimEnd('/')}/{fileName}";
        }

        public static string? ToPublicUrl(HttpRequest request, string? url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return url;
            }

            if (Uri.TryCreate(url, UriKind.Absolute, out var absoluteUrl))
            {
                if (!absoluteUrl.LocalPath.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
                {
                    return url;
                }

                url = absoluteUrl.LocalPath;
            }

            if (!url.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
            {
                return url;
            }

            var configuredBaseUrl = request.HttpContext.RequestServices.GetService<IConfiguration>()?["PublicBaseUrl"];
            if (!string.IsNullOrWhiteSpace(configuredBaseUrl))
            {
                return $"{configuredBaseUrl.TrimEnd('/')}/{url.TrimStart('/')}";
            }

            var scheme = GetForwardedHeader(request, "X-Forwarded-Proto") ?? request.Scheme;
            var host = GetForwardedHeader(request, "X-Forwarded-Host") ?? request.Host.Value;
            if (string.IsNullOrWhiteSpace(host))
            {
                return url;
            }

            var prefix = GetForwardedHeader(request, "X-Forwarded-Prefix");
            var baseUrl = $"{scheme}://{host}";
            if (!string.IsNullOrWhiteSpace(prefix))
            {
                baseUrl = $"{baseUrl}{prefix.TrimEnd('/')}";
            }

            return $"{baseUrl.TrimEnd('/')}/{url.TrimStart('/')}";
        }

        public static string? NormalizeStoredUrl(string? url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return url;
            }

            if (Uri.TryCreate(url, UriKind.Absolute, out var absoluteUrl) &&
                absoluteUrl.LocalPath.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
            {
                return absoluteUrl.LocalPath;
            }

            return url;
        }

        public static void DeleteFile(IWebHostEnvironment env, string? url)
        {
            var storedUrl = NormalizeStoredUrl(url);
            if (string.IsNullOrWhiteSpace(storedUrl) || !storedUrl.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var webRootPath = env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot");
            var rootPath = Path.GetFullPath(webRootPath);
            if (!rootPath.EndsWith(Path.DirectorySeparatorChar))
            {
                rootPath += Path.DirectorySeparatorChar;
            }

            var path = Path.GetFullPath(Path.Combine(rootPath, storedUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar)));
            if (!path.StartsWith(rootPath, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        private static string? GetForwardedHeader(HttpRequest request, string headerName)
        {
            var value = request.Headers[headerName].FirstOrDefault();
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            return value.Split(',')[0].Trim();
        }
    }
}
