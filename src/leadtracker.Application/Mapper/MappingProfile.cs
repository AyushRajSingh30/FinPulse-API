using AutoMapper;
using leadtracker.Domain.Entities;
using leadtracker.Application.DTOs.RequestDto;

namespace leadtracker.Application.Mapper
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            CreateMap<InviteUserDto, Users>();
            CreateMap<UserCreateDto, Users>();
            CreateMap<UserUpdateDto, Users>();
            CreateMap<CompanyCreateDto, Company>();
        }
    }
}
