using AutoMapper;
using leadtracker.Api.Model.Entity;
using LeadTracker.Model.RequestDto;

namespace leadtracker.Api.Mapper
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            CreateMap<InviteUserDto, Users>();
            CreateMap<UserCreateDto, Users>();
            CreateMap<UserUpdateDto, Users>();
        }
    }
}
