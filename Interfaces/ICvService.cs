using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using api.DTOs.CV;
namespace api.Interfaces
{
    public interface ICvService
    {
        Task<CvUploadedResponse> UploadCvAsync(IFormFile file, UploadCvRequest request, int candidateProfileId);
    }
}