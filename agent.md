# Agent Workflow & Action Button Journey

This document explains the technical workflow of the "Action Buttons" in the RCS Punjab application. It traces the journey from a user clicking a button in the Angular frontend to the database update in the .NET backend.

## 1. High-Level Architecture

- **Frontend (Angular)**: Renders buttons based on user permissions and current case status.
- **API (ASP.NET Core)**: Exposes endpoints to fetch available actions and perform them.
- **Service Layer (`WorkflowCasesService`)**: Logic core. Validates rules, permissions, and executes transitions.
- **Definitions (`WorkflowMasterDefinitions`)**: Static configuration of all possible states and transitions.
- **Database**: Stores the current state and history of every case.

## 2. Action Button Journey (Step-by-Step)

### Step 1: Frontend Rendering (`application-review.component.html`)

The buttons you see (e.g., "Forward to Deputy Registrar", "Approve", "Return") are not hardcoded. They are dynamic.

- **Code**: `@for (action of availableActions(); ...)`
- **Logic**: The component fetches a list of _Action Configs_ from the backend.
- It filters them:
  - **Permission Check**: Does the user have the right role?
  - **State Check**: Is this action allowed for the current case status?

### Step 2: User Click (`application-review.component.ts`)

When a user clicks a button:

1.  **`selectAction(action)`**: The action is selected.
2.  **`confirmSelectedAction()`**: The user confirms (optionally adding remarks).
3.  **API Call**: The app calls `WorkflowCasesService.performAction(caseId, payload)`.
    - **Payload**: Contains the `action` key (e.g., `"FORWARD_DR"`) and any `remarks`.

### Step 3: API Controller (`WorkflowController.cs`)

The request hits `[HttpPost("cases/{caseId}/actions")]`.

- It simply delegates the work to `_workflowService.PerformActionAsync(...)`.

### Step 4: Core Logic (`WorkflowCasesService.cs`)

This is where the magic happens. The `PerformActionAsync` method follows this strict flow:

1.  **Load Case**: Fetches the current state of the application (e.g., Status = `PENDING_ACCOUNT_VERIFY`).
2.  **Resolve Definition**: Looks up the requested action (e.g., `"FORWARD_DR"`) in `WorkflowMasterDefinitions`.
3.  **Permission Check**:
    - Calls `_permissionClient.HasPermissionAsync` to ensure the logged-in user is actually allowed to perform this action.
    - Example: Only an Account Officer can perform `FORWARD_DR` from the `PENDING_ACCOUNT_VERIFY` stage.
4.  **Transition Plan**: Determines the **Target Status**.
    - If the action is `"FORWARD_DR"`, the definition says `ToStatus = "PENDING_DR_REVIEW"`.
5.  **Persist**: Calls `_workflowRepository.PersistWorkflowTransitionAsync` to:
    - Update the case status in the database.
    - Add an entry to the **History/Timeline**.

### Step 5: Database Update

The case status is updated, and the UI reloads to reflect the new state (e.g., now `PENDING_DR_REVIEW`).

## 3. Key Files Structure

| File                                  | Purpose                                                                                                            |
| :------------------------------------ | :----------------------------------------------------------------------------------------------------------------- |
| **`WorkflowMasterDefinitions.cs`**    | **The Rulebook.** Defines every Status and Action. (e.g., "From Status A, you can go to Status B using Action X"). |
| **`WorkflowCasesService.cs`**         | **The Enforcer.** Executes the rules. Handles logic like "If creating a society, generate a Certificate Number".   |
| **`WorkflowController.cs`**           | **The Gateway.** Receives HTTP requests and passes them to the service.                                            |
| **`application-review.component.ts`** | **The Interface.** Handles user interaction, file uploads, and calling the API.                                    |

## 4. Example Flow: "Forward to Deputy Registrar"

1.  **Current Status**: `PENDING_ACCOUNT_VERIFY`
2.  **User**: Account Officer
3.  **Action**: "Forward to Deputy Registrar" (`FORWARD_DR`)
4.  **Backend Check**:
    - Look up `FORWARD_DR`.
    - Allowed From? Yes, `PENDING_ACCOUNT_VERIFY`.
    - Target? `PENDING_DR_REVIEW`.
5.  **Result**: Case status changes to `PENDING_DR_REVIEW`.

## 5. Adding a New Action (How-To)

To add a new button/workflow step, you typically need to:

1.  **Define it** in `WorkflowMasterDefinitions.cs` (Add to `Actions` dictionary).
2.  **Assign Permissions** in `PermissionSeeder.cs` (or database).
3.  **Handle Logic** in `WorkflowCasesService.cs` (if it does something special besides just changing status).
