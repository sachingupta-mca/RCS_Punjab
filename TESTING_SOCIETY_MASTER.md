# Society Master Integration - Testing Guide

## Current Implementation Status

✅ **Repository Code**: Complete and correct in [`SocietyMasterRepository.cs`](file:///Users/prashantverma/dotnet_core/RcsPunjab/RCS_Punjab/RcsPunjabCoperateSociety/Repositories/SocietyMasterRepository.cs)  
✅ **Service Layer**: Complete in [`ApplicationRegistrationService.cs`](file:///Users/prashantverma/dotnet_core/RcsPunjab/RCS_Punjab/RcsPunjabCoperateSociety/Services/ApplicationRegistrationService.cs#L256-L325)  
✅ **API Endpoint**: Available at `POST /api/ApplicationRegistration/{applicationId}/issue-certificate`  
✅ **Dependency Injection**: Registered in [`ServiceCollectionExtensions.cs`](file:///Users/prashantverma/dotnet_core/RcsPunjab/RCS_Punjab/RcsPunjabCoperateSociety/Configurations/ServiceCollectionExtensions.cs)

## Why Entries May Not Be Stored

The implementation is **correct**, but entries won't be stored automatically. Here's why:

### ⚠️ IMPORTANT: Manual Action Required

The society master record is **NOT created automatically** when an application is approved. You must:

1. **Approve the application** (status becomes `APPROVED_PENDING_SIGNING`)
2. **Manually call the certificate issuance endpoint** (this creates the society record)

### The Flow

```mermaid
graph LR
    A[DR Approves Application] --> B[Status: APPROVED_PENDING_SIGNING]
    B --> C[AR Issues Certificate]
    C --> D[Call POST /issue-certificate]
    D --> E[Society Master Created]
    E --> F[User Mapped to Society]
    F --> G[User Role Updated]
```

## How to Test

### Step 1: Get an Approved Application

Find or create an application in `APPROVED_PENDING_SIGNING` status:

```sql
SELECT application_id, application_number, current_status_code, applicant_user_id
FROM application_registration
WHERE current_status_code = 'APPROVED_PENDING_SIGNING'
LIMIT 1;
```

### Step 2: Call the Certificate Issuance Endpoint

Using Postman or curl:

```bash
POST http://localhost:5122/api/ApplicationRegistration/{applicationId}/issue-certificate
Authorization: Bearer {your-jwt-token}
Content-Type: application/json

{
  "registrationDate": "2026-01-14",
  "certificateNumber": "RCS/PB/2026/00001",
  "certificatePath": "/certificates/2026/00001.pdf",
  "certificateIssuedOn": "2026-01-14T12:00:00Z"
}
```

### Step 3: Verify Database Records

```sql
-- Check society_master
SELECT * FROM society_master
WHERE application_id = '{your-application-id}';

-- Check society_user_map
SELECT sum.*, sm.society_name
FROM society_user_map sum
JOIN society_master sm ON sm.society_id = sum.society_id
WHERE sm.application_id = '{your-application-id}';

-- Check user roles (should have 'societyuser' role now)
SELECT u.email, r.role_key, r.role_name
FROM users u
JOIN user_roles ur ON ur.user_id = u.id
JOIN roles r ON r.id = ur.role_id
WHERE u.id = '{applicant-user-id}';
```

## What Happens When You Call the Endpoint

The [`UpsertFromApplicationAsync`](file:///Users/prashantverma/dotnet_core/RcsPunjab/RCS_Punjab/RcsPunjabCoperateSociety/Repositories/SocietyMasterRepository.cs#L25-L201) method executes in a single transaction:

1. **Insert into society_master**:
   - Generates `society_id`
   - Copies data from `application_registration` and `society_contact_details`
   - Stores certificate information
2. **Insert into society_user_map**:
   - Maps `applicant_user_id` to `society_id`
   - Sets `is_primary = TRUE`
3. **Update user roles**:
   - Adds `societyuser` role
   - Removes `applicant` role

## Troubleshooting

### If Tables Don't Exist

Run the create table scripts from your original request:

```sql
CREATE TABLE IF NOT EXISTS society_master (
    society_id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    application_id UUID UNIQUE NOT NULL,
    society_name VARCHAR(255) NOT NULL,
    registration_number VARCHAR(100) NOT NULL,
    registration_date DATE NOT NULL,
    status VARCHAR(50) NOT NULL DEFAULT 'ACTIVE',
    registered_address TEXT,
    area_of_operations TEXT,
    type_of_society_id INT,
    applicable_act_id INT,
    district_id INT,
    certificate_number VARCHAR(100),
    certificate_path VARCHAR(500),
    certificate_issued_on TIMESTAMP,
    certificate_issued_by UUID,
    created_on TIMESTAMP NOT NULL DEFAULT NOW(),
    created_by UUID
);

CREATE TABLE IF NOT EXISTS society_user_map (
    society_id UUID NOT NULL,
    user_id UUID NOT NULL,
    is_primary BOOLEAN NOT NULL DEFAULT FALSE,
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    created_on TIMESTAMP NOT NULL DEFAULT NOW(),
    created_by UUID,
    PRIMARY KEY (society_id, user_id)
);
```

### If Endpoint Returns Error

Common errors and solutions:

| Error            | Cause                     | Solution                                                                |
| ---------------- | ------------------------- | ----------------------------------------------------------------------- |
| 404 Not Found    | Application doesn't exist | Check application_id is valid                                           |
| 409 Conflict     | Wrong status              | Application must be in `APPROVED_PENDING_SIGNING` status                |
| 409 Conflict     | Missing society details   | Society contact details must exist                                      |
| 401 Unauthorized | Missing/invalid token     | Ensure valid JWT token with `registration:issue_certificate` permission |

### Check Logs

The service logs key operations:

```
[INF] Issuing certificate for application {ApplicationId} with certificate number {CertificateNumber}
[INF] Successfully created society {SocietyId} from application {ApplicationId}
```

## Next Steps

To automate this process, you could:

1. **Add to Workflow**: Integrate certificate issuance into the approval workflow action
2. **Create UI**: Build a frontend form for Assistant Registrar to issue certificates
3. **Auto-generate Certificate Numbers**: Add logic to generate sequential certificate numbers

## Database Connection

Make sure your connection string in `appsettings.json` is correct:

```json
{
  "Database": {
    "ConnectionString": "Host=localhost;Database=your_db_name;Username=your_user;Password=your_password"
  }
}
```
