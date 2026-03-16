using AutoMapper;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Mappings;

public class TypeOfSocietyProfile : Profile
{
    public TypeOfSocietyProfile()
    {
        CreateMap<TypeOfSocietyCreateRequestDto, TypeOfSociety>();
        CreateMap<TypeOfSocietyUpdateRequestDto, TypeOfSociety>();
        CreateMap<TypeOfSociety, TypeOfSocietyDto>();
    }
}
