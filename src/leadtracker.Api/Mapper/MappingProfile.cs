using AutoMapper;
using leadtracker.Api.Model.Entity;
using LeadTracker.Model.RequestDto;
using leadtracker.Api.Model.Common;

namespace leadtracker.Api.Mapper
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
