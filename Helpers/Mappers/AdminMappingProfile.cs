// Mapping/AdminMappingProfile.cs
using AutoMapper;
using api.Models;
using api.DTOs.Admin;
using api.DTOs.CandidateProfile;
using api.DTOs.Employer;

namespace api.Mappers
{
    public class AdminMappingProfile : Profile
    {
        public AdminMappingProfile()
        {
            // ========================== User ==========================
            CreateMap<User, AdminUserDto>()
                .ForMember(dest => dest.Roles, opt => opt.Ignore())           // Sẽ map thủ công trong Service
                .ForMember(dest => dest.PrimaryRole, opt => opt.Ignore())
                .ForMember(dest => dest.HasCandidateProfile, opt => opt.MapFrom(src => src.CandidateProfile != null))
                .ForMember(dest => dest.HasEmployerProfile, opt => opt.MapFrom(src => src.Employer != null))
                .ForMember(dest => dest.IsLockedOut, opt => opt.MapFrom(src => src.LockoutEnd.HasValue && src.LockoutEnd > DateTime.UtcNow));

            CreateMap<User, AdminUserDetailDto>()
                .ForMember(dest => dest.Roles, opt => opt.Ignore())
                .ForMember(dest => dest.PrimaryRole, opt => opt.Ignore())
                .ForMember(dest => dest.CandidateProfile, opt => opt.MapFrom(src => src.CandidateProfile))
                .ForMember(dest => dest.EmployerProfile, opt => opt.MapFrom(src => src.Employer))
                .ForMember(dest => dest.IsLockedOut, opt => opt.MapFrom(src => src.LockoutEnd.HasValue && src.LockoutEnd > DateTime.UtcNow))
                .ForMember(dest => dest.LockoutEnd, opt => opt.MapFrom(src => src.LockoutEnd));

            // ========================== Candidate Profile ==========================
            CreateMap<CandidateProfile, CandidateProfileDto>(); // Nếu đã có mapper này thì giữ nguyên

            // ========================== Employer ==========================
            CreateMap<Employer, EmployerDto>(); // Nếu đã có thì giữ

            CreateMap<Employer, AdminEmployerDto>()
                .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.User.Email))
                .ForMember(dest => dest.TotalJobs, opt => opt.MapFrom(src => src.Jobs.Count))
                .ForMember(dest => dest.ActiveJobs, opt => opt.MapFrom(src => src.Jobs.Count(j => j.IsActive)));

            // ========================== Candidate Overview ==========================
            CreateMap<CandidateProfile, AdminCandidateDto>()
                .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.User.Email))
                .ForMember(dest => dest.FullName, opt => opt.MapFrom(src => src.User.FullName))
                .ForMember(dest => dest.AppliedJobCount, opt => opt.MapFrom(src => src.JobApplications.Count))
                .ForMember(dest => dest.SavedJobCount, opt => opt.MapFrom(src => src.SavedJobs.Count));

            // ========================== Job ==========================
            CreateMap<Job, AdminJobDto>()
                .ForMember(dest => dest.CompanyName, opt => opt.MapFrom(src => src.Employer.CompanyName))
                .ForMember(dest => dest.EmployerId, opt => opt.MapFrom(src => src.Employer.UserId))
                .ForMember(dest => dest.ApplicationCount, opt => opt.MapFrom(src => src.JobApplications.Count));
        }
    }
}