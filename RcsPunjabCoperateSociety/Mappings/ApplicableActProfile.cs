using AutoMapper;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Mappings;

public class ApplicableActProfile : Profile
{
    public ApplicableActProfile()
    {
        CreateMap<ApplicableActCreateRequestDto, ApplicableAct>();
        CreateMap<ApplicableActUpdateRequestDto, ApplicableAct>();
        CreateMap<ApplicableAct, ApplicableActDto>();
    }
}
