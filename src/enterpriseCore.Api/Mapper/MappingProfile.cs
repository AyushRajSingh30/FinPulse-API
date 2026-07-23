using AutoMapper;
using enterpriseCore.Api.Model.Entity;
using EnterpriseCore.Model.RequestDto;

namespace enterpriseCore.Api.Mapper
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
