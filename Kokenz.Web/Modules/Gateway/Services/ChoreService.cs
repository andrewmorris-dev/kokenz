using Kokenz.Shared.App.Chores;
using Kokenz.Shared.Results;
using Kokenz.Web.Platform.Core.Endpoints;
using Kokenz.Web.Platform.Core.Handler;
using SharedApproveChoreOccurrence = Kokenz.Web.Shared.Planning.Chores.ApproveChoreOccurrence;
using SharedCompleteChoreOccurrence = Kokenz.Web.Shared.Planning.Chores.CompleteChoreOccurrence;
using SharedCreateChoreAssignment = Kokenz.Web.Shared.Planning.Chores.CreateChoreAssignment;
using SharedGetChoreAssignments = Kokenz.Web.Shared.Planning.Chores.GetChoreAssignments;
using SharedGetMyChoreOccurrences = Kokenz.Web.Shared.Planning.Chores.GetMyChoreOccurrences;
using SharedGetPendingChoreOccurrences = Kokenz.Web.Shared.Planning.Chores.GetPendingChoreOccurrences;
using SharedRejectChoreOccurrence = Kokenz.Web.Shared.Planning.Chores.RejectChoreOccurrence;

namespace Kokenz.Web.Modules.Gateway.Services;

/// <summary>
/// Gateway (BFF) implementation of <see cref="IChoreService"/>.
/// </summary>
public sealed class ChoreService(
    HandlerInvoker handler,
    IEnumerable<IExceptionProblemMapper> problemMappers) : IChoreService
{
    public async Task<Result<Guid>> CreateAssignment(ChoreAssignmentCreateRequest request, CancellationToken cancellationToken = default)
    {
        SharedCreateChoreAssignment.Response response;

        try
        {
            response = await handler.Execute<SharedCreateChoreAssignment.Request, SharedCreateChoreAssignment.Response>(
                new SharedCreateChoreAssignment.Request(
                    request.ChildProfileId,
                    request.Name,
                    request.TokenAmount,
                    request.RequiresApproval,
                    request.RecurrenceUnit,
                    request.RecurrenceInterval,
                    request.Weekdays,
                    request.FirstDueAtUtc,
                    request.OpensBeforeDueMinutes,
                    request.ClosesAfterDueMinutes,
                    request.EndsOnUtc),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return GatewayResultMapper.FromException<Guid>(
                ex,
                problemMappers,
                fallbackTitle: "Failed to create chore assignment.");
        }

        return Result<Guid>.Success(response.AssignmentId);
    }

    public async Task<Result<ChoreAssignmentsListModel>> GetAssignments(
        Guid? childProfileId = null,
        CancellationToken cancellationToken = default)
    {
        SharedGetChoreAssignments.Response response;

        try
        {
            response = await handler.Execute<SharedGetChoreAssignments.Request, SharedGetChoreAssignments.Response>(
                new SharedGetChoreAssignments.Request(childProfileId),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return GatewayResultMapper.FromException<ChoreAssignmentsListModel>(
                ex,
                problemMappers,
                fallbackTitle: "Failed to load chore assignments.");
        }

        var items = response.Assignments
            .Select(MapAssignment)
            .ToList();

        return Result<ChoreAssignmentsListModel>.Success(new ChoreAssignmentsListModel(items));
    }

    public async Task<Result<ChoreOccurrencesListModel>> GetMyOccurrences(int take = 50, CancellationToken cancellationToken = default)
    {
        SharedGetMyChoreOccurrences.Response response;

        try
        {
            response = await handler.Execute<SharedGetMyChoreOccurrences.Request, SharedGetMyChoreOccurrences.Response>(
                new SharedGetMyChoreOccurrences.Request(take),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return GatewayResultMapper.FromException<ChoreOccurrencesListModel>(
                ex,
                problemMappers,
                fallbackTitle: "Failed to load chore occurrences.");
        }

        var items = response.Occurrences
            .Select(MapOccurrence)
            .ToList();

        return Result<ChoreOccurrencesListModel>.Success(new ChoreOccurrencesListModel(items));
    }

    public async Task<Result<ChoreOccurrencesListModel>> GetPendingOccurrences(int take = 50, CancellationToken cancellationToken = default)
    {
        SharedGetPendingChoreOccurrences.Response response;

        try
        {
            response = await handler.Execute<SharedGetPendingChoreOccurrences.Request, SharedGetPendingChoreOccurrences.Response>(
                new SharedGetPendingChoreOccurrences.Request(take),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return GatewayResultMapper.FromException<ChoreOccurrencesListModel>(
                ex,
                problemMappers,
                fallbackTitle: "Failed to load pending chore occurrences.");
        }

        var items = response.Occurrences
            .Select(MapOccurrence)
            .ToList();

        return Result<ChoreOccurrencesListModel>.Success(new ChoreOccurrencesListModel(items));
    }

    public async Task<Result<ChoreOccurrenceModel>> CompleteOccurrence(Guid occurrenceId, CancellationToken cancellationToken = default)
    {
        SharedCompleteChoreOccurrence.Response response;

        try
        {
            response = await handler.Execute<SharedCompleteChoreOccurrence.Request, SharedCompleteChoreOccurrence.Response>(
                new SharedCompleteChoreOccurrence.Request(occurrenceId),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return GatewayResultMapper.FromException<ChoreOccurrenceModel>(
                ex,
                problemMappers,
                fallbackTitle: "Failed to complete chore occurrence.");
        }

        return Result<ChoreOccurrenceModel>.Success(MapOccurrence(response.Occurrence));
    }

    public async Task<Result<ChoreOccurrenceModel>> ApproveOccurrence(
        Guid occurrenceId,
        string? reason = null,
        CancellationToken cancellationToken = default)
    {
        SharedApproveChoreOccurrence.Response response;

        try
        {
            response = await handler.Execute<SharedApproveChoreOccurrence.Request, SharedApproveChoreOccurrence.Response>(
                new SharedApproveChoreOccurrence.Request(occurrenceId, reason),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return GatewayResultMapper.FromException<ChoreOccurrenceModel>(
                ex,
                problemMappers,
                fallbackTitle: "Failed to approve chore occurrence.");
        }

        return Result<ChoreOccurrenceModel>.Success(MapOccurrence(response.Occurrence));
    }

    public async Task<Result<ChoreOccurrenceModel>> RejectOccurrence(
        Guid occurrenceId,
        string? reason = null,
        CancellationToken cancellationToken = default)
    {
        SharedRejectChoreOccurrence.Response response;

        try
        {
            response = await handler.Execute<SharedRejectChoreOccurrence.Request, SharedRejectChoreOccurrence.Response>(
                new SharedRejectChoreOccurrence.Request(occurrenceId, reason),
                cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return GatewayResultMapper.FromException<ChoreOccurrenceModel>(
                ex,
                problemMappers,
                fallbackTitle: "Failed to reject chore occurrence.");
        }

        return Result<ChoreOccurrenceModel>.Success(MapOccurrence(response.Occurrence));
    }

    private static ChoreAssignmentModel MapAssignment(Kokenz.Web.Shared.Planning.Chores.ChoreAssignmentItem assignment)
        => new(
            assignment.Id,
            assignment.ChildProfileId,
            assignment.Name,
            assignment.TokenAmount,
            assignment.RequiresApproval,
            assignment.RecurrenceUnit,
            assignment.RecurrenceInterval,
            assignment.Weekdays,
            assignment.FirstDueAtUtc,
            assignment.OpensBeforeDueMinutes,
            assignment.ClosesAfterDueMinutes,
            assignment.EndsOnUtc);

    private static ChoreOccurrenceModel MapOccurrence(Kokenz.Web.Shared.Planning.Chores.ChoreOccurrenceItem occurrence)
        => new(
            occurrence.Id,
            occurrence.AssignmentId,
            occurrence.ChildProfileId,
            occurrence.ChoreName,
            occurrence.TokenAmount,
            occurrence.RequiresApproval,
            occurrence.DueAtUtc,
            occurrence.OpensAtUtc,
            occurrence.ClosesAtUtc,
            occurrence.Status,
            occurrence.CompletedByProfileId,
            occurrence.CompletedOnUtc,
            occurrence.DecidedByProfileId,
            occurrence.DecidedOnUtc,
            occurrence.DecisionReason);
}
