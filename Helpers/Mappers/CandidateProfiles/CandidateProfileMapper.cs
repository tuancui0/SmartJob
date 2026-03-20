// MappingProfiles/CandidateProfileMappingProfile.cs
using AutoMapper;
using api.Models;
using api.DTOs.CandidateProfile;
public class CandidateProfileMapper : Profile
{
    public CandidateProfileMapper()
    {
        CreateMap<CandidateProfile, CandidateProfileDto>().ReverseMap();
        CreateMap<CreateCandidateProfileDto, CandidateProfile>();
        CreateMap<UpdateCandidateProfileDto, CandidateProfile>()
            .ForAllMembers(opts => opts.Condition((src, dest, srcMember) => srcMember != null));
    }
}