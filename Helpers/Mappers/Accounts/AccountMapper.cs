using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using api.DTOs.Accounts;
using AutoMapper;
using api.Models;

namespace api.Helpers.Mappers.Accounts
{
    public class AccountMapper : Profile
    {
        public AccountMapper()
        {
            // Mapping hiện có của bạn
            CreateMap<User, RegisterResponse>();
            CreateMap<User, UserInfor>();
            CreateMap<RegisterRequest, User>();
            CreateMap<User, RegisterResponse>()
                .ForMember(dest => dest.User, opt => opt.MapFrom(src => src));

            // Thêm mapping cho CandidateProfile
            CreateMap<CandidateProfile, CandidateProfileDto>()
                .ReverseMap();  // Nếu cần map ngược (DTO → Model)

            // Thêm mapping cho Employer (vì controller cũng dùng EmployerDto)
            CreateMap<Employer, EmployerDto>()
                .ReverseMap();

            // Nếu bạn có các DTO khác liên quan đến User (ví dụ UserResponse)
            // CreateMap<User, UserResponse>()
            //     .ForMember(dest => dest.Roles, opt => opt.Ignore()) // Roles thường xử lý riêng
            //     .ForMember(dest => dest.PrimaryRole, opt => opt.Ignore());
        }
    }
}