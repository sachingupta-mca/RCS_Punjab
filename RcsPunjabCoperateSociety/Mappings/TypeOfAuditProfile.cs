using AutoMapper;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Mappings;

public class TypeOfAuditProfile : Profile
{
    public TypeOfAuditProfile()
    {
        CreateMap<TypeOfAuditCreateRequestDto, TypeOfAudit>();
        CreateMap<TypeOfAudit, TypeOfAuditDto>();
    }
}
