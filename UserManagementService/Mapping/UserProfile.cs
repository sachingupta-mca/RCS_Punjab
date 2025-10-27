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
            CreateMap<User, UserViewModel>();
        }
    }
}
