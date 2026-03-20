using AutoMapper;
using api.Models;
using api.DTOs.Job;

namespace api.Helpers.Mappers.Jobs
{
    public class JobMapper : Profile
    {
        public JobMapper()
        {
            // Job → JobListDto
            CreateMap<Job, JobListDto>()
            .ForMember(dest => dest.CompanyName,
            opt => opt.MapFrom(src => src.Employer != null ? src.Employer.CompanyName : ""))
            .ForMember(dest => dest.SalaryFrom,
            opt => opt.MapFrom(src => src.SalaryFrom))
            .ForMember(dest => dest.SalaryTo,
            opt => opt.MapFrom(src => src.SalaryTo));

            // Job → JobDetailDto
            CreateMap<Job, JobDetailDto>()
                .IncludeBase<Job, JobListDto>()
                .ForMember(dest => dest.Description,
                    opt => opt.MapFrom(src => src.Description != null ? src.Description : ""))
                .ForMember(dest => dest.Requirements,
                    opt => opt.MapFrom(src => src.Requirements != null ? src.Requirements : ""))
                .ForMember(dest => dest.Benefits,
                    opt => opt.MapFrom(src => src.Benefits != null ? src.Benefits : ""));

            // JobCreateDto → Job
            CreateMap<JobCreateDto, Job>()
                .ForMember(dest => dest.CreatedAt,
                    opt => opt.MapFrom(_ => DateTime.UtcNow))
                .ForMember(dest => dest.UpdatedAt,
                    opt => opt.MapFrom(_ => DateTime.UtcNow))
                .ForMember(dest => dest.IsActive,
                    opt => opt.MapFrom(src => src.IsActive))
                .ForMember(dest => dest.EmployerId,
                    opt => opt.Ignore())
                .ForMember(dest => dest.Employer,
                    opt => opt.Ignore())
                .ForMember(dest => dest.JobApplications,
                    opt => opt.Ignore())
                .ForMember(dest => dest.SavedJobs,
                    opt => opt.Ignore());

            // JobUpdateDto → Job
            CreateMap<JobUpdateDto, Job>()
    .ForMember(dest => dest.UpdatedAt,
        opt => opt.MapFrom(_ => DateTime.UtcNow))
    .ForMember(dest => dest.EmployerId,
        opt => opt.Ignore())
    .ForMember(dest => dest.Employer,
        opt => opt.Ignore())
    .ForMember(dest => dest.JobApplications,
        opt => opt.Ignore())
    .ForMember(dest => dest.SavedJobs,
        opt => opt.Ignore())
    .ForAllMembers(opt => opt.Condition((src, dest, srcMember) => srcMember != null));

            // JobApplication → JobApplicationDto
            CreateMap<JobApplication, JobApplicationDto>()
                .ForMember(dest => dest.JobTitle,
                    opt => opt.MapFrom(src => src.Job != null ? src.Job.Title : ""))
                .ForMember(dest => dest.CompanyName,
                    opt => opt.MapFrom(src =>
                        src.Job != null && src.Job.Employer != null
                            ? src.Job.Employer.CompanyName
                            : ""));

            // ApplyJobRequestDto → JobApplication
            CreateMap<ApplyJobRequestDto, JobApplication>()
                .ForMember(dest => dest.CoverLetter,
                    opt => opt.MapFrom(src => src.CoverLetter))
                .ForMember(dest => dest.CVId,
                    opt => opt.MapFrom(src => src.CvId))
                .ForMember(dest => dest.AppliedDate,
                    opt => opt.MapFrom(_ => DateTime.UtcNow))
                .ForMember(dest => dest.Status,
                    opt => opt.MapFrom(_ => "Pending"));
        }
    }
}
