# Workflow Notes Persistence

This document outlines the proposed persistence model and API surface to store the internal noting entries captured from the approvals work centre.

## Database Table Structure

```sql
CREATE TABLE workflow_notes (
  note_id            UUID PRIMARY KEY DEFAULT gen_random_uuid(),
  case_id            UUID NOT NULL REFERENCES workflow_cases(case_id) ON DELETE CASCADE,
  visibility         VARCHAR(32) NOT NULL CHECK (visibility IN ('internal', 'external')),
  message            TEXT NOT NULL,
  created_by_user_id UUID NOT NULL REFERENCES users(user_id),
  created_by_name    VARCHAR(255) NOT NULL,
  created_on         TIMESTAMPTZ NOT NULL DEFAULT NOW(),
  updated_on         TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_workflow_notes_case ON workflow_notes(case_id, created_on DESC);
```

Key points:
- `case_id` ties each note to the approvals workflow case.
- Separate `created_by_user_id` and `created_by_name` retain attribution even if the user record changes.
- `visibility` lets us reuse the table if external (applicant visible) notes are required.
- The descending index speeds up listing notes for a case in reverse chronological order.

## Backend Logic

Expose REST endpoints under `/workflow/cases/:caseId/notes` handled by the workflow service.

1. `GET /workflow/cases/:caseId/notes`
   - Authorize the caller for `approvals_case:view`.
   - Ensure `caseId` exists and the user is assigned/has scope for it.
   - Query the table above ordered by `created_on DESC`.
   - Return DTO:
     ```json
     [
       {
         "id": "note-id",
         "message": "text",
         "visibility": "internal",
         "createdBy": "Officer Name",
         "createdOn": "2024-05-03T11:30:00.000Z"
       }
     ]
     ```

2. `POST /workflow/cases/:caseId/notes`
   - Authorize the caller for `approvals_case:view` (or a more specific `approvals_case:add_note`).
   - Validate payload `{ message: string; visibility: 'internal' | 'external' }`.
   - Persist the new record using the caller’s user id/name.
   - Return the stored note DTO (same shape as above) so the UI can insert it optimistically.

3. Optional: hook `GET /workflow/cases/:caseId` to embed the latest note list by calling into the same repository method, so existing clients keep working.

### Data Access Layer

Pseudo-code for the repository/service:

```ts
async function addNote(caseId: UUID, user: User, dto: NoteRequest): Promise<WorkflowNote> {
  await assertCaseAccessible(caseId, user);

  const record = await db.one<WorkflowNoteRecord>(
    `INSERT INTO workflow_notes
     (case_id, visibility, message, created_by_user_id, created_by_name)
     VALUES ($1, $2, $3, $4, $5)
     RETURNING note_id, visibility, message, created_by_name, created_on`,
    [caseId, dto.visibility, dto.message.trim(), user.id, user.name]
  );

  return mapDbNote(record);
}
```

### Mapping Helper

```ts
function mapDbNote(row: WorkflowNoteRecord): WorkflowNote {
  return {
    id: row.note_id,
    message: row.message,
    visibility: row.visibility,
    createdBy: row.created_by_name,
    createdOn: row.created_on.toISOString(),
  };
}
```

Include the returned note list inside the overall `WorkflowCaseDetail` response so the Angular client (see `WorkflowCaseDetail.notes`) stays in sync.

