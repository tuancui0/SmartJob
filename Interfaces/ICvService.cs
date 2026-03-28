using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using api.DTOs.CV;
using api.Models;

namespace api.Interfaces
{
    public interface ICvService
    {
        Task<CvUploadedResponse> UploadCvAsync(IFormFile file, UploadCvRequest request, int candidateProfileId);
        
        // THÊM CÁC METHOD MỚI
        Task<List<CvUploadedResponse>> GetCvsByCandidateIdAsync(int candidateProfileId);
        
        Task<bool> DeleteCvAsync(int cvId, int candidateProfileId);
        
        Task<CvUploadedResponse> CreateCvFromTemplateAsync(CreateCvFromTemplateRequest request, int candidateProfileId);
        
        Task<CvUploadedResponse> UpdateCvContentAsync(int cvId, UpdateCvContentRequest request, int candidateProfileId);
        
        Task<CvTemplate> GetCvTemplateAsync(string templateName);
        
        Task<List<CvTemplate>> GetAllCvTemplatesAsync();
                Task<bool> SetDefaultCvAsync(int cvId, int candidateProfileId);

    }
}