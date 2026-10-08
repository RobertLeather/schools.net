using System.Text;
using System.Text.Json;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Records;
using SchoolsNet.Domain.Attendance;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Reporting;

namespace SchoolsNet.Application.Reporting;

public sealed record ListReportsQuery;

public sealed class ListReportsHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;

    public ListReportsHandler(ICurrentTenant currentTenant, ICurrentUser currentUser, IModuleRepository modules)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
    }

    public async Task<Result<IReadOnlyList<ReportDefinitionDto>>> HandleAsync(
        ListReportsQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.ReportingAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<IReadOnlyList<ReportDefinitionDto>>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        var dtos = ReportCatalog.ForRoles(_currentUser.Roles)
            .Select(ReportMapper.ToDto)
            .ToList();
        return Result.Success<IReadOnlyList<ReportDefinitionDto>>(dtos);
    }
}

public sealed record ListRecentReportRunsQuery(int Take = 20);

public sealed class ListRecentReportRunsHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IReportRunRepository _runs;

    public ListRecentReportRunsHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IReportRunRepository runs)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _runs = runs;
    }

    public async Task<Result<IReadOnlyList<ReportRunSummaryDto>>> HandleAsync(
        ListRecentReportRunsQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.ReportingAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<IReadOnlyList<ReportRunSummaryDto>>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        var take = query.Take is < 1 or > 100 ? 20 : query.Take;
        var runs = await _runs.ListRecentAsync(take, cancellationToken);
        var allowed = ReportCatalog.ForRoles(_currentUser.Roles).Select(r => r.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var dtos = runs
            .Where(r => allowed.Contains(r.ReportId))
            .Select(r => new ReportRunSummaryDto(
                r.Id,
                r.ReportId,
                r.Category,
                r.PeriodFrom,
                r.PeriodTo,
                r.Format,
                r.RowCount,
                r.IncludedSensitiveFields,
                r.RunAt))
            .ToList();
        return Result.Success<IReadOnlyList<ReportRunSummaryDto>>(dtos);
    }
}

public sealed record RunReportQuery(string ReportId, DateOnly From, DateOnly To);

public sealed class RunReportHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IAttendanceRegisterRepository _registers;
    private readonly IAttendanceCodeRepository _codes;
    private readonly ITeachingGroupRepository _groups;
    private readonly IPupilRepository _pupils;
    private readonly IBehaviourIncidentRepository _incidents;
    private readonly IMealRegisterRepository _meals;
    private readonly IPupilMealEligibilityRepository _eligibility;
    private readonly ICensusReturnRepository _census;
    private readonly IMatSchoolSnapshotReader _matSnapshots;
    private readonly IReportRunRepository _runs;
    private readonly IAuditWriter _audit;

    public RunReportHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IAttendanceRegisterRepository registers,
        IAttendanceCodeRepository codes,
        ITeachingGroupRepository groups,
        IPupilRepository pupils,
        IBehaviourIncidentRepository incidents,
        IMealRegisterRepository meals,
        IPupilMealEligibilityRepository eligibility,
        ICensusReturnRepository census,
        IMatSchoolSnapshotReader matSnapshots,
        IReportRunRepository runs,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _registers = registers;
        _codes = codes;
        _groups = groups;
        _pupils = pupils;
        _incidents = incidents;
        _meals = meals;
        _eligibility = eligibility;
        _census = census;
        _matSnapshots = matSnapshots;
        _runs = runs;
        _audit = audit;
    }

    public async Task<Result<ReportResultDto>> HandleAsync(
        RunReportQuery query,
        CancellationToken cancellationToken = default)
    {
        var built = await BuildAsync(query.ReportId, query.From, query.To, ReportExportFormats.Json, cancellationToken);
        if (!built.Succeeded)
        {
            return Result.Failure<ReportResultDto>(built.ErrorCode!, built.ErrorMessage!);
        }

        return Result.Success(ReportMapper.ToDto(built.Value!));
    }

    internal async Task<Result<ReportResult>> BuildAsync(
        string reportId,
        DateOnly from,
        DateOnly to,
        string format,
        CancellationToken cancellationToken)
    {
        var gate = await RequestGuard.ReportingAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<ReportResult>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        var definition = ReportCatalog.Get(reportId);
        if (definition is null)
        {
            return Result.Failure<ReportResult>(AppErrorCodes.NotFound, "Report was not found.");
        }

        if (!ReportAccess.CanRun(definition, _currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<ReportResult>(AppErrorCodes.Forbidden, "Not permitted to run this report.");
        }

        ReportPeriod period;
        try
        {
            period = ReportPeriod.Create(from, to);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<ReportResult>(AppErrorCodes.ValidationFailed, ex.Message);
        }

        var includeSensitive = ReportAccess.CanIncludeSensitiveFields(
            definition,
            RoleFieldFilter.CanSeeProtectedFields(_currentUser.Roles));

        ReportResult result;
        try
        {
            result = definition.Id switch
            {
                ReportIds.Attendance => await BuildAttendanceAsync(period, cancellationToken),
                ReportIds.Behaviour => await BuildBehaviourAsync(period, includeSensitive, cancellationToken),
                ReportIds.Meals => await BuildMealsAsync(period, cancellationToken),
                ReportIds.CensusReadiness => await BuildCensusAsync(period, cancellationToken),
                ReportIds.SltSummary => await BuildSltAsync(period, includeSensitive, cancellationToken),
                ReportIds.MatSummary => await BuildMatAsync(period, cancellationToken),
                _ => throw new InvalidOperationException($"Unsupported report '{definition.Id}'.")
            };
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<ReportResult>(AppErrorCodes.ValidationFailed, ex.Message);
        }

        if (!includeSensitive)
        {
            result = result.WithoutSensitiveColumns();
        }

        var run = ReportRun.Record(
            result.ReportId,
            result.Category,
            result.From,
            result.To,
            format,
            result.RowCount,
            result.IncludedSensitiveFields,
            _currentUser.UserId.Value);
        await _runs.AddAsync(run, cancellationToken);
        await _audit.WriteAsync(
            AuditEvent.Create(
                "reports.run",
                "ReportRun",
                $"Ran {result.ReportId} ({format}) for {result.From:yyyy-MM-dd} to {result.To:yyyy-MM-dd}.",
                _currentUser.UserId,
                _currentUser.Email,
                run.Id,
                JsonSerializer.Serialize(new
                {
                    result.ReportId,
                    format,
                    databaseName = _currentTenant.DatabaseName,
                    result.IncludedSensitiveFields
                })),
            cancellationToken);

        return Result.Success(result);
    }

    private async Task<ReportResult> BuildAttendanceAsync(ReportPeriod period, CancellationToken cancellationToken)
    {
        var registers = await _registers.ListAsync(period.From, period.To, null, cancellationToken);
        var codes = (await _codes.ListAsync(cancellationToken)).ToDictionary(c => c.Code, StringComparer.Ordinal);
        var pupils = await _pupils.ListAsync(cancellationToken);
        var groups = await _groups.ListAsync(cancellationToken);
        return AttendanceReportBuilder.Build(period, registers, codes, pupils, groups);
    }

    private async Task<ReportResult> BuildBehaviourAsync(
        ReportPeriod period,
        bool includeSensitive,
        CancellationToken cancellationToken)
    {
        var incidents = await _incidents.ListAsync(period.From, period.To, null, null, null, cancellationToken);
        var pupils = await _pupils.ListAsync(cancellationToken);
        return BehaviourReportBuilder.Build(period, incidents, pupils, includeSensitive);
    }

    private async Task<ReportResult> BuildMealsAsync(ReportPeriod period, CancellationToken cancellationToken)
    {
        var registers = await _meals.ListAsync(period.From, period.To, cancellationToken);
        var eligibility = (await _eligibility.ListAsync(cancellationToken)).ToDictionary(e => e.PupilId);
        return MealReportBuilder.Build(period, registers, eligibility);
    }

    private async Task<ReportResult> BuildCensusAsync(ReportPeriod period, CancellationToken cancellationToken)
    {
        var returns = await _census.ListAsync(null, cancellationToken);
        var inRange = returns
            .Where(r => r.CensusDate >= period.From && r.CensusDate <= period.To)
            .ToList();
        return CensusReadinessReportBuilder.Build(period, inRange);
    }

    private async Task<ReportResult> BuildSltAsync(
        ReportPeriod period,
        bool includeSensitive,
        CancellationToken cancellationToken)
    {
        var (earlier, recent) = period.SplitHalves();
        var registers = await _registers.ListAsync(period.From, period.To, null, cancellationToken);
        var earlierRegisters = await _registers.ListAsync(earlier.From, earlier.To, null, cancellationToken);
        var recentRegisters = await _registers.ListAsync(recent.From, recent.To, null, cancellationToken);
        var codes = (await _codes.ListAsync(cancellationToken)).ToDictionary(c => c.Code, StringComparer.Ordinal);
        var pupils = await _pupils.ListAsync(cancellationToken);
        var groups = await _groups.ListAsync(cancellationToken);
        var incidents = await _incidents.ListAsync(period.From, period.To, null, null, null, cancellationToken);
        var eligibility = (await _eligibility.ListAsync(cancellationToken)).ToDictionary(e => e.PupilId);
        var census = await _census.ListAsync(null, cancellationToken);
        return SltSummaryReportBuilder.Build(
            period,
            registers,
            earlierRegisters,
            recentRegisters,
            codes,
            pupils,
            groups,
            incidents,
            eligibility,
            census,
            includeSensitive);
    }

    private async Task<ReportResult> BuildMatAsync(ReportPeriod period, CancellationToken cancellationToken)
    {
        if (_currentTenant.MatId is null)
        {
            throw new ArgumentException("This school is not linked to a MAT.");
        }

        var snapshots = await _matSnapshots.ReadAsync(_currentTenant.MatId.Value, period.From, period.To, cancellationToken);
        return MatSummaryReportBuilder.Build(period, snapshots);
    }
}

public sealed record ExportReportQuery(string ReportId, DateOnly From, DateOnly To, string Format);

public sealed class ExportReportHandler
{
    private readonly RunReportHandler _runner;

    public ExportReportHandler(RunReportHandler runner) => _runner = runner;

    public async Task<Result<ReportFileDto>> HandleAsync(
        ExportReportQuery query,
        CancellationToken cancellationToken = default)
    {
        string format;
        try
        {
            format = ReportExportFormats.Normalise(query.Format);
            if (format == ReportExportFormats.Json || !ReportExportFormats.IsValid(format))
            {
                return Result.Failure<ReportFileDto>(
                    AppErrorCodes.ValidationFailed,
                    "Export format must be csv or pdf.");
            }
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<ReportFileDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }

        var built = await _runner.BuildAsync(query.ReportId, query.From, query.To, format, cancellationToken);
        if (!built.Succeeded)
        {
            return Result.Failure<ReportFileDto>(built.ErrorCode!, built.ErrorMessage!);
        }

        var result = built.Value!;
        var stamp = $"{result.From:yyyyMMdd}-{result.To:yyyyMMdd}";
        var fileName = $"{result.ReportId}-{stamp}.{ReportExportFormats.FileExtension(format)}";
        byte[] content = format == ReportExportFormats.Csv
            ? Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(ReportCsvExporter.Export(result))).ToArray()
            : ReportPdfExporter.Export(result);

        return Result.Success(new ReportFileDto(fileName, ReportExportFormats.ContentType(format), content));
    }
}

internal static class ReportMapper
{
    public static ReportDefinitionDto ToDto(ReportDefinition definition) =>
        new(
            definition.Id,
            definition.Title,
            definition.Category,
            definition.IsMatAggregate,
            definition.MayIncludeSensitiveFields);

    public static ReportResultDto ToDto(ReportResult result) =>
        new(
            result.ReportId,
            result.Title,
            result.Category,
            result.From,
            result.To,
            result.IncludedSensitiveFields,
            result.Tables.Select(t => new ReportTableDto(
                t.Title,
                t.Columns.Select(c => new ReportColumnDto(c.Key, c.Header, c.Sensitive)).ToList(),
                t.Rows,
                t.Summary)).ToList());
}
