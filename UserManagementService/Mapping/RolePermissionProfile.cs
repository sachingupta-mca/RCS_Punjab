using AutoMapper;
using UserManagementService.DTOs;
using UserManagementService.Entities;
using UserManagementService.ViewModels;

namespace UserManagementService.Mapping
{
    public class RolePermissionProfile : Profile
    {
        public RolePermissionProfile()
        {
            CreateMap<Role, RoleDto>().ReverseMap();
            CreateMap<Permission, PermissionDto>().ReverseMap();
        }
    }
}
