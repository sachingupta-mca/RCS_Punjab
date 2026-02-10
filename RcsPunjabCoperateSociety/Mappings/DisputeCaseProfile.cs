using AutoMapper;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;

namespace RcsPunjabCoperateSociety.Mappings;

public class DisputeCaseProfile : Profile
{
    public DisputeCaseProfile()
    {
        // DisputeCase Model to Summary DTO
        CreateMap<DisputeCase, DisputeCaseSummaryDto>();

        // DisputeCase Model to View DTO
        // Note: PetitionerDetails and RespondentDetails JSON deserialization 
        // is handled manually in the service due to AutoMapper expression tree limitations
        CreateMap<DisputeCase, DisputeCaseViewDto>()
            .ForMember(dest => dest.PetitionerDetails, opt => opt.Ignore())
            .ForMember(dest => dest.RespondentDetails, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedByUserId, opt => opt.MapFrom(src => src.CreatedBy));
    }
}
