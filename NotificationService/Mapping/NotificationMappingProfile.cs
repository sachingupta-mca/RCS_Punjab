using AutoMapper;
using NotificationService.Domain.Entities;
using NotificationService.DTOs;

namespace NotificationService.Mapping;

public class NotificationMappingProfile : Profile
{
    public NotificationMappingProfile()
    {
        CreateMap<NotificationRecipient, NotificationRecipientDto>().ReverseMap();
        CreateMap<NotificationLog, NotificationLogDto>();
    }
}
