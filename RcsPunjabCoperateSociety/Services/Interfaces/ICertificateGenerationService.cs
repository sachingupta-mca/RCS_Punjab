using RcsPunjabCoperateSociety.Models;
using RcsPunjabCoperateSociety.Models.Society;

namespace RcsPunjabCoperateSociety.Services.Interfaces
{
    public interface ICertificateGenerationService
    {
        byte[] GenerateCertificate(ApplicationRegistration application, SocietyMaster society);
    }
}
