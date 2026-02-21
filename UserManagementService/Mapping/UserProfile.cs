using AutoMapper;
using UserManagementService.DTOs;
using UserManagementService.Entities;
using UserManagementService.ViewModels;

namespace UserManagementService.Mapping
{
    public class UserProfile : Profile
    {
        public UserProfile()
        {
            CreateMap<UserDto, User>();
            CreateMap<User, UserViewModel>()
                .ForMember(dest => dest.Roles, opt => opt.MapFrom(src => 
                    string.IsNullOrWhiteSpace(src.RolesString) 
                        ? new List<string>() 
                        : src.RolesString.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToList()
                ));
        }
    }
}
