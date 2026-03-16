using RcsPunjabCoperateSociety.DTOs;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Services.Interfaces;

namespace RcsPunjabCoperateSociety.Services
{
    public class AuditTypeMasterService : IAuditTypeMasterService
    {
        private readonly IAuditTypeMasterRepository _repository;

        public AuditTypeMasterService(IAuditTypeMasterRepository repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<AuditTypeMasterDto>> GetAllAsync()
        {
            var entities = await _repository.GetAllAsync();
            return entities.Select(e => new AuditTypeMasterDto
            {
                Id = e.Id,
                Name = e.Name,
                HindiName = e.HindiName,
                LocalName = e.LocalName
            });
        }
    }
}
