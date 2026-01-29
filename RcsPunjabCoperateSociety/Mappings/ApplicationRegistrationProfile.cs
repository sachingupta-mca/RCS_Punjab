using AutoMapper;
using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Models.Society;

namespace RcsPunjabCoperateSociety.Mappings;

public class ApplicationRegistrationProfile : Profile
{
    public ApplicationRegistrationProfile()
    {
        CreateMap<SocietyContactDetailsRequestDto, SocietyContactDetails>();
        CreateMap<MemberDetailDto, MemberDetail>()
            .ForMember(dest => dest.MemberId, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedOn, opt => opt.Ignore())
            .ForMember(dest => dest.CreatedBy, opt => opt.Ignore())
            .ForMember(dest => dest.DesignationName, opt => opt.Ignore());
        CreateMap<MemberDetail, MemberDetailDto>();

        CreateMap<DocumentUploadDto, DocumentUploadDetail>()
            .ForMember(dest => dest.DocumentId, opt => opt.Ignore())
            .ForMember(dest => dest.DocumentTypeName, opt => opt.Ignore())
            .ForMember(dest => dest.UploadedOn, opt => opt.Ignore())
            .ForMember(dest => dest.UploadedBy, opt => opt.Ignore());
        CreateMap<DocumentUploadDetail, DocumentUploadDto>();
        CreateMap<DocumentRequirementStatus, DocumentRequirementStatusDto>()
            .ForMember(dest => dest.IsUploaded, opt => opt.MapFrom(src => src.Document != null))
            .ForMember(dest => dest.Document, opt => opt.MapFrom(src => src.Document));

        CreateMap<FeeDetailDto, FeeDetail>()
            .ForMember(dest => dest.ApplicationId, opt => opt.Ignore())
            .ForMember(dest => dest.CalculatedOn, opt => opt.Ignore())
            .ForMember(dest => dest.CalculatedBy, opt => opt.Ignore());
        CreateMap<FeeDetail, FeeDetailDto>();

        CreateMap<SocietyContactDetails, SocietyContactDetailsDto>();
        
        CreateMap<SocietyMaster, SocietyMasterDto>();

        CreateMap<ApplicationRegistration, ApplicationRegistrationSummaryDto>()
            .ForMember(dest => dest.SocietyContactDetails, opt => opt.MapFrom(src => src.SocietyContactDetails))
            .ForMember(dest => dest.Members, opt => opt.MapFrom(src => src.Members))
            .ForMember(dest => dest.Documents, opt => opt.MapFrom(src => src.Documents))
            .ForMember(dest => dest.FeeDetail, opt => opt.MapFrom(src => src.FeeDetail))
            .ForMember(dest => dest.WorkflowStatus, opt => opt.MapFrom(src => src.CurrentStatusCode))
            .ForMember(dest => dest.WorkflowStatusName, opt => opt.MapFrom(src => src.CurrentStatusName))
            .ForMember(dest => dest.SocietyDetails, opt => opt.MapFrom(src => src.SocietyDetails));
    }
}
