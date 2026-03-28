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
using System.Text.Json;
using System.Text;

namespace api.Services
{
    public class CvService : ICvService
    {
        private readonly ApplicationDBContext _context;
        private readonly string _uploadFolder = Path.Combine("wwwroot", "cvs");
        private readonly string _templateFolder = Path.Combine("wwwroot", "templates", "cv");
        private readonly ILogger<CvService> _logger;

        public CvService(ApplicationDBContext context, ILogger<CvService> logger)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger;
            Directory.CreateDirectory(_uploadFolder);
            Directory.CreateDirectory(_templateFolder);

            // Tạo template mẫu nếu chưa có
            CreateSampleTemplates();
        }

        // Tạo template mẫu
        private void CreateSampleTemplates()
        {
            var modernTemplate = Path.Combine(_templateFolder, "modern.html");
            if (!File.Exists(modernTemplate))
            {
                File.WriteAllText(modernTemplate, GetModernTemplateHtml(), Encoding.UTF8);
            }

            var professionalTemplate = Path.Combine(_templateFolder, "professional.html");
            if (!File.Exists(professionalTemplate))
            {
                File.WriteAllText(professionalTemplate, GetProfessionalTemplateHtml(), Encoding.UTF8);
            }

            var simpleTemplate = Path.Combine(_templateFolder, "simple.html");
            if (!File.Exists(simpleTemplate))
            {
                File.WriteAllText(simpleTemplate, GetSimpleTemplateHtml(), Encoding.UTF8);
            }
        }
        public async Task<bool> SetDefaultCvAsync(int cvId, int candidateProfileId)
        {
            // 1. Tìm CV cần đặt làm mặc định
            var cv = await _context.CVs
                .FirstOrDefaultAsync(c => c.Id == cvId && c.CandidateProfileId == candidateProfileId);

            if (cv == null)
                return false;

            // 2. Xóa tất cả CV default hiện tại của candidate này
            var defaultCvs = await _context.CVs
                .Where(c => c.CandidateProfileId == candidateProfileId && c.IsDefault)
                .ToListAsync();

            foreach (var item in defaultCvs)
            {
                item.IsDefault = false; // Bỏ default
            }

            // 3. Đặt CV được chọn làm default
            cv.IsDefault = true;

            // 4. Lưu thay đổi vào database
            await _context.SaveChangesAsync();

            return true;
        }
        // Upload CV từ file
        public async Task<CvUploadedResponse> UploadCvAsync(IFormFile file, UploadCvRequest request, int candidateProfileId)
        {
            if (file == null || file.Length == 0)
                throw new ArgumentException("Không có file được chọn");

            var allowedExtensions = new[] { ".pdf", ".doc", ".docx" };
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(extension))
                throw new ArgumentException("Chỉ hỗ trợ file PDF, DOC, DOCX");

            const long MaxFileSize = 10 * 1024 * 1024;
            if (file.Length > MaxFileSize)
                throw new ArgumentException($"File quá lớn, tối đa {MaxFileSize / (1024 * 1024)}MB");

            var uniqueFileName = $"{Guid.NewGuid()}{extension}";
            var filePath = Path.Combine(_uploadFolder, uniqueFileName);

            await using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            var fileUrl = $"/cvs/{uniqueFileName}";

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

            var newCv = new CV
            {
                FileUrl = fileUrl,
                FileName = file.FileName,
                FileSize = file.Length,
                IsDefault = request.IsDefault,
                CandidateProfileId = candidateProfileId,
                CreatedAt = DateTime.UtcNow,
                CvType = "upload"
            };

            _context.CVs.Add(newCv);
            await _context.SaveChangesAsync();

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

        // Lấy danh sách CV của candidate
        public async Task<List<CvUploadedResponse>> GetCvsByCandidateIdAsync(int candidateProfileId)
        {
            var cvs = await _context.CVs
                .Where(c => c.CandidateProfileId == candidateProfileId)
                .OrderByDescending(c => c.IsDefault)
                .ThenByDescending(c => c.CreatedAt)
                .Select(c => new CvUploadedResponse
                {
                    CvId = c.Id,
                    FileName = c.FileName,
                    FileUrl = c.FileUrl,
                    FileSize = c.FileSize,
                    IsDefault = c.IsDefault,
                    CreatedAt = c.CreatedAt
                })
                .ToListAsync();

            return cvs;
        }

        // Xóa CV
        public async Task<bool> DeleteCvAsync(int cvId, int candidateProfileId)
        {
            var cv = await _context.CVs
                .FirstOrDefaultAsync(c => c.Id == cvId && c.CandidateProfileId == candidateProfileId);

            if (cv == null)
                return false;

            // Xóa file vật lý
            var relativePath = cv.FileUrl.TrimStart('/');
            var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", relativePath.Replace("/", "\\"));

            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }

            _context.CVs.Remove(cv);
            await _context.SaveChangesAsync();

            return true;
        }

        // Tạo CV từ template
        public async Task<CvUploadedResponse> CreateCvFromTemplateAsync(CreateCvFromTemplateRequest request, int candidateProfileId)
        {
            // Đọc template HTML
            var templatePath = Path.Combine(_templateFolder, $"{request.TemplateName}.html");
            if (!File.Exists(templatePath))
            {
                throw new ArgumentException("Template không tồn tại");
            }

            var templateHtml = await File.ReadAllTextAsync(templatePath, Encoding.UTF8);

            // Thay thế dữ liệu vào template
            var finalHtml = ReplaceTemplateData(templateHtml, request.Data);

            // Tạo file HTML
            var uniqueFileName = $"{Guid.NewGuid()}.html";
            var filePath = Path.Combine(_uploadFolder, uniqueFileName);
            await File.WriteAllTextAsync(filePath, finalHtml, Encoding.UTF8);

            var fileUrl = $"/cvs/{uniqueFileName}";
            var fileSize = new FileInfo(filePath).Length;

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

            var newCv = new CV
            {
                FileUrl = fileUrl,
                FileName = request.FileName,
                FileSize = fileSize,
                IsDefault = request.IsDefault,
                CandidateProfileId = candidateProfileId,
                CreatedAt = DateTime.UtcNow,
                CvType = "template",
                CvData = JsonSerializer.Serialize(request.Data)
            };

            _context.CVs.Add(newCv);
            await _context.SaveChangesAsync();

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

        // Cập nhật nội dung CV
        public async Task<CvUploadedResponse> UpdateCvContentAsync(int cvId, UpdateCvContentRequest request, int candidateProfileId)
        {
            var cv = await _context.CVs
                .FirstOrDefaultAsync(c => c.Id == cvId && c.CandidateProfileId == candidateProfileId);

            if (cv == null)
                throw new ArgumentException("CV không tồn tại");

            // Đọc dữ liệu hiện tại
            var data = string.IsNullOrEmpty(cv.CvData)
                ? new CvData()
                : JsonSerializer.Deserialize<CvData>(cv.CvData) ?? new CvData();

            // Cập nhật dữ liệu
            if (request.Data != null)
            {
                cv.CvData = JsonSerializer.Serialize(request.Data);
            }

            if (!string.IsNullOrEmpty(request.FileName))
            {
                cv.FileName = request.FileName;
            }

            // Tạo lại file HTML từ template
            var templatePath = Path.Combine(_templateFolder, "modern.html");
            var templateHtml = await File.ReadAllTextAsync(templatePath, Encoding.UTF8);
            var finalHtml = ReplaceTemplateData(templateHtml, request.Data ?? data);

            var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", cv.FileUrl.TrimStart('/'));
            await File.WriteAllTextAsync(filePath, finalHtml, Encoding.UTF8);

            cv.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return new CvUploadedResponse
            {
                CvId = cv.Id,
                FileName = cv.FileName,
                FileUrl = cv.FileUrl,
                FileSize = cv.FileSize,
                IsDefault = cv.IsDefault,
                CreatedAt = cv.CreatedAt
            };
        }

        // Lấy template
        public async Task<CvTemplate> GetCvTemplateAsync(string templateName)
        {
            var templatePath = Path.Combine(_templateFolder, $"{templateName}.html");
            if (!File.Exists(templatePath))
                return null;

            var content = await File.ReadAllTextAsync(templatePath, Encoding.UTF8);

            return new CvTemplate
            {
                Name = templateName,
                DisplayName = templateName == "modern" ? "Hiện đại" :
                              templateName == "professional" ? "Chuyên nghiệp" : "Đơn giản",
                HtmlContent = content
            };
        }

        public async Task<List<CvTemplate>> GetAllCvTemplatesAsync()
        {
            var templates = new List<CvTemplate>();
            var files = Directory.GetFiles(_templateFolder, "*.html");

            foreach (var file in files)
            {
                var name = Path.GetFileNameWithoutExtension(file);
                var content = await File.ReadAllTextAsync(file, Encoding.UTF8);

                templates.Add(new CvTemplate
                {
                    Name = name,
                    DisplayName = name == "modern" ? "Hiện đại" :
                                  name == "professional" ? "Chuyên nghiệp" : "Đơn giản",
                    Description = name == "modern" ? "Giao diện hiện đại, bắt mắt" :
                                  name == "professional" ? "Giao diện chuyên nghiệp, tối ưu" : "Giao diện đơn giản, dễ đọc",
                    PreviewImage = $"/assets/img/templates/{name}.png",
                    HtmlContent = content
                });
            }

            return templates;
        }

        // Helper: Thay thế dữ liệu vào template
        private string ReplaceTemplateData(string template, CvData data)
        {
            var result = template;

            // Basic info
            result = result.Replace("{{FullName}}", data.FullName);
            result = result.Replace("{{Email}}", data.Email);
            result = result.Replace("{{Phone}}", data.Phone);
            result = result.Replace("{{Address}}", data.Address);
            result = result.Replace("{{DateOfBirth}}", data.DateOfBirth);
            result = result.Replace("{{Summary}}", data.Summary);
            result = result.Replace("{{Position}}", data.Position);
            result = result.Replace("{{CareerGoal}}", data.CareerGoal);

            // Experiences
            var expHtml = "";
            foreach (var exp in data.Experiences)
            {
                expHtml += $@"
        <div class='experience-item'>
            <div class='item-title'>{exp.Company}</div>
            <div class='item-subtitle'>{exp.Position}</div>
            <div class='item-date'>{exp.StartDate} - {exp.EndDate}</div>
            <div class='item-description'>{exp.Description}</div>
        </div>";
            }
            result = result.Replace("{{Experiences}}", expHtml);

            // Educations
            var eduHtml = "";
            foreach (var edu in data.Educations)
            {
                eduHtml += $@"
        <div class='education-item'>
            <div class='item-title'>{edu.School}</div>
            <div class='item-subtitle'>{edu.Degree}</div>
            <div class='item-date'>{edu.StartDate} - {edu.EndDate}</div>
            <div class='item-description'>{edu.Description}</div>
        </div>";
            }
            result = result.Replace("{{Educations}}", eduHtml);

            // Skills
            var skillsHtml = "";
            foreach (var skill in data.Skills)
            {
                skillsHtml += $"<span class='skill-tag'>{skill}</span>";
            }
            result = result.Replace("{{Skills}}", skillsHtml);

            // Projects
            var projectsHtml = "";
            foreach (var proj in data.Projects)
            {
                projectsHtml += $@"
        <div class='project-item'>
            <div class='item-title'>{proj.Name}</div>
            <div class='item-subtitle'>Công nghệ: {proj.Technologies}</div>
            <div class='item-description'>{proj.Description}</div>
            {(string.IsNullOrEmpty(proj.Link) ? "" : $"<a href='{proj.Link}' target='_blank'>🔗 Xem dự án</a>")}
        </div>";
            }
            result = result.Replace("{{Projects}}", projectsHtml);

            // Languages
            var langsHtml = "";
            foreach (var lang in data.Languages)
            {
                langsHtml += $@"
        <div class='language-item'>
            <div class='language-name'>{lang}</div>
        </div>";
            }
            result = result.Replace("{{Languages}}", langsHtml);

            // Certificates
            var certsHtml = "";
            foreach (var cert in data.Certificates)
            {
                certsHtml += $@"
        <div class='certificate-item'>
            <div class='item-date'>{cert.Date}</div>
            <div class='item-title'>{cert.Name}</div>
            <div class='item-subtitle'>{cert.Issuer}</div>
        </div>";
            }
            result = result.Replace("{{Certificates}}", certsHtml);

            // Awards
            var awardsHtml = "";
            foreach (var award in data.Awards)
            {
                awardsHtml += $@"
        <div class='award-item'>
            <div class='item-date'>{award.Date}</div>
            <div class='item-title'>{award.Name}</div>
            <div class='item-description'>{award.Description}</div>
        </div>";
            }
            result = result.Replace("{{Awards}}", awardsHtml);

            // Activities
            var activitiesHtml = "";
            foreach (var act in data.Activities)
            {
                activitiesHtml += $@"
        <div class='activity-item'>
            <div class='item-title'>{act.Organization}</div>
            <div class='item-subtitle'>{act.Position}</div>
            <div class='item-description'>{act.Description}</div>
        </div>";
            }
            result = result.Replace("{{Activities}}", activitiesHtml);

            return result;
        }

        // Các method tạo template HTML mẫu
        private string GetModernTemplateHtml()
        {
            return @"<!DOCTYPE html>
<html>
<head>
    <meta charset='UTF-8'>
    <title>CV - {{FullName}}</title>
    <style>
        body { font-family: 'Segoe UI', Arial, sans-serif; margin: 0; padding: 20px; background: #f5f5f5; }
        .container { max-width: 900px; margin: 0 auto; background: white; box-shadow: 0 2px 10px rgba(0,0,0,0.1); }
        .header { background: linear-gradient(135deg, #667eea 0%, #764ba2 100%); color: white; padding: 30px; text-align: center; }
        .header h1 { margin: 0; font-size: 32px; }
        .content { display: flex; padding: 30px; }
        .sidebar { width: 33%; padding-right: 30px; border-right: 1px solid #eee; }
        .main { width: 67%; padding-left: 30px; }
        .section { margin-bottom: 25px; }
        .section h3 { color: #667eea; border-bottom: 2px solid #667eea; padding-bottom: 8px; margin-bottom: 15px; }
        .contact-info p { margin: 8px 0; }
        .job-item, .education-item { margin-bottom: 20px; }
        .job-item h4, .education-item h4 { margin: 0 0 5px; color: #333; }
        .company, .degree { color: #666; font-weight: 500; margin: 0 0 5px; }
        .date { color: #999; font-size: 12px; margin: 0 0 10px; }
        .skills ul { list-style: none; padding: 0; display: flex; flex-wrap: wrap; gap: 8px; }
        .skills li { background: #f0f0f0; padding: 5px 12px; border-radius: 20px; font-size: 14px; }
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>{{FullName}}</h1>
        </div>
        <div class='content'>
            <div class='sidebar'>
                <div class='section contact-info'>
                    <h3>Liên hệ</h3>
                    <p><strong>Email:</strong> {{Email}}</p>
                    <p><strong>Điện thoại:</strong> {{Phone}}</p>
                    <p><strong>Địa chỉ:</strong> {{Address}}</p>
                    <p><strong>Ngày sinh:</strong> {{DateOfBirth}}</p>
                </div>
                <div class='section skills'>
                    <h3>Kỹ năng</h3>
                    <ul>{{Skills}}</ul>
                </div>
                <div class='section languages'>
                    <h3>Ngôn ngữ</h3>
                    <ul>{{Languages}}</ul>
                </div>
                <div class='section certificates'>
                    <h3>Chứng chỉ</h3>
                    <ul>{{Certificates}}</ul>
                </div>
            </div>
            <div class='main'>
                <div class='section summary'>
                    <h3>Giới thiệu</h3>
                    <p>{{Summary}}</p>
                </div>
                <div class='section experience'>
                    <h3>Kinh nghiệm làm việc</h3>
                    {{Experiences}}
                </div>
                <div class='section education'>
                    <h3>Học vấn</h3>
                    {{Educations}}
                </div>
                <div class='section projects'>
                    <h3>Dự án</h3>
                    {{Projects}}
                </div>
            </div>
        </div>
    </div>
</body>
</html>";
        }

        private string GetProfessionalTemplateHtml()
        {
            // Template chuyên nghiệp
            return @"<!DOCTYPE html>
<html>
<head>
    <meta charset='UTF-8'>
    <title>CV - {{FullName}}</title>
    <style>
        body { font-family: 'Times New Roman', serif; margin: 0; padding: 40px; background: white; }
        .container { max-width: 800px; margin: 0 auto; }
        .header { text-align: center; margin-bottom: 30px; border-bottom: 2px solid #333; padding-bottom: 20px; }
        .header h1 { margin: 0; font-size: 28px; text-transform: uppercase; }
        .contact { display: flex; justify-content: center; gap: 20px; margin-top: 10px; font-size: 14px; }
        .section { margin-bottom: 25px; }
        .section h2 { font-size: 18px; text-transform: uppercase; border-bottom: 1px solid #ccc; margin-bottom: 15px; }
        .job-item, .education-item { margin-bottom: 15px; }
        .job-item h3, .education-item h3 { margin: 0 0 5px; font-size: 16px; }
        .company, .degree { font-style: italic; margin: 0 0 5px; }
        .date { font-size: 12px; color: #666; margin: 0 0 10px; }
        .skills ul { list-style: square; margin: 0; padding-left: 20px; }
        .skills li { margin-bottom: 5px; }
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>{{FullName}}</h1>
            <div class='contact'>
                <span>{{Email}}</span> | <span>{{Phone}}</span> | <span>{{Address}}</span>
            </div>
        </div>
        <div class='section summary'>
            <h2>Mục tiêu nghề nghiệp</h2>
            <p>{{Summary}}</p>
        </div>
        <div class='section experience'>
            <h2>Kinh nghiệm làm việc</h2>
            {{Experiences}}
        </div>
        <div class='section education'>
            <h2>Học vấn</h2>
            {{Educations}}
        </div>
        <div class='section skills'>
            <h2>Kỹ năng</h2>
            <ul>{{Skills}}</ul>
        </div>
        <div class='section projects'>
            <h2>Dự án</h2>
            {{Projects}}
        </div>
    </div>
</body>
</html>";
        }

        private string GetSimpleTemplateHtml()
        {
            // Template đơn giản
            return @"<!DOCTYPE html>
<html>
<head>
    <meta charset='UTF-8'>
    <title>CV - {{FullName}}</title>
    <style>
        body { font-family: Arial, sans-serif; margin: 0; padding: 20px; background: white; line-height: 1.6; }
        h1 { font-size: 24px; margin: 0 0 5px; }
        h2 { font-size: 18px; margin: 15px 0 10px; border-bottom: 1px solid #ccc; }
        .contact { color: #666; margin-bottom: 20px; }
        .job-item, .education-item { margin-bottom: 15px; }
        .company, .degree { font-weight: bold; margin: 5px 0; }
        .date { color: #666; font-size: 12px; }
        .skills ul { list-style: none; padding: 0; display: flex; flex-wrap: wrap; gap: 8px; }
        .skills li { background: #f0f0f0; padding: 3px 10px; border-radius: 3px; }
    </style>
</head>
<body>
    <h1>{{FullName}}</h1>
    <div class='contact'>
        {{Email}} | {{Phone}} | {{Address}}
    </div>
    <div class='section summary'>
        <h2>Giới thiệu</h2>
        <p>{{Summary}}</p>
    </div>
    <div class='section experience'>
        <h2>Kinh nghiệm</h2>
        {{Experiences}}
    </div>
    <div class='section education'>
        <h2>Học vấn</h2>
        {{Educations}}
    </div>
    <div class='section skills'>
        <h2>Kỹ năng</h2>
        <ul>{{Skills}}</ul>
    </div>
</body>
</html>";
        }
    }
}