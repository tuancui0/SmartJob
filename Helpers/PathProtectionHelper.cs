using System;
using System.IO;
using System.Text.RegularExpressions;

namespace api.Helpers
{
    /// <summary>
    /// Helper class để bảo vệ đường dẫn khỏi các tấn công path traversal và các lỗ hổng bảo mật liên quan
    /// </summary>
    public static class PathProtectionHelper
    {
        /// <summary>
        /// Kiểm tra và xác thực đường dẫn an toàn
        /// </summary>
        /// <param name="inputPath">Đường dẫn cần kiểm tra</param>
        /// <param name="basePath">Đường dẫn gốc/thư mục được phép</param>
        /// <returns>True nếu đường dẫn an toàn, False nếu không</returns>
        public static bool IsPathSafe(string? inputPath, string basePath)
        {
            // Kiểm tra null/empty
            if (string.IsNullOrWhiteSpace(inputPath) || string.IsNullOrWhiteSpace(basePath))
                return false;

            try
            {
                // Chuẩn hóa đường dẫn
                var fullBasePath = Path.GetFullPath(basePath);
                var fullInputPath = Path.GetFullPath(Path.Combine(basePath, inputPath));

                // Kiểm tra xem đường dẫn đầu vào có nằm trong đường dẫn gốc không
                if (!fullInputPath.StartsWith(fullBasePath, StringComparison.OrdinalIgnoreCase))
                    return false;

                // Kiểm tra các ký tự không hợp lệ
                if (ContainsInvalidPathCharacters(inputPath))
                    return false;

                // Kiểm tra path traversal patterns
                if (ContainsPathTraversalPattern(inputPath))
                    return false;

                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Kiểm tra URL/đường dẫn có chứa ký tự không hợp lệ không
        /// </summary>
        /// <param name="path">Đường dẫn cần kiểm tra</param>
        /// <returns>True nếu chứa ký tự không hợp lệ</returns>
        public static bool ContainsInvalidPathCharacters(string? path)
        {
            if (string.IsNullOrEmpty(path))
                return false;

            var invalidChars = new[] { '<', '>', '"', '|', '\0', '\x1f' };
            return path.IndexOfAny(invalidChars) >= 0;
        }

        /// <summary>
        /// Kiểm tra xem đường dẫn có chứa path traversal pattern không (../,..\\,etc)
        /// </summary>
        /// <param name="path">Đường dẫn cần kiểm tra</param>
        /// <returns>True nếu chứa pattern nguy hiểm</returns>
        public static bool ContainsPathTraversalPattern(string? path)
        {
            if (string.IsNullOrEmpty(path))
                return false;

            // Kiểm tra các pattern nguy hiểm
            var dangerousPatterns = new[]
            {
                "..",
                "~",
                "%2e%2e",  // URL encoded ..
                "..%2f",   // URL encoded ../
                "..%5c",   // URL encoded ..\
                "%252e%252e" // Double URL encoded ..
            };

            var lowerPath = path.ToLower().Replace("\\", "/");

            foreach (var pattern in dangerousPatterns)
            {
                if (lowerPath.Contains(pattern))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Chuẩn hóa và bảo vệ đường dẫn file
        /// </summary>
        /// <param name="filePath">Đường dẫn file cần bảo vệ</param>
        /// <param name="basePath">Thư mục gốc được phép</param>
        /// <returns>Đường dẫn an toàn sau chuẩn hóa, hoặc null nếu không an toàn</returns>
        public static string? SafeNormalizePath(string? filePath, string basePath)
        {
            if (!IsPathSafe(filePath, basePath))
                return null;

            try
            {
                var fullPath = Path.GetFullPath(Path.Combine(basePath, filePath));
                return fullPath;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// Kiểm tra một URL/đường dẫn action có an toàn không
        /// </summary>
        /// <param name="url">URL/đường dẫn cần kiểm tra</param>
        /// <returns>True nếu URL khả dụng an toàn</returns>
        public static bool IsUrlSafe(string? url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return false;

            // URL phải bắt đầu bằng / hoặc là relative path
            if (!url.StartsWith("/") && !url.StartsWith("~/") && !url.StartsWith("./"))
                return false;

            // Kiểm tra các protocol nguy hiểm (javascript:, data:, etc)
            var dangerousProtocols = new[] { "javascript:", "data:", "vbscript:", "file:", "about:" };
            var lowerUrl = url.ToLower();

            foreach (var protocol in dangerousProtocols)
            {
                if (lowerUrl.Contains(protocol))
                    return false;
            }

            // Kiểm tra path traversal
            if (ContainsPathTraversalPattern(url))
                return false;

            return true;
        }

        /// <summary>
        /// Kiểm tra file extension có được phép không
        /// </summary>
        /// <param name="filePath">Đường dẫn file</param>
        /// <param name="allowedExtensions">Danh sách extension được phép (với dấu chấm, ví dụ: ".pdf", ".docx")</param>
        /// <returns>True nếu extension hợp lệ</returns>
        public static bool IsFileExtensionAllowed(string? filePath, params string[] allowedExtensions)
        {
            if (string.IsNullOrEmpty(filePath))
                return false;

            var extension = Path.GetExtension(filePath).ToLower();

            foreach (var allowed in allowedExtensions)
            {
                if (extension.Equals(allowed.ToLower()))
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Tạo đường dẫn an toàn cho file upload
        /// </summary>
        /// <param name="fileName">Tên file gốc</param>
        /// <param name="uploadDirectory">Thư mục upload</param>
        /// <returns>Đường dẫn an toàn cho lưu file</returns>
        public static string? GenerateSafeFileName(string? fileName, string uploadDirectory)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                return null;

            try
            {
                // Loại bỏ các ký tự không hợp lệ từ tên file
                var invalidChars = Path.GetInvalidFileNameChars();
                var safeName = new string(fileName.Where(c => !invalidChars.Contains(c)).ToArray());

                if (string.IsNullOrWhiteSpace(safeName))
                    return null;

                // Thêm timestamp để tránh trùng tên
                var extension = Path.GetExtension(safeName);
                var nameWithoutExt = Path.GetFileNameWithoutExtension(safeName);
                var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                var newFileName = $"{nameWithoutExt}_{timestamp}{extension}";

                var fullPath = Path.Combine(uploadDirectory, newFileName);

                // Kiểm tra cuối cùng để đảm bảo an toàn
                if (!IsPathSafe(newFileName, uploadDirectory))
                    return null;

                return newFileName;
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
