using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using RcsPunjabCoperateSociety.Repositories.Interfaces;
using RcsPunjabCoperateSociety.Services.ModelAmendment;

namespace RcsPunjabCoperateSociety.Services.ModelAmendment
{
    public class ModelAmendmentService : IModelAmendmentService
    {
        private readonly IDbConnection _db;
        private readonly IModelAmendmentRepository _modelAmendmentRepo;
        private readonly IModelAmendmentTargetRepository _targetRepo;
        private readonly INotificationRepository _notificationRepo;
        private readonly IDashboardTaskRepository _taskRepo;

        public ModelAmendmentService(
            IDbConnection db,
            IModelAmendmentRepository modelAmendmentRepo,
            IModelAmendmentTargetRepository targetRepo,
            INotificationRepository notificationRepo,
            IDashboardTaskRepository taskRepo)
        {
            _db = db;
            _modelAmendmentRepo = modelAmendmentRepo;
            _targetRepo = targetRepo;
            _notificationRepo = notificationRepo;
            _taskRepo = taskRepo;
        }

        public async Task<Guid> CreateAndPushAsync(
            string title,
            string description,
            string pdfPath,
            Guid createdBy,
            IEnumerable<Guid> targetSocietyIds)
        {
            if (_db.State != ConnectionState.Open) _db.Open();
            using var transaction = _db.BeginTransaction();

            try
            {
                //  Create model amendment
                var modelAmendmentId = await _modelAmendmentRepo.CreateAsync(
                    title,
                    description,
                    pdfPath,
                    createdBy);

                //  Persist notified societies (idempotent via DB constraint)
                // await _targetRepo.InsertTargetsAsync(
                //     modelAmendmentId,
                //     targetSocietyIds);

                //  Create notifications & dashboard tasks
                // foreach (var societyId in targetSocietyIds)
                // {
                //     await _notificationRepo.CreateAsync(
                //         userId: null,
                //         societyId: societyId,
                //         title: "New Model Amendment Proposed by Registrar",
                //         message: description,
                //         referenceType: "MODEL_AMENDMENT",
                //         referenceId: modelAmendmentId,
                //         actionUrl: $"/model-amendments/{modelAmendmentId}"
                //     );

                //     await _taskRepo.CreateAsync(
                //         societyId: societyId,
                //         taskType: "MODEL_AMENDMENT",
                //         referenceId: modelAmendmentId,
                //         title: "Model Bye-Law Amendment Proposed",
                //         description: "Please take this for adoption in your next General Meeting as per Rule 10."
                //     );
                // }

                transaction.Commit();
                return modelAmendmentId;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public async Task<IEnumerable<dynamic>> GetAllAsync()
        {
            return await _modelAmendmentRepo.GetAllAsync();
        }

        public async Task<dynamic?> GetByIdAsync(Guid modelAmendmentId)
        {
            return await _modelAmendmentRepo.GetByIdAsync(modelAmendmentId);
        }
    }
}
