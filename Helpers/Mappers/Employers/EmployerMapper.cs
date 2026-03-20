using AutoMapper;
using api.Models;
using api.DTOs.Employer;

namespace api.Helpers.Mappers.Employers
{
    public class EmployerMapper : Profile
    {
        public EmployerMapper()
        {
            CreateMap<Employer, EmployerDto>().ReverseMap();
            CreateMap<CreateEmployerDto, Employer>();
            CreateMap<UpdateEmployerDto, Employer>()
                .ForAllMembers(opts => opts.Condition((src, dest, srcMember) => srcMember != null));
        }
    }
}