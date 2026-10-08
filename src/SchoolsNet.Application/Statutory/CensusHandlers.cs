using System.Text.Json;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Records;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Safeguarding;
using SchoolsNet.Domain.Statutory;

namespace SchoolsNet.Application.Statutory;

public sealed record ListCensusReturnsQuery(string? ReturnType);

public sealed class ListCensusReturnsHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly ICensusReturnRepository _returns;

    public ListCensusReturnsHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        ICensusReturnRepository returns)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _returns = returns;
    }

    public async Task<Result<IReadOnlyList<CensusReturnSummaryDto>>> HandleAsync(
        ListCensusReturnsQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.CensusAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<IReadOnlyList<CensusReturnSummaryDto>>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanWorkCensus(_currentUser.Roles))
        {
            return Result.Failure<IReadOnlyList<CensusReturnSummaryDto>>(
                AppErrorCodes.Forbidden, "Not permitted to work census returns.");
        }

        var returns = await _returns.ListAsync(query.ReturnType, cancellationToken);
        var dtos = returns.Select(CensusMapper.ToSummary).ToList();
        return Result.Success<IReadOnlyList<CensusReturnSummaryDto>>(dtos);
    }
}

public sealed record CreateCensusReturnCommand(string ReturnType, string AcademicYear, DateOnly CensusDate);

public sealed class CreateCensusReturnHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly ICensusReturnRepository _returns;
    private readonly IAuditWriter _audit;

    public CreateCensusReturnHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        ICensusReturnRepository returns,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _returns = returns;
        _audit = audit;
    }

    public async Task<Result<CensusReturnDto>> HandleAsync(
        CreateCensusReturnCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.CensusAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<CensusReturnDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanWorkCensus(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<CensusReturnDto>(AppErrorCodes.Forbidden, "Not permitted to work census returns.");
        }

        try
        {
            var census = CensusReturn.Create(
                command.ReturnType,
                command.AcademicYear,
                command.CensusDate,
                _currentUser.UserId.Value);
            await _returns.AddAsync(census, cancellationToken);
            await _audit.WriteAsync(
                AuditEvent.Create(
                    "census.created",
                    "CensusReturn",
                    $"Opened {census.ReturnType} workspace for {census.AcademicYear}.",
                    _currentUser.UserId,
                    _currentUser.Email,
                    census.Id),
                cancellationToken);
            return Result.Success(CensusMapper.ToDto(census));
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<CensusReturnDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
    }
}

public sealed record GetCensusReturnQuery(Guid Id);

public sealed class GetCensusReturnHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly ICensusReturnRepository _returns;

    public GetCensusReturnHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        ICensusReturnRepository returns)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _returns = returns;
    }

    public async Task<Result<CensusReturnDto>> HandleAsync(
        GetCensusReturnQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.CensusAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<CensusReturnDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanWorkCensus(_currentUser.Roles))
        {
            return Result.Failure<CensusReturnDto>(AppErrorCodes.Forbidden, "Not permitted to work census returns.");
        }

        var census = await _returns.GetByIdAsync(query.Id, cancellationToken);
        return census is null
            ? Result.Failure<CensusReturnDto>(AppErrorCodes.NotFound, "Census return was not found.")
            : Result.Success(CensusMapper.ToDto(census));
    }
}

public sealed record CollectCensusCommand(Guid Id);

public sealed class CollectCensusHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly ICensusReturnRepository _returns;
    private readonly IPupilRepository _pupils;
    private readonly IStaffRepository _staff;
    private readonly IPupilMealEligibilityRepository _eligibility;
    private readonly IAttendanceRegisterRepository _attendance;
    private readonly IAttendanceCodeRepository _codes;
    private readonly ISendPlanRepository _sendPlans;
    private readonly IAuditWriter _audit;

    public CollectCensusHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        ICensusReturnRepository returns,
        IPupilRepository pupils,
        IStaffRepository staff,
        IPupilMealEligibilityRepository eligibility,
        IAttendanceRegisterRepository attendance,
        IAttendanceCodeRepository codes,
        ISendPlanRepository sendPlans,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _returns = returns;
        _pupils = pupils;
        _staff = staff;
        _eligibility = eligibility;
        _attendance = attendance;
        _codes = codes;
        _sendPlans = sendPlans;
        _audit = audit;
    }

    public async Task<Result<CensusReturnDto>> HandleAsync(
        CollectCensusCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.CensusAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<CensusReturnDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanWorkCensus(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<CensusReturnDto>(AppErrorCodes.Forbidden, "Not permitted to work census returns.");
        }

        var census = await _returns.GetByIdAsync(command.Id, cancellationToken);
        if (census is null)
        {
            return Result.Failure<CensusReturnDto>(AppErrorCodes.NotFound, "Census return was not found.");
        }

        try
        {
            if (census.ReturnType == CensusReturnTypes.SchoolWorkforce)
            {
                var staff = await _staff.ListAsync(cancellationToken);
                census.CollectFrom(CensusCollector.CollectStaff(staff));
            }
            else
            {
                var from = census.CensusDate.AddDays(-42);
                var pupils = await _pupils.ListAsync(cancellationToken);
                var eligibility = (await _eligibility.ListAsync(cancellationToken)).ToDictionary(e => e.PupilId);
                var registers = await _attendance.ListForPupilsAsync(
                    pupils.Select(p => p.Id).ToList(),
                    from,
                    census.CensusDate,
                    cancellationToken);
                var codes = (await _codes.ListAsync(cancellationToken))
                    .ToDictionary(c => c.Code, StringComparer.OrdinalIgnoreCase);
                var plans = (await _sendPlans.ListAsync(cancellationToken))
                    .GroupBy(p => p.PupilId)
                    .ToDictionary(g => g.Key, g => (IReadOnlyList<SendPlan>)g.ToList());
                census.CollectFrom(CensusCollector.CollectPupils(
                    pupils, eligibility, registers, codes, plans, from, census.CensusDate));
            }

            await _returns.UpdateAsync(census, cancellationToken);
            await _audit.WriteAsync(
                AuditEvent.Create(
                    "census.collected",
                    "CensusReturn",
                    $"Collected {census.Members.Count} live MIS records into {census.ReturnType}.",
                    _currentUser.UserId,
                    _currentUser.Email,
                    census.Id),
                cancellationToken);
            return Result.Success(CensusMapper.ToDto(census));
        }
        catch (InvalidOperationException ex)
        {
            return Result.Failure<CensusReturnDto>(AppErrorCodes.Conflict, ex.Message);
        }
    }
}

public sealed record ValidateCensusCommand(Guid Id);

public sealed class ValidateCensusHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly ICensusReturnRepository _returns;
    private readonly IAuditWriter _audit;

    public ValidateCensusHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        ICensusReturnRepository returns,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _returns = returns;
        _audit = audit;
    }

    public async Task<Result<CensusReturnDto>> HandleAsync(
        ValidateCensusCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.CensusAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<CensusReturnDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanWorkCensus(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<CensusReturnDto>(AppErrorCodes.Forbidden, "Not permitted to work census returns.");
        }

        var census = await _returns.GetByIdAsync(command.Id, cancellationToken);
        if (census is null)
        {
            return Result.Failure<CensusReturnDto>(AppErrorCodes.NotFound, "Census return was not found.");
        }

        try
        {
            census.ApplyValidation(CensusValidator.Validate(census));
            await _returns.UpdateAsync(census, cancellationToken);
            await _audit.WriteAsync(
                AuditEvent.Create(
                    "census.validated",
                    "CensusReturn",
                    $"Validated {census.ReturnType} with {census.Issues.Count} issues.",
                    _currentUser.UserId,
                    _currentUser.Email,
                    census.Id),
                cancellationToken);
            return Result.Success(CensusMapper.ToDto(census));
        }
        catch (InvalidOperationException ex)
        {
            return Result.Failure<CensusReturnDto>(AppErrorCodes.Conflict, ex.Message);
        }
    }
}

public sealed record OverrideCensusFieldCommand(
    Guid ReturnId,
    Guid MemberId,
    string FieldName,
    string? Value,
    string Reason);

public sealed class OverrideCensusFieldHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly ICensusReturnRepository _returns;
    private readonly IAuditWriter _audit;

    public OverrideCensusFieldHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        ICensusReturnRepository returns,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _returns = returns;
        _audit = audit;
    }

    public async Task<Result<CensusReturnDto>> HandleAsync(
        OverrideCensusFieldCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.CensusAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<CensusReturnDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanWorkCensus(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<CensusReturnDto>(AppErrorCodes.Forbidden, "Not permitted to work census returns.");
        }

        var census = await _returns.GetByIdAsync(command.ReturnId, cancellationToken);
        if (census is null)
        {
            return Result.Failure<CensusReturnDto>(AppErrorCodes.NotFound, "Census return was not found.");
        }

        try
        {
            census.OverrideField(
                command.MemberId,
                command.FieldName,
                command.Value,
                command.Reason,
                _currentUser.UserId.Value);
            await _returns.UpdateAsync(census, cancellationToken);
            await _audit.WriteAsync(
                AuditEvent.Create(
                    "census.field_overridden",
                    "CensusReturn",
                    $"Overrode {command.FieldName} on census member {command.MemberId}.",
                    _currentUser.UserId,
                    _currentUser.Email,
                    census.Id,
                    JsonSerializer.Serialize(new { command.MemberId, command.FieldName, command.Reason })),
                cancellationToken);
            return Result.Success(CensusMapper.ToDto(census));
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            var code = ex is InvalidOperationException ? AppErrorCodes.Conflict : AppErrorCodes.ValidationFailed;
            return Result.Failure<CensusReturnDto>(code, ex.Message);
        }
    }
}

public sealed record SubmitCensusCommand(Guid Id);

public sealed class SubmitCensusHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly ICensusReturnRepository _returns;
    private readonly ITenantRepository _tenants;
    private readonly IAuditWriter _audit;

    public SubmitCensusHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        ICensusReturnRepository returns,
        ITenantRepository tenants,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _returns = returns;
        _tenants = tenants;
        _audit = audit;
    }

    public async Task<Result<CensusReturnDto>> HandleAsync(
        SubmitCensusCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.CensusAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<CensusReturnDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanSubmitStatutory(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<CensusReturnDto>(AppErrorCodes.Forbidden, "Not permitted to submit census returns.");
        }

        var census = await _returns.GetByIdAsync(command.Id, cancellationToken);
        if (census is null)
        {
            return Result.Failure<CensusReturnDto>(AppErrorCodes.NotFound, "Census return was not found.");
        }

        var tenant = _currentTenant.TenantId is Guid tenantId
            ? await _tenants.GetByIdAsync(tenantId, cancellationToken)
            : null;

        try
        {
            var artefact = CensusArtefactBuilder.Build(
                census,
                tenant?.Name ?? _currentTenant.Slug ?? "school",
                tenant?.Urn,
                tenant?.LaEstab);
            census.Submit(artefact, _currentUser.UserId.Value);
            await _returns.UpdateAsync(census, cancellationToken);
            await _audit.WriteAsync(
                AuditEvent.Create(
                    "census.submitted",
                    "CensusReturn",
                    $"Submitted {census.ReturnType} artefact for {census.AcademicYear}.",
                    _currentUser.UserId,
                    _currentUser.Email,
                    census.Id),
                cancellationToken);
            return Result.Success(CensusMapper.ToDto(census));
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            var code = ex is InvalidOperationException ? AppErrorCodes.Conflict : AppErrorCodes.ValidationFailed;
            return Result.Failure<CensusReturnDto>(code, ex.Message);
        }
    }
}

internal static class CensusMapper
{
    public static CensusReturnSummaryDto ToSummary(CensusReturn census) =>
        new(
            census.Id,
            census.ReturnType,
            census.AcademicYear,
            census.CensusDate,
            census.Status,
            census.Members.Count,
            census.Issues.Count(i => i.Severity == CensusSeverities.Error),
            census.Issues.Count(i => i.Severity == CensusSeverities.Warning));

    public static CensusReturnDto ToDto(CensusReturn census) =>
        new(
            census.Id,
            census.ReturnType,
            census.AcademicYear,
            census.CensusDate,
            census.Status,
            census.Members.Select(m => ToMember(m, census.Overrides)).ToList(),
            census.Issues.Select(i => new CensusIssueDto(i.Id, i.MemberId, i.Code, i.Severity, i.Message, i.FieldName)).ToList(),
            census.Overrides.Select(o => new CensusOverrideDto(
                o.Id, o.MemberId, o.FieldName, o.PreviousValue, o.OverrideValue, o.Reason, o.RecordedAt)).ToList(),
            census.SubmissionArtefact);

    private static CensusMemberDto ToMember(CensusMember member, IReadOnlyList<CensusOverride> overrides)
    {
        var fields = member.SourceEntityType == CensusSourceEntityTypes.Staff
            ? CensusFieldNames.StaffFields
            : CensusFieldNames.PupilFields;
        var map = fields.ToDictionary(f => f, f => member.GetEffective(f, overrides));
        return new CensusMemberDto(
            member.Id,
            member.SourceEntityType,
            member.SourceEntityId,
            member.GivenName,
            member.FamilyName,
            map);
    }
}
