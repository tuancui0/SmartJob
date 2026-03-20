using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using api.Data;
using api.DTOs.CV;
using api.Interfaces;
using api.Models;

namespace api.Services
{
    public class CvService : ICvService
    {
        private readonly ApplicationDBContext _context;
        private readonly string _uploadFolder = Path.Combine("wwwroot", "cvs");

        public CvService(ApplicationDBContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            Directory.CreateDirectory(_uploadFolder); // đảm bảo thư mục tồn tại
        }

        public async Task<CvUploadedResponse> UploadCvAsync(IFormFile file, UploadCvRequest request, int candidateProfileId)
        {
            if (file == null || file.Length == 0)
                throw new ArgumentException("Không có file được chọn");

            // Validate extension
            var allowedExtensions = new[] { ".pdf", ".doc", ".docx" };
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(extension))
                throw new ArgumentException("Chỉ hỗ trợ file PDF, DOC, DOCX");

            // Validate size (max 10MB)
            const long MaxFileSize = 10 * 1024 * 1024;
            if (file.Length > MaxFileSize)
                throw new ArgumentException($"File quá lớn, tối đa {MaxFileSize / (1024 * 1024)}MB");

            // Tạo tên file unique để tránh trùng lặp và bảo mật
            var uniqueFileName = $"{Guid.NewGuid()}{extension}";
            var filePath = Path.Combine(_uploadFolder, uniqueFileName);

            // Lưu file vào server (local)
            await using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            // Tạo URL truy cập (relative URL - sau này có thể config base URL)
            var fileUrl = $"/cvs/{uniqueFileName}";

            // Xử lý CV default nếu cần
            if (request.IsDefault)
            {
                var oldDefaultCvs = await _context.CVs
                    .Where(c => c.CandidateProfileId == candidateProfileId && c.IsDefault)
                    .ToListAsync();

                foreach (var oldCv in oldDefaultCvs)
                {
                    oldCv.IsDefault = false;
                }
            }

            // Tạo entity CV mới
            var newCv = new CV
            {
                FileUrl = fileUrl,
                FileName = file.FileName,           // tên gốc người dùng đặt
                FileSize = file.Length,
                IsDefault = request.IsDefault,
                CandidateProfileId = candidateProfileId,
                CreatedAt = DateTime.UtcNow
            };

            _context.CVs.Add(newCv);
            await _context.SaveChangesAsync();

            // Trả về response
            return new CvUploadedResponse
            {
                CvId = newCv.Id,
                FileName = newCv.FileName,
                FileUrl = newCv.FileUrl,
                FileSize = newCv.FileSize,
                IsDefault = newCv.IsDefault,
                CreatedAt = newCv.CreatedAt
                            };
        }
    }
}