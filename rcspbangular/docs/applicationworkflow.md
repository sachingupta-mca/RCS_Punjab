# Application Workflow Implementation Guide

This document captures how to implement the internal verification workflow (requirement **FR-REG-5.0**) across backend, database, and frontend layers so the entire state machine can be understood and maintained easily.

## 1. End-to-End Flow Summary

1. **Application submission** (Applicant) → status `SUBMITTED_NEW`.
2. **Dealing Hand** reviews and either forwards to Account Officer (`PENDING_ACCOUNT_VERIFY`) or returns to applicant (`RETURNED_APPLICANT`).
3. **Applicant** edits returned application and re-submits → status `SUBMITTED_RESUBMIT`.
4. **Account Officer** verifies payment → forwards to Deputy Registrar (`PENDING_DR_REVIEW`).
5. **Deputy Registrar** selects jurisdictional AR → status `PENDING_AR_REVIEW`.
6. **Assistant Registrar** assigns Inspector → status `PENDING_INSPECTOR_VERIFY`.
7. **Inspector** conducts field verification and submits report → status `PENDING_AR_APPROVAL`.
8. **Assistant Registrar** reviews report, either returns to applicant or forwards to DR (`PENDING_DR_APPROVAL`).
9. **Deputy Registrar** grants final approval → status `APPROVED_PENDING_SIGNING` and the file returns to AR for digital signing.

Each action must:
- validate the performing actor’s role,
- update the application status and assignment,
- log an immutable history row,
- trigger notifications at major milestones (Return, Approval, etc.).

## 2. Database Requirements

### 2.1 Tables

| Table | Key Columns | Notes |
| --- | --- | --- |
| `SocietyApplications` | `ApplicationId` (PK), `CurrentStatus`, `AssignedRole`, `AssignedUserId`, `UpdatedAt` | Stores the latest workflow state. |
| `Application_WorkflowHistory` | `HistoryId` (PK), `ApplicationId` (FK), `FromStatus`, `ToStatus`, `FromUser`, `ToUser`, `Action`, `Comments`, `Timestamp` | Immutable audit log satisfying Rule 5 requirements. |
| `Application_Documents` | `DocumentId` (PK), `ApplicationId`, `FilePath`, `UploadedBy`, `UploadedOn`, `Category` | Enables download links in the review UI. |
| `ChecklistItems` (optional) | `ChecklistId`, `ApplicationId`, `Label`, `Status`, `Remarks`, `UpdatedBy`, `UpdatedOn` | Tracks inspector/AR verification tasks. |

### 2.2 Procedures

- Wrap status updates and history inserts in a single DB transaction.
- Provide indexed views or queries for “inbox” listings (filter by `AssignedRole`, `CurrentStatus`, etc.).

## 3. Backend Implementation

### 3.1 Domain Service (`WorkflowEngine`)

Responsibilities:
1. **GetCaseById**: load application, documents, checklist, notes, and history → map to `WorkflowCaseDetail`.
2. **GetInbox**: list cases by role/status/module for dashboards.
3. **PerformAction**:
   - Validate the action against the current status and actor role (same transition matrix as Angular’s `ACTION_CONFIGS`).
   - Enforce checklist completion where required.
   - Update `SocietyApplications` with new status, assignment, and timestamp.
   - Insert an `Application_WorkflowHistory` row.
   - Trigger notifications (SMS/email) when hitting `RETURNED_APPLICANT`, `APPROVED_PENDING_SIGNING`, etc.
   - Return the updated case DTO for immediate UI refresh.

### 3.2 API Endpoints

Create a `WorkflowController` (or similar) with:

| Endpoint | Description |
| --- | --- |
| `GET /workflow/inbox?status=&role=&module=` | Returns `WorkflowCaseSummary[]` for staff dashboards. |
| `GET /workflow/cases/{caseId}` | Returns a full `WorkflowCaseDetail`. |
| `POST /workflow/cases/{caseId}/actions` | Accepts `{ action, remarks, payload }`, resolves the user from the token, calls `PerformAction`. |
| `GET /workflow/documents/{documentId}/download` | Streams stored documents with authorization checks. |

Use JWT claims to derive the actor’s roles and user id; reject unauthorized transitions with HTTP 403.

### 3.3 Notifications

Integrate with the existing NotificationService:
- On `RETURNED_APPLICANT`: notify applicant with objections.
- On `SUBMITTED_RESUBMIT`: notify Dealing Hand of resubmission.
- On `APPROVED_PENDING_SIGNING`: notify applicant and AR for signing.

Emit events (e.g., via message bus) if other systems need to react.

### 3.4 Permission Contracts

Expose granular permissions from the identity service so both the API and Angular client can make consistent decisions. Each permission maps to a claim emitted with the user profile and is also assignable via `/role-permissions`.

| Permission Key | Purpose | Enforce In |
| --- | --- | --- |
| `approvals_case:view` | Grants access to `/dashboard/approvals/:caseId` and the case detail payload. | API (reject `GET /workflow/cases/{id}` when missing) + Angular (hide the page). |
| `approvals_case:action_forward_account` | Allows Dealing Hand to forward to Accounts. | API transition guard + UI button. |
| `approvals_case:action_return_applicant` | Allows returning a case to applicant. | API + UI. |
| `approvals_case:action_resubmit` | Lets applicant resubmit a returned case. | API + applicant portal UI. |
| `approvals_case:action_forward_dr` | Allows Accounts to forward to DR. | API + UI. |
| `approvals_case:action_forward_ar` | Allows DR to forward to AR. | API + UI. |
| `approvals_case:action_assign_inspector` | Allows AR to assign an inspector. | API + UI. |
| `approvals_case:action_inspector_submit` | Allows inspector submission. | API + UI. |
| `approvals_case:action_forward_dr_approval` | Allows AR to send the case for DR approval. | API + UI. |
| `approvals_case:action_dr_final_approval` | Allows DR to grant final approval. | API + UI. |
| `approvals_case:action_joint_reject` | Allows DR/JR to reject. | API + UI. |

The backend must refuse `POST /workflow/cases/{id}/actions` when the caller lacks the corresponding action permission, even if the role matches.

## 4. Frontend Implementation (Angular)

Key files:
- `src/app/core/models/workflow.models.ts`: defines `WorkflowStatus`, `WorkflowCaseDetail`, `WorkflowDocument`, etc.
- `src/app/core/services/workflow-cases.service.ts`: wraps the backend endpoints (inbox, case detail, actions, document download).
- `src/app/pages/application-review/application-review.component.ts` + `.html`: renders case details, timeline, checklist, docs, and exposes action buttons based on `ACTION_CONFIGS`.
- `src/app/pages/approvals-inbox/*`: lists pending cases for staff.

### 4.1 Rendering the Workflow

1. `WorkflowCasesService.getCaseById` fetches details; the component stores them in signals.
2. Action buttons are built from `ACTION_CONFIGS` (mirrors backend matrix) and respond to user clicks.
3. `confirmSelectedAction()` calls `performAction`, displays status messages, and refreshes the view with the response.
4. Documents tab uses `documents()` computed list and `openDocument()` to hit the backend download endpoint.
5. Timeline/history sections simply render the immutable `timeline` array provided by the API.

### 4.2 Applicant Portal

Ensure the applicant-facing modules:
- Detect `RETURNED_APPLICANT` entries in their dashboard.
- Allow editing/resubmitting the application, which calls the same workflow API with the `RESUBMIT` action.
- Upload corrected documents, which the backend stores under the same document model.

### 4.3 Permission-Driven UI

- `ApplicationReviewComponent` retrieves permissions via `RolePermissionsService` and blocks the page when `approvals_case:view` is absent.
- Each entry in `ACTION_CONFIGS` now embeds `requiredPermissions`, so buttons silently drop out when the user lacks the matching claim.
- The quick actions flow double-checks permissions before submitting to the API, surfacing a friendly inline error instead of letting unauthorized requests fail on the network.

## 5. Transition Matrix (Reference)

| Current Status | Actor | Allowed Actions | Next Status |
| --- | --- | --- | --- |
| `SUBMITTED_NEW` | Dealing Hand | `FORWARD_ACCOUNT`, `RETURN_APPLICANT` | `PENDING_ACCOUNT_VERIFY`, `RETURNED_APPLICANT` |
| `RETURNED_APPLICANT` | Applicant | `RESUBMIT` | `SUBMITTED_RESUBMIT` |
| `SUBMITTED_RESUBMIT` | Dealing Hand | `FORWARD_ACCOUNT`, `RETURN_APPLICANT` | `PENDING_ACCOUNT_VERIFY`, `RETURNED_APPLICANT` |
| `PENDING_ACCOUNT_VERIFY` | Account Officer | `FORWARD_DR` | `PENDING_DR_REVIEW` |
| `PENDING_DR_REVIEW` | Deputy Registrar | `FORWARD_AR`, `RETURN_APPLICANT` | `PENDING_AR_REVIEW`, `RETURNED_APPLICANT` |
| `PENDING_AR_REVIEW` | Assistant Registrar | `ASSIGN_INSPECTOR`, `RETURN_APPLICANT` | `PENDING_INSPECTOR_VERIFY`, `RETURNED_APPLICANT` |
| `PENDING_INSPECTOR_VERIFY` | Inspector | `INSPECTOR_SUBMIT` | `PENDING_AR_APPROVAL` |
| `PENDING_AR_APPROVAL` | Assistant Registrar | `FORWARD_DR_APPROVAL`, `RETURN_APPLICANT` | `PENDING_DR_APPROVAL`, `RETURNED_APPLICANT` |
| `PENDING_DR_APPROVAL` | Deputy Registrar | `DR_FINAL_APPROVAL`, `RETURN_APPLICANT`, `JOINT_REJECT` | `APPROVED_PENDING_SIGNING`, `RETURNED_APPLICANT`, `REJECTED` |

Back-end validation should rely on this table; the Angular UI simply hides buttons when the current user lacks the appropriate role.

## 6. Operational Checklist

- [ ] Database tables exist with required columns and indexes.
- [ ] Workflow service enforces transitions, inserts history, and reassigns ownership.
- [ ] API endpoints return data that matches `WorkflowCaseDetail`/`WorkflowCaseSummary`.
- [ ] Document download endpoint works with secure URLs.
- [ ] Notification hooks fire on milestone statuses.
- [ ] Frontend services/components point to the live endpoints and render new fields if added.
- [ ] Applicant portal handles resubmission flows using the same APIs.

Following this blueprint keeps the frontend and backend in sync while satisfying audit and notification requirements from the RFP and Rule 5. Feel free to expand individual sections with architecture diagrams or sequence charts as the implementation progresses.

---

## Module 1 – Registration of Cooperative Societies (FR-REG-2.0 to FR-REG-6.0)

The following sections describe the complete technical design—from PostgreSQL schema to Angular views—for everything between “Application for Registration (Appendix A)” and “Issuance of Digitally Signed Certificate.”

### 1. PostgreSQL Schema

```sql
-- ENUM types
CREATE TYPE user_role AS ENUM (
  'APPLICANT','DEALING_HAND','ACCOUNT_OFFICER','ASSISTANT_REGISTRAR',
  'DEPUTY_REGISTRAR','JOINT_REGISTRAR','INSPECTOR','SUPER_ADMIN'
);

CREATE TYPE application_status AS ENUM (
  'DRAFT','PENDING_DOCUMENTS','PENDING_PAYMENT',
  'SUBMITTED_NEW','SUBMITTED_RESUBMIT','RETURNED_APPLICANT',
  'PENDING_ACCOUNT_VERIFY','PENDING_DR_REVIEW','PENDING_AR_REVIEW',
  'PENDING_INSPECTOR_VERIFY','PENDING_AR_APPROVAL','PENDING_DR_APPROVAL',
  'APPROVED_PENDING_SIGNING','COMPLETED_REGISTERED'
);

CREATE TYPE document_type AS ENUM (
  'BYE_LAWS','MEMBER_PROOF','AFFIDAVIT','IDENTITY_PROOF','FIELD_REPORT','OTHER'
);

CREATE TYPE payment_status AS ENUM ('INITIATED','SUCCESS','FAILED','PENDING');
CREATE TYPE workflow_action AS ENUM ('SUBMITTED','FORWARDED','RETURNED','APPROVED','SIGNED');
CREATE TYPE society_status AS ENUM ('ACTIVE','LIQUIDATED','SUSPENDED');

-- 1. user_profiles
CREATE TABLE user_profiles (
  user_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
  full_name TEXT NOT NULL,
  email CITEXT UNIQUE NOT NULL,
  mobile VARCHAR(15) NOT NULL,
  password_hash TEXT NOT NULL,
  user_role user_role NOT NULL,
  jurisdiction_code VARCHAR(50),
  is_active BOOLEAN NOT NULL DEFAULT TRUE,
  created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
  updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- 2. society_applications
CREATE TABLE society_applications (
  application_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
  user_id UUID NOT NULL REFERENCES user_profiles(user_id),
  application_status application_status NOT NULL DEFAULT 'DRAFT',
  proposed_name TEXT NOT NULL,
  registered_address TEXT,
  area_of_operation TEXT,
  main_objects TEXT,
  class_of_society TEXT,
  liability_type TEXT,
  jurisdiction_code VARCHAR(50),
  human_readable_app_no TEXT UNIQUE,
  created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
  last_updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
  submitted_at TIMESTAMPTZ
);
CREATE INDEX idx_society_applications_user ON society_applications(user_id);
CREATE INDEX idx_society_applications_status ON society_applications(application_status);

-- 3. society_application_members
CREATE TABLE society_application_members (
  member_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
  application_id UUID NOT NULL REFERENCES society_applications(application_id) ON DELETE CASCADE,
  full_name TEXT NOT NULL,
  father_name TEXT,
  age INTEGER,
  occupation TEXT,
  address TEXT,
  shares_subscribed NUMERIC(12,2),
  committee_role TEXT,
  is_committee_member BOOLEAN NOT NULL DEFAULT FALSE,
  created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);
CREATE INDEX idx_members_application ON society_application_members(application_id);

-- 4. application_documents
CREATE TABLE application_documents (
  document_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
  application_id UUID NOT NULL REFERENCES society_applications(application_id) ON DELETE CASCADE,
  document_type document_type NOT NULL,
  original_name TEXT NOT NULL,
  storage_path TEXT NOT NULL,
  mime_type TEXT,
  file_size_bytes BIGINT,
  uploaded_by UUID REFERENCES user_profiles(user_id),
  uploaded_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
  is_active BOOLEAN NOT NULL DEFAULT TRUE
);
CREATE INDEX idx_documents_application ON application_documents(application_id);

-- 5. registration_fee_master
CREATE TABLE registration_fee_master (
  fee_id SERIAL PRIMARY KEY,
  class_of_society TEXT NOT NULL,
  min_share_capital NUMERIC(12,2),
  max_share_capital NUMERIC(12,2),
  fee_amount NUMERIC(12,2) NOT NULL,
  is_active BOOLEAN NOT NULL DEFAULT TRUE
);

-- 6. transactions
CREATE TABLE transactions (
  transaction_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
  application_id UUID NOT NULL REFERENCES society_applications(application_id) ON DELETE CASCADE,
  user_id UUID NOT NULL REFERENCES user_profiles(user_id),
  amount NUMERIC(12,2) NOT NULL,
  currency VARCHAR(5) NOT NULL DEFAULT 'INR',
  gateway_name TEXT NOT NULL,
  gateway_order_id TEXT,
  gateway_txn_id TEXT,
  status payment_status NOT NULL DEFAULT 'INITIATED',
  requested_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
  completed_at TIMESTAMPTZ,
  gateway_response JSONB
);
CREATE INDEX idx_transactions_application ON transactions(application_id);

-- 7. application_workflow_history
CREATE TABLE application_workflow_history (
  history_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
  application_id UUID NOT NULL REFERENCES society_applications(application_id) ON DELETE CASCADE,
  from_user_id UUID REFERENCES user_profiles(user_id),
  to_user_id UUID REFERENCES user_profiles(user_id),
  action workflow_action NOT NULL,
  from_status application_status,
  to_status application_status,
  comments TEXT,
  created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);
CREATE INDEX idx_history_application ON application_workflow_history(application_id);

-- 8. master_societies
CREATE TABLE master_societies (
  society_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
  application_id UUID UNIQUE NOT NULL REFERENCES society_applications(application_id),
  society_name TEXT NOT NULL,
  registration_number TEXT UNIQUE NOT NULL,
  registration_date DATE NOT NULL,
  status society_status NOT NULL DEFAULT 'ACTIVE',
  registered_address TEXT,
  area_of_operation TEXT,
  main_objects TEXT,
  class_of_society TEXT,
  liability_type TEXT,
  created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

-- 9. society_certificate_files
CREATE TABLE society_certificate_files (
  society_id UUID PRIMARY KEY REFERENCES master_societies(society_id) ON DELETE CASCADE,
  certificate_path TEXT NOT NULL,
  registered_bye_laws_path TEXT NOT NULL,
  signed_at TIMESTAMPTZ NOT NULL,
  signed_by_user_id UUID NOT NULL REFERENCES user_profiles(user_id)
);
```

### 2. Backend Architecture (.NET 8 Web API + Dapper + PostgreSQL)

#### Solution Layout

```
src/
  Application/                 # DTOs, Interfaces, Services
  Domain/                      # Entities, Enums, Value Objects
  Infrastructure/
    Persistence/               # Npgsql connection factory + repositories
  WebApi/                      # Controllers, DI, middleware
```

#### Key Interfaces

```csharp
public interface IRegistrationRepository
{
    Task<Guid> CreateDraftAsync(CreateDraftEntity entity);
    Task UpdateDraftAsync(UpdateDraftEntity entity);
    Task<ApplicationDetail?> GetByIdAsync(Guid applicationId);
}

public interface IDocumentRepository
{
    Task<DocumentRecord> InsertAsync(DocumentRecord document);
    Task<IEnumerable<DocumentRecord>> GetByApplicationAsync(Guid applicationId);
    Task<bool> AreMandatoryDocumentsUploadedAsync(Guid applicationId);
}

public interface IPaymentRepository
{
    Task<RegistrationFee> GetFeeAsync(string classOfSociety, decimal shareCapital);
    Task<Guid> InsertTransactionAsync(TransactionRecord txn);
    Task UpdateTransactionStatusAsync(Guid txnId, payment_status status, string? gatewayTxnId, string? responseJson);
}

public interface IWorkflowRepository
{
    Task InsertHistoryAsync(WorkflowHistoryRecord record);
    Task AssignToRoleAsync(Guid applicationId, user_role role);
    Task<IEnumerable<WorkflowWorkItem>> GetWorkItemsAsync(user_role role, Guid userId);
}

public interface ISocietyRepository
{
    Task<Guid> CreateSocietyAsync(SocietyRecord record);
    Task SaveCertificateFilesAsync(Guid societyId, CertificateFileRecord fileRecord);
}
```

#### Sample Repository (Dapper)

```csharp
public class RegistrationRepository : IRegistrationRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public RegistrationRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<Guid> CreateDraftAsync(CreateDraftEntity entity)
    {
        const string sql = @"
            INSERT INTO society_applications
            (application_id, user_id, proposed_name, class_of_society, liability_type, application_status)
            VALUES (@ApplicationId, @UserId, @ProposedName, @ClassOfSociety, @LiabilityType, 'DRAFT')
            RETURNING application_id;";

        await using var conn = await _connectionFactory.CreateAsync();
        return await conn.ExecuteScalarAsync<Guid>(sql, entity);
    }

    public async Task UpdateDraftAsync(UpdateDraftEntity entity)
    {
        const string sql = @"
            UPDATE society_applications
            SET registered_address = @RegisteredAddress,
                area_of_operation = @AreaOfOperation,
                main_objects = @MainObjects,
                last_updated_at = NOW()
            WHERE application_id = @ApplicationId;";

        await using var conn = await _connectionFactory.CreateAsync();
        await conn.ExecuteAsync(sql, entity);
    }

    public async Task<ApplicationDetail?> GetByIdAsync(Guid applicationId)
    {
        const string sql = @"
            SELECT sa.*, u.full_name AS applicant_name
            FROM society_applications sa
            JOIN user_profiles u ON u.user_id = sa.user_id
            WHERE sa.application_id = @ApplicationId;";

        await using var conn = await _connectionFactory.CreateAsync();
        return await conn.QuerySingleOrDefaultAsync<ApplicationDetail>(sql, new { ApplicationId = applicationId });
    }
}
```

#### Sample Service (RegistrationService)

```csharp
public class RegistrationService : IRegistrationService
{
    private readonly IRegistrationRepository _registrationRepository;
    private readonly IWorkflowRepository _workflowRepository;

    public RegistrationService(
        IRegistrationRepository registrationRepository,
        IWorkflowRepository workflowRepository)
    {
        _registrationRepository = registrationRepository;
        _workflowRepository = workflowRepository;
    }

    public async Task<Guid> CreateDraftAsync(CreateDraftDto dto, Guid userId)
    {
        var entity = new CreateDraftEntity
        {
            ApplicationId = Guid.NewGuid(),
            UserId = userId,
            ProposedName = dto.ProposedName.Trim(),
            ClassOfSociety = dto.ClassOfSociety,
            LiabilityType = dto.LiabilityType
        };

        var applicationId = await _registrationRepository.CreateDraftAsync(entity);
        await _workflowRepository.InsertHistoryAsync(new WorkflowHistoryRecord
        {
            ApplicationId = applicationId,
            Action = workflow_action.SUBMITTED,
            Comments = "Draft created",
            CreatedAt = DateTime.UtcNow,
            FromStatus = application_status.DRAFT,
            ToStatus = application_status.DRAFT
        });
        return applicationId;
    }

    public async Task SubmitFormAsync(Guid applicationId, SubmitFormDto dto)
    {
        await _registrationRepository.UpdateDraftAsync(new UpdateDraftEntity
        {
            ApplicationId = applicationId,
            RegisteredAddress = dto.RegisteredAddress,
            AreaOfOperation = dto.AreaOfOperation,
            MainObjects = dto.MainObjects
        });

        // Move to PENDING_DOCUMENTS
        await _workflowRepository.InsertHistoryAsync(new WorkflowHistoryRecord
        {
            ApplicationId = applicationId,
            Action = workflow_action.SUBMITTED,
            FromStatus = application_status.DRAFT,
            ToStatus = application_status.PENDING_DOCUMENTS,
            Comments = "Applicant submitted Appendix A form"
        });
    }
}
```

#### Sample Controller

```csharp
[ApiController]
[Route("api/registrations")]
public class RegistrationController : ControllerBase
{
    private readonly IRegistrationService _registrationService;

    public RegistrationController(IRegistrationService registrationService)
    {
        _registrationService = registrationService;
    }

    [HttpPost]
    public async Task<IActionResult> CreateDraft([FromBody] CreateDraftRequest request)
    {
        var userId = User.GetUserId();
        var applicationId = await _registrationService.CreateDraftAsync(request.ToDto(), userId);
        return CreatedAtAction(nameof(GetById), new { id = applicationId }, new { applicationId });
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var application = await _registrationService.GetDetailAsync(id);
        return application is null ? NotFound() : Ok(application);
    }

    [HttpPost("{id:guid}/submit-form")]
    public async Task<IActionResult> SubmitForm(Guid id, [FromBody] SubmitFormRequest request)
    {
        await _registrationService.SubmitFormAsync(id, request.ToDto());
        return NoContent();
    }
}
```

*(Implement additional controllers for documents, payments, workflow actions, and certificate signing as described earlier. Each should call into its respective service and repository.)*

### 3. Angular Frontend (Standalone Components + Signals)

#### Project Structure

```
src/app/modules/registration/
  registration-routing.module.ts
  registration.module.ts
  components/
    registration-list/
    registration-wizard/
    registration-documents/
    registration-payment/
    registration-summary/
    certificate-download/
  services/
    registration.service.ts
    document.service.ts
    payment.service.ts
    certificate.service.ts

src/app/modules/workflow/
  workflow-routing.module.ts
  workflow.module.ts
  components/
    inbox-list/
    application-detail/
    field-report/
  services/
    workflow.service.ts
```

#### Registration Wizard (Reactive Form Skeleton)

```ts
@Component({
  selector: 'app-registration-wizard',
  templateUrl: './registration-wizard.component.html',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule]
})
export class RegistrationWizardComponent implements OnInit {
  private readonly registrationService = inject(RegistrationService);
  stepIndex = signal(0);
  readonly form = this.fb.group({
    proposedName: ['', Validators.required],
    classOfSociety: ['', Validators.required],
    liabilityType: ['', Validators.required],
    registeredAddress: ['', Validators.required],
    areaOfOperation: ['', Validators.required],
    mainObjects: ['', Validators.required],
    members: this.fb.array<MemberForm[]>([]),
  });

  constructor(private readonly fb: NonNullableFormBuilder) {}

  ngOnInit(): void {
    // Load draft if needed
  }

  addMember(): void {
    const group = this.fb.group({
      fullName: ['', Validators.required],
      fatherName: [''],
      age: [null, Validators.min(18)],
      occupation: [''],
      address: ['', Validators.required],
      sharesSubscribed: [0, Validators.min(1)],
      isCommitteeMember: [false]
    });
    (this.form.controls.members as FormArray).push(group);
  }

  async saveStep(): Promise<void> {
    const dto = this.form.getRawValue();
    await this.registrationService.saveDraft(dto);
    this.stepIndex.update((idx) => Math.min(idx + 1, 2));
  }
}
```

#### Registration Service (Angular)

```ts
@Injectable({ providedIn: 'root' })
export class RegistrationService {
  constructor(private readonly http: HttpClient) {}

  saveDraft(dto: RegistrationDraftDto) {
    return firstValueFrom(this.http.put(`/api/registrations/${dto.applicationId}`, dto));
  }

  submitForm(applicationId: string) {
    return firstValueFrom(
      this.http.post(`/api/registrations/${applicationId}/submit-form`, {})
    );
  }
}
```

#### Workflow Module Components

- `InboxListComponent`: calls `workflow.service.getWorkItems()` and renders cards similar to the existing Approvals inbox.
- `ApplicationDetailComponent`: reuses the layout from `application-review.component` but subscribes to real API data, showing actions (Forward, Return, Approve).
- `FieldReportComponent`: inspector-only view to upload `FIELD_REPORT` document and call `workflow.service.submitInspection()` (moving status to `PENDING_AR_APPROVAL`).

#### Routing

```ts
const routes: Routes = [
  {
    path: 'registrations',
    canActivate: [authGuard],
    children: [
      { path: '', component: RegistrationListComponent },
      { path: 'new', component: RegistrationWizardComponent },
      { path: ':id/documents', component: RegistrationDocumentsComponent },
      { path: ':id/payment', component: RegistrationPaymentComponent },
      { path: ':id/summary', component: RegistrationSummaryComponent },
      { path: ':id/certificate', component: CertificateDownloadComponent },
    ],
  },
  {
    path: 'workflow',
    canActivate: [roleGuard(['DEALING_HAND','ACCOUNT_OFFICER','ASSISTANT_REGISTRAR','DEPUTY_REGISTRAR','INSPECTOR'])],
    children: [
      { path: 'inbox', component: InboxListComponent },
      { path: 'applications/:id', component: ApplicationDetailComponent },
    ],
  },
];
```

### 4. Frontend–Backend Parity Checklist

| Requirement | Status | Notes |
| --- | --- | --- |
| Appendix A form capture | **Not yet implemented** | Build RegistrationWizard with API endpoints `/api/registrations`. |
| Document upload (Bye-laws, proofs) | **Backend + Frontend needed** | Use `/api/registrations/{id}/documents` (multipart) + Angular component. |
| Payment gateway integration | **Backend service + Angular flow needed** | PaymentService + PaymentComponent; handle callbacks + locking. |
| Workflow actions | **Angular UI present (ApplicationReview) but API missing** | Implement WorkflowController & service described above. |
| Digitally signed certificate | **Not implemented** | Build CertificateService + DSC integration, store PDFs, update MasterSocieties. |

Delivering the above schema and code structure will align both frontend and backend with FR-REG-2.0 through FR-REG-6.0, enabling applicants and internal officers to process real registration cases end-to-end.

### 5. Current Repository Snapshot

As of this commit, the Angular repo contains UI scaffolding but no production backend wiring:

- **Frontend**  
  - `src/app/pages/application-review` and `src/app/pages/approvals-inbox` render the internal workflow views but rely on mock data (sample case arrays or fallback builders). They call `WorkflowCasesService`, which still points to `/workflow/*` endpoints that are not implemented anywhere in this repo.  
  - No applicant-facing registration wizard, document uploader, or payment flow exists yet. The doc sections above should be used as blueprints when those modules are built.

- **Backend**  
  - There is no .NET Web API project inside `rcspbangular`; the backend services mentioned in the architecture must live in the server-side solution (e.g., `UserManagementService`, `RcsPunjabCoperateSociety`, or a new `WorkflowService`). None of the registration tables (`society_applications`, etc.) are present in the checked-in SQL scripts.  
  - Payment gateway, workflow transitions, and certificate signing endpoints are therefore pending entirely on the backend.

To move forward, create the PostgreSQL schema and .NET services described above, update `environment*.ts` with the actual API base URLs, and then replace the UI mock fallbacks with live API calls and modules. Once real data flows, this document’s end-to-end design will match the codebase across both tiers.
