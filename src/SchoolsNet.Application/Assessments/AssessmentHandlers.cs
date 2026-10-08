using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Records;
using SchoolsNet.Domain.Assessments;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.Assessments;

public sealed record ListStatutoryAssessmentsQuery(Guid? PupilId, string? AssessmentType, string? AcademicYear);

public sealed class ListStatutoryAssessmentsHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IStatutoryAssessmentRepository _results;
    private readonly IPupilRepository _pupils;

    public ListStatutoryAssessmentsHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IStatutoryAssessmentRepository results,
        IPupilRepository pupils)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _results = results;
        _pupils = pupils;
    }

    public async Task<Result<IReadOnlyList<StatutoryAssessmentDto>>> HandleAsync(
        ListStatutoryAssessmentsQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.AssessmentsAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<IReadOnlyList<StatutoryAssessmentDto>>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        var results = await _results.ListAsync(query.PupilId, query.AssessmentType, query.AcademicYear, cancellationToken);
        var pupils = (await _pupils.ListByIdsAsync(results.Select(r => r.PupilId).Distinct(), cancellationToken))
            .ToDictionary(p => p.Id);
        return Result.Success<IReadOnlyList<StatutoryAssessmentDto>>(results.Select(r => Map(r, pupils)).ToList());
    }

    internal static StatutoryAssessmentDto Map(
        StatutoryAssessmentResult result,
        IReadOnlyDictionary<Guid, Domain.People.Pupil> pupils)
    {
        pupils.TryGetValue(result.PupilId, out var pupil);
        return new StatutoryAssessmentDto(
            result.Id,
            result.PupilId,
            pupil?.Name.GivenName ?? string.Empty,
            pupil?.Name.FamilyName ?? string.Empty,
            result.AssessmentType,
            result.Subject,
            result.AcademicYear,
            result.Result,
            result.ResultDate);
    }
}

public sealed record RecordStatutoryAssessmentCommand(
    Guid PupilId,
    string AssessmentType,
    string Subject,
    string AcademicYear,
    string Result,
    DateOnly ResultDate);

public sealed class RecordStatutoryAssessmentHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IStatutoryAssessmentRepository _results;
    private readonly IPupilRepository _pupils;
    private readonly IAuditWriter _audit;

    public RecordStatutoryAssessmentHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IStatutoryAssessmentRepository results,
        IPupilRepository pupils,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _results = results;
        _pupils = pupils;
        _audit = audit;
    }

    public async Task<Result<StatutoryAssessmentDto>> HandleAsync(
        RecordStatutoryAssessmentCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.AssessmentsAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<StatutoryAssessmentDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanRecordAssessment(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<StatutoryAssessmentDto>(
                AppErrorCodes.Forbidden, "Not permitted to record statutory assessments.");
        }

        var pupil = await _pupils.GetByIdAsync(command.PupilId, cancellationToken);
        if (pupil is null)
        {
            return Result.Failure<StatutoryAssessmentDto>(AppErrorCodes.NotFound, "Pupil was not found.");
        }

        try
        {
            var existing = await _results.GetByKeyAsync(
                command.PupilId,
                command.AssessmentType,
                command.Subject,
                command.AcademicYear,
                cancellationToken);
            if (existing is null)
            {
                existing = StatutoryAssessmentResult.Record(
                    command.PupilId,
                    command.AssessmentType,
                    command.Subject,
                    command.AcademicYear,
                    command.Result,
                    command.ResultDate,
                    _currentUser.UserId.Value);
                await _results.AddAsync(existing, cancellationToken);
            }
            else
            {
                existing.UpdateResult(command.Result, command.ResultDate, _currentUser.UserId.Value);
                await _results.UpdateAsync(existing, cancellationToken);
            }

            await _audit.WriteAsync(
                AuditEvent.Create(
                    "assessment.recorded",
                    "StatutoryAssessmentResult",
                    $"Recorded {existing.AssessmentType} {existing.Subject} for {pupil.Name.FamilyName}.",
                    _currentUser.UserId,
                    _currentUser.Email,
                    existing.Id),
                cancellationToken);

            return Result.Success(ListStatutoryAssessmentsHandler.Map(
                existing,
                new Dictionary<Guid, Domain.People.Pupil> { [pupil.Id] = pupil }));
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<StatutoryAssessmentDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
    }
}

public sealed record ListAssessmentSubmissionsQuery;

public sealed class ListAssessmentSubmissionsHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IAssessmentSubmissionRepository _submissions;

    public ListAssessmentSubmissionsHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IAssessmentSubmissionRepository submissions)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _submissions = submissions;
    }

    public async Task<Result<IReadOnlyList<AssessmentSubmissionSummaryDto>>> HandleAsync(
        ListAssessmentSubmissionsQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.AssessmentsAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<IReadOnlyList<AssessmentSubmissionSummaryDto>>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        var items = await _submissions.ListAsync(cancellationToken);
        return Result.Success<IReadOnlyList<AssessmentSubmissionSummaryDto>>(
            items.Select(s => new AssessmentSubmissionSummaryDto(
                s.Id, s.AssessmentType, s.AcademicYear, s.Status, s.Items.Count)).ToList());
    }
}

public sealed record CreateAssessmentSubmissionCommand(
    string AssessmentType,
    string AcademicYear,
    IReadOnlyList<Guid> ResultIds);

public sealed class CreateAssessmentSubmissionHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IAssessmentSubmissionRepository _submissions;
    private readonly IStatutoryAssessmentRepository _results;
    private readonly IAuditWriter _audit;

    public CreateAssessmentSubmissionHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IAssessmentSubmissionRepository submissions,
        IStatutoryAssessmentRepository results,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _submissions = submissions;
        _results = results;
        _audit = audit;
    }

    public async Task<Result<AssessmentSubmissionDto>> HandleAsync(
        CreateAssessmentSubmissionCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.AssessmentsAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<AssessmentSubmissionDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanSubmitStatutory(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<AssessmentSubmissionDto>(
                AppErrorCodes.Forbidden, "Not permitted to submit statutory assessments.");
        }

        try
        {
            var stored = await _results.ListByIdsAsync(command.ResultIds, cancellationToken);
            if (stored.Count != command.ResultIds.Distinct().Count())
            {
                return Result.Failure<AssessmentSubmissionDto>(
                    AppErrorCodes.NotFound, "One or more assessment results were not found.");
            }

            var submission = AssessmentSubmission.Create(
                command.AssessmentType,
                command.AcademicYear,
                command.ResultIds,
                _currentUser.UserId.Value);
            submission.ApplyValidation(AssessmentValidator.Validate(submission, stored));
            await _submissions.AddAsync(submission, cancellationToken);
            await _audit.WriteAsync(
                AuditEvent.Create(
                    "assessment.submission_created",
                    "AssessmentSubmission",
                    $"Opened {submission.AssessmentType} submission for {submission.AcademicYear}.",
                    _currentUser.UserId,
                    _currentUser.Email,
                    submission.Id),
                cancellationToken);
            return Result.Success(AssessmentMapper.ToDto(submission));
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<AssessmentSubmissionDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
    }
}

public sealed record GetAssessmentSubmissionQuery(Guid Id);

public sealed class GetAssessmentSubmissionHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IAssessmentSubmissionRepository _submissions;

    public GetAssessmentSubmissionHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IAssessmentSubmissionRepository submissions)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _submissions = submissions;
    }

    public async Task<Result<AssessmentSubmissionDto>> HandleAsync(
        GetAssessmentSubmissionQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.AssessmentsAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<AssessmentSubmissionDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        var submission = await _submissions.GetByIdAsync(query.Id, cancellationToken);
        return submission is null
            ? Result.Failure<AssessmentSubmissionDto>(AppErrorCodes.NotFound, "Assessment submission was not found.")
            : Result.Success(AssessmentMapper.ToDto(submission));
    }
}

public sealed record SubmitAssessmentCommand(Guid Id);

public sealed class SubmitAssessmentHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IAssessmentSubmissionRepository _submissions;
    private readonly IStatutoryAssessmentRepository _results;
    private readonly IPupilRepository _pupils;
    private readonly ITenantRepository _tenants;
    private readonly IAuditWriter _audit;

    public SubmitAssessmentHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IAssessmentSubmissionRepository submissions,
        IStatutoryAssessmentRepository results,
        IPupilRepository pupils,
        ITenantRepository tenants,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _submissions = submissions;
        _results = results;
        _pupils = pupils;
        _tenants = tenants;
        _audit = audit;
    }

    public async Task<Result<AssessmentSubmissionDto>> HandleAsync(
        SubmitAssessmentCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.AssessmentsAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<AssessmentSubmissionDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanSubmitStatutory(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<AssessmentSubmissionDto>(
                AppErrorCodes.Forbidden, "Not permitted to submit statutory assessments.");
        }

        var submission = await _submissions.GetByIdAsync(command.Id, cancellationToken);
        if (submission is null)
        {
            return Result.Failure<AssessmentSubmissionDto>(AppErrorCodes.NotFound, "Assessment submission was not found.");
        }

        var stored = await _results.ListByIdsAsync(submission.Items.Select(i => i.ResultId), cancellationToken);
        var pupils = (await _pupils.ListByIdsAsync(stored.Select(r => r.PupilId).Distinct(), cancellationToken))
            .ToDictionary(p => p.Id);
        var tenant = _currentTenant.TenantId is Guid tenantId
            ? await _tenants.GetByIdAsync(tenantId, cancellationToken)
            : null;

        try
        {
            if (submission.Status != AssessmentSubmissionStatuses.Validated)
            {
                submission.ApplyValidation(AssessmentValidator.Validate(submission, stored));
            }

            var xml = AssessmentArtefactBuilder.Build(
                submission,
                stored,
                pupils,
                tenant?.Name ?? _currentTenant.Slug ?? "school");
            submission.Submit(xml, _currentUser.UserId.Value);
            await _submissions.UpdateAsync(submission, cancellationToken);
            await _audit.WriteAsync(
                AuditEvent.Create(
                    "assessment.submitted",
                    "AssessmentSubmission",
                    $"Submitted {submission.AssessmentType} results for {submission.AcademicYear}.",
                    _currentUser.UserId,
                    _currentUser.Email,
                    submission.Id),
                cancellationToken);
            return Result.Success(AssessmentMapper.ToDto(submission));
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            var code = ex is InvalidOperationException ? AppErrorCodes.Conflict : AppErrorCodes.ValidationFailed;
            return Result.Failure<AssessmentSubmissionDto>(code, ex.Message);
        }
    }
}

internal static class AssessmentMapper
{
    public static AssessmentSubmissionDto ToDto(AssessmentSubmission submission) =>
        new(
            submission.Id,
            submission.AssessmentType,
            submission.AcademicYear,
            submission.Status,
            submission.Items.Select(i => i.ResultId).ToList(),
            submission.Issues.Select(i => new AssessmentIssueDto(i.Id, i.ResultId, i.Code, i.Severity, i.Message)).ToList(),
            submission.SubmissionArtefact);
}
