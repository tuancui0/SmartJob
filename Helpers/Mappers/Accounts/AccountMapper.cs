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
            CreateMap<User, RegisterResponse>();
            CreateMap<User, UserInfor>();
            CreateMap<RegisterRequest, User>();
            CreateMap<User, RegisterResponse>()
                .ForMember(dest => dest.User, opt => opt.MapFrom(src => src));
        }
    }
}