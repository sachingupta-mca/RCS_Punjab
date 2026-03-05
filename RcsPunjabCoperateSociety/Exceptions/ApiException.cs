using System;
using Microsoft.AspNetCore.Http;

namespace RcsPunjabCoperateSociety.Exceptions;

public abstract class ApiException : Exception
{
    protected ApiException(string message, int statusCode, object? details = null)
        : base(message)
    {
        StatusCode = statusCode;
        Details = details;
    }

    public int StatusCode { get; }
    public object? Details { get; }
}

public sealed class WorkflowCaseNotFoundException : ApiException
{
    public WorkflowCaseNotFoundException(Guid caseId)
        : base($"Workflow case {caseId} was not found.", StatusCodes.Status404NotFound)
    {
    }
}

public sealed class WorkflowActionValidationException : ApiException
{
    public WorkflowActionValidationException(string message, object? details = null)
        : base(message, StatusCodes.Status400BadRequest, details)
    {
    }
}

public sealed class WorkflowChecklistItemNotFoundException : ApiException
{
    public WorkflowChecklistItemNotFoundException(Guid caseId, string itemId)
        : base(
            $"Checklist item '{itemId}' was not found for workflow case {caseId}.",
            StatusCodes.Status404NotFound)
    {
    }
}

public sealed class BadRequestException : ApiException
{
    public BadRequestException(string message, object? details = null)
        : base(message, StatusCodes.Status400BadRequest, details)
    {
    }
}

public sealed class NotFoundException : ApiException
{
    public NotFoundException(string message, object? details = null)
        : base(message, StatusCodes.Status404NotFound, details)
    {
    }
}

public sealed class ConflictException : ApiException
{
    public ConflictException(string message, object? details = null)
        : base(message, StatusCodes.Status409Conflict, details)
    {
    }
}
