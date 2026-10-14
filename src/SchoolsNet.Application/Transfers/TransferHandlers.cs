using System.Globalization;
using System.Text.Json;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Records;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.People;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Progress;
using SchoolsNet.Domain.Tenancy;
using SchoolsNet.Domain.Transfers;
using SchoolsNet.Domain.Tracker;

namespace SchoolsNet.Application.Transfers;

public sealed record ExportCtfCommand(IReadOnlyList<Guid> PupilIds, string AcademicYear);

public sealed class ExportCtfHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly ICtfExportRepository _exports;
    private readonly IPupilRepository _pupils;
    private readonly IPupilMealEligibilityRepository _eligibility;
    private readonly ISendPlanRepository _sendPlans;
    private readonly ITenantRepository _tenants;
    private readonly IAuditWriter _audit;

    public ExportCtfHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        ICtfExportRepository exports,
        IPupilRepository pupils,
        IPupilMealEligibilityRepository eligibility,
        ISendPlanRepository sendPlans,
        ITenantRepository tenants,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _exports = exports;
        _pupils = pupils;
        _eligibility = eligibility;
        _sendPlans = sendPlans;
        _tenants = tenants;
        _audit = audit;
    }

    public async Task<Result<CtfExportDto>> HandleAsync(
        ExportCtfCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.TransfersAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<CtfExportDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanTransferPupils(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<CtfExportDto>(AppErrorCodes.Forbidden, "Not permitted to export CTF.");
        }

        var pupils = await _pupils.ListByIdsAsync(command.PupilIds, cancellationToken);
        if (pupils.Count == 0)
        {
            return Result.Failure<CtfExportDto>(AppErrorCodes.ValidationFailed, "Select at least one pupil.");
        }

        var eligibility = (await _eligibility.ListAsync(cancellationToken)).ToDictionary(e => e.PupilId);
        var plans = (await _sendPlans.ListAsync(cancellationToken))
            .GroupBy(p => p.PupilId)
            .ToDictionary(g => g.Key, g => g.First().PlanType);
        var tenant = _currentTenant.TenantId is Guid tenantId
            ? await _tenants.GetByIdAsync(tenantId, cancellationToken)
            : null;
        var year = string.IsNullOrWhiteSpace(command.AcademicYear)
            ? $"{DateTime.UtcNow.Year}/{DateTime.UtcNow.Year + 1}"
            : command.AcademicYear.Trim();
        var records = pupils
            .Select(p => CtfDocument.FromPupil(
                p,
                eligibility.TryGetValue(p.Id, out var meal) ? meal.Status : null,
                plans.GetValueOrDefault(p.Id) ?? p.SendFlags))
            .ToList();
        var xml = CtfDocument.Generate(
            new CtfSchoolHeader(
                tenant?.Name ?? _currentTenant.Slug ?? "school",
                tenant?.Urn,
                tenant?.LaEstab,
                year),
            records);

        try
        {
            var export = CtfExport.Create(pupils.Select(p => p.Id).ToList(), xml, _currentUser.UserId.Value);
            await _exports.AddAsync(export, cancellationToken);
            await _audit.WriteAsync(
                AuditEvent.Create(
                    "transfers.ctf_exported",
                    "CtfExport",
                    $"Generated CTF for {export.PupilCount} pupil(s).",
                    _currentUser.UserId,
                    _currentUser.Email,
                    export.Id),
                cancellationToken);
            return Result.Success(new CtfExportDto(export.Id, export.FileName, export.Xml, export.PupilCount, export.GeneratedAt));
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<CtfExportDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
    }
}

public sealed record ListCtfExportsQuery;

public sealed class ListCtfExportsHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly ICtfExportRepository _exports;

    public ListCtfExportsHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        ICtfExportRepository exports)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _exports = exports;
    }

    public async Task<Result<IReadOnlyList<CtfExportSummaryDto>>> HandleAsync(
        ListCtfExportsQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.TransfersAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<IReadOnlyList<CtfExportSummaryDto>>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanTransferPupils(_currentUser.Roles))
        {
            return Result.Failure<IReadOnlyList<CtfExportSummaryDto>>(
                AppErrorCodes.Forbidden, "Not permitted to view CTF exports.");
        }

        var items = await _exports.ListAsync(cancellationToken);
        return Result.Success<IReadOnlyList<CtfExportSummaryDto>>(
            items.Select(e => new CtfExportSummaryDto(e.Id, e.FileName, e.PupilCount, e.GeneratedAt)).ToList());
    }
}

public sealed record GetCtfExportQuery(Guid Id);

public sealed class GetCtfExportHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly ICtfExportRepository _exports;

    public GetCtfExportHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        ICtfExportRepository exports)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _exports = exports;
    }

    public async Task<Result<CtfExportDto>> HandleAsync(
        GetCtfExportQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.TransfersAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<CtfExportDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanTransferPupils(_currentUser.Roles))
        {
            return Result.Failure<CtfExportDto>(AppErrorCodes.Forbidden, "Not permitted to view CTF exports.");
        }

        var export = await _exports.GetByIdAsync(query.Id, cancellationToken);
        return export is null
            ? Result.Failure<CtfExportDto>(AppErrorCodes.NotFound, "CTF export was not found.")
            : Result.Success(new CtfExportDto(export.Id, export.FileName, export.Xml, export.PupilCount, export.GeneratedAt));
    }
}

public sealed record ImportCtfCommand(string FileName, string Xml);

public sealed class ImportCtfHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly ICtfImportRepository _imports;
    private readonly IPupilRepository _pupils;
    private readonly ISchoolYearRepository _years;
    private readonly IAuditWriter _audit;

    public ImportCtfHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        ICtfImportRepository imports,
        IPupilRepository pupils,
        ISchoolYearRepository years,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _imports = imports;
        _pupils = pupils;
        _years = years;
        _audit = audit;
    }

    public async Task<Result<CtfImportDto>> HandleAsync(
        ImportCtfCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.TransfersAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<CtfImportDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanTransferPupils(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<CtfImportDto>(AppErrorCodes.Forbidden, "Not permitted to import CTF.");
        }

        try
        {
            var import = CtfImport.Start(command.FileName, command.Xml, _currentUser.UserId.Value);
            var incoming = CtfDocument.Parse(command.Xml);
            var existingPupils = await _pupils.ListAsync(cancellationToken);
            var countryYears = _currentTenant.CountryId is Guid countryId
                ? await _years.ListByCountryIdAsync(countryId, cancellationToken)
                : [];
            var created = 0;
            var updated = 0;
            var skipped = 0;

            foreach (var record in incoming)
            {
                var match = CtfMatcher.FindExisting(record, existingPupils);
                if (match is null)
                {
                    var year = MatchCtfYear(countryYears, record.YearGroup);
                    var pupil = Pupil.Create(
                        PersonName.Create(record.GivenName, record.FamilyName),
                        record.DateOfBirth,
                        record.Upn,
                        year?.Id,
                        record.RegistrationGroup,
                        string.IsNullOrWhiteSpace(record.Status) ? PupilStatuses.Active : record.Status,
                        year?.Name ?? record.YearGroup);
                    await _pupils.AddAsync(pupil, cancellationToken);
                    created++;
                    continue;
                }

                if (CtfMatcher.HasIdentityConflict(match, record))
                {
                    import.AddConflict(CtfConflict.Create(
                        import.Id,
                        match.Id,
                        record,
                        "Incoming identity differs from the existing pupil with this UPN or name."));
                    skipped++;
                    continue;
                }

                skipped++;
            }

            import.RecordCounts(created, updated, skipped);
            await _imports.AddAsync(import, cancellationToken);
            await _audit.WriteAsync(
                AuditEvent.Create(
                    "transfers.ctf_imported",
                    "CtfImport",
                    $"Imported CTF {import.FileName}: created {created}, skipped {skipped}, conflicts {import.Conflicts.Count}.",
                    _currentUser.UserId,
                    _currentUser.Email,
                    import.Id,
                    JsonSerializer.Serialize(new { created, skipped, conflicts = import.Conflicts.Count })),
                cancellationToken);
            return Result.Success(TransferMapper.ToImport(import));
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<CtfImportDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
    }

    private static SchoolYear? MatchCtfYear(IReadOnlyList<SchoolYear> years, string? yearGroup)
    {
        if (string.IsNullOrWhiteSpace(yearGroup) || years.Count == 0)
        {
            return null;
        }

        var exact = years.FirstOrDefault(year =>
            !year.IsDeleted && string.Equals(year.Name, yearGroup, StringComparison.OrdinalIgnoreCase));
        if (exact is not null)
        {
            return exact;
        }

        var token = yearGroup.Trim();
        return years.FirstOrDefault(year =>
            !year.IsDeleted
            && (string.Equals(
                    TrackerFramework.DisplayYearGroup(year.Name),
                    TrackerFramework.DisplayYearGroup(token),
                    StringComparison.OrdinalIgnoreCase)
                || string.Equals(
                    SecondaryFramework.DisplayYearGroup(year.Name),
                    SecondaryFramework.DisplayYearGroup(token),
                    StringComparison.OrdinalIgnoreCase)));
    }
}

public sealed record ListCtfImportsQuery;

public sealed class ListCtfImportsHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly ICtfImportRepository _imports;

    public ListCtfImportsHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        ICtfImportRepository imports)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _imports = imports;
    }

    public async Task<Result<IReadOnlyList<CtfImportDto>>> HandleAsync(
        ListCtfImportsQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.TransfersAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<IReadOnlyList<CtfImportDto>>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanTransferPupils(_currentUser.Roles))
        {
            return Result.Failure<IReadOnlyList<CtfImportDto>>(AppErrorCodes.Forbidden, "Not permitted to view CTF imports.");
        }

        var items = await _imports.ListAsync(cancellationToken);
        return Result.Success<IReadOnlyList<CtfImportDto>>(items.Select(TransferMapper.ToImport).ToList());
    }
}

public sealed record GetCtfImportQuery(Guid Id);

public sealed class GetCtfImportHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly ICtfImportRepository _imports;

    public GetCtfImportHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        ICtfImportRepository imports)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _imports = imports;
    }

    public async Task<Result<CtfImportDto>> HandleAsync(
        GetCtfImportQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.TransfersAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<CtfImportDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanTransferPupils(_currentUser.Roles))
        {
            return Result.Failure<CtfImportDto>(AppErrorCodes.Forbidden, "Not permitted to view CTF imports.");
        }

        var import = await _imports.GetByIdAsync(query.Id, cancellationToken);
        return import is null
            ? Result.Failure<CtfImportDto>(AppErrorCodes.NotFound, "CTF import was not found.")
            : Result.Success(TransferMapper.ToImport(import));
    }
}

public sealed record ResolveCtfConflictCommand(Guid ImportId, Guid ConflictId, string Resolution);

public sealed class ResolveCtfConflictHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly ICtfImportRepository _imports;
    private readonly IPupilRepository _pupils;
    private readonly IAuditWriter _audit;

    public ResolveCtfConflictHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        ICtfImportRepository imports,
        IPupilRepository pupils,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _imports = imports;
        _pupils = pupils;
        _audit = audit;
    }

    public async Task<Result<CtfImportDto>> HandleAsync(
        ResolveCtfConflictCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.TransfersAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<CtfImportDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanTransferPupils(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<CtfImportDto>(AppErrorCodes.Forbidden, "Not permitted to resolve CTF conflicts.");
        }

        var import = await _imports.GetByIdAsync(command.ImportId, cancellationToken);
        if (import is null)
        {
            return Result.Failure<CtfImportDto>(AppErrorCodes.NotFound, "CTF import was not found.");
        }

        try
        {
            var conflict = import.ResolveConflict(command.ConflictId, command.Resolution, _currentUser.UserId.Value);
            if (conflict.Resolution == CtfConflictResolutions.Overwrite && conflict.ExistingPupilId is Guid pupilId)
            {
                var pupil = await _pupils.GetByIdAsync(pupilId, cancellationToken);
                if (pupil is not null)
                {
                    DateOnly? dob = null;
                    if (!string.IsNullOrWhiteSpace(conflict.IncomingDateOfBirth)
                        && DateOnly.TryParse(
                            conflict.IncomingDateOfBirth,
                            CultureInfo.InvariantCulture,
                            DateTimeStyles.None,
                            out var parsed))
                    {
                        dob = parsed;
                    }

                    pupil.UpdateIdentity(
                        PersonName.Create(conflict.IncomingGivenName, conflict.IncomingFamilyName),
                        dob ?? pupil.DateOfBirth,
                        conflict.IncomingUpn ?? pupil.Upn);
                    await _pupils.UpdateAsync(pupil, cancellationToken);
                }
            }

            await _imports.UpdateAsync(import, cancellationToken);
            await _audit.WriteAsync(
                AuditEvent.Create(
                    "transfers.ctf_conflict_resolved",
                    "CtfImport",
                    $"Resolved CTF conflict {conflict.Id} as {conflict.Resolution}.",
                    _currentUser.UserId,
                    _currentUser.Email,
                    import.Id),
                cancellationToken);
            return Result.Success(TransferMapper.ToImport(import));
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            var code = ex is InvalidOperationException ? AppErrorCodes.NotFound : AppErrorCodes.ValidationFailed;
            return Result.Failure<CtfImportDto>(code, ex.Message);
        }
    }
}

public sealed record SendS2SCommand(Guid CtfExportId);

public sealed class SendS2SHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly ICtfExportRepository _exports;
    private readonly IS2STransferRepository _transfers;
    private readonly IS2SClient _client;
    private readonly IAuditWriter _audit;

    public SendS2SHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        ICtfExportRepository exports,
        IS2STransferRepository transfers,
        IS2SClient client,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _exports = exports;
        _transfers = transfers;
        _client = client;
        _audit = audit;
    }

    public async Task<Result<S2STransferDto>> HandleAsync(
        SendS2SCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.TransfersAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<S2STransferDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanTransferPupils(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<S2STransferDto>(AppErrorCodes.Forbidden, "Not permitted to send via S2S.");
        }

        var export = await _exports.GetByIdAsync(command.CtfExportId, cancellationToken);
        if (export is null)
        {
            return Result.Failure<S2STransferDto>(AppErrorCodes.NotFound, "CTF export was not found.");
        }

        if (!_client.IsConfigured)
        {
            return Result.Failure<S2STransferDto>(
                AppErrorCodes.ValidationFailed,
                "S2S is not configured. Set SchoolsNet__S2S__Endpoint and credentials from secrets.");
        }

        var send = await _client.SendAsync(export.Xml, export.FileName, cancellationToken);
        var transfer = S2STransfer.Record(
            export.Id,
            send.Endpoint,
            send.Succeeded,
            send.StatusCode,
            send.Summary,
            _currentUser.UserId.Value);
        await _transfers.AddAsync(transfer, cancellationToken);
        await _audit.WriteAsync(
            AuditEvent.Create(
                send.Succeeded ? "transfers.s2s_sent" : "transfers.s2s_failed",
                "S2STransfer",
                send.Summary,
                _currentUser.UserId,
                _currentUser.Email,
                transfer.Id),
            cancellationToken);

        return Result.Success(new S2STransferDto(
            transfer.Id,
            transfer.CtfExportId,
            transfer.Endpoint,
            transfer.Status,
            transfer.HttpStatusCode,
            transfer.Summary,
            transfer.SentAt));
    }
}

public sealed record ListS2STransfersQuery;

public sealed class ListS2STransfersHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IS2STransferRepository _transfers;

    public ListS2STransfersHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IS2STransferRepository transfers)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _transfers = transfers;
    }

    public async Task<Result<IReadOnlyList<S2STransferDto>>> HandleAsync(
        ListS2STransfersQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.TransfersAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<IReadOnlyList<S2STransferDto>>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanTransferPupils(_currentUser.Roles))
        {
            return Result.Failure<IReadOnlyList<S2STransferDto>>(AppErrorCodes.Forbidden, "Not permitted to view S2S transfers.");
        }

        var items = await _transfers.ListAsync(cancellationToken);
        return Result.Success<IReadOnlyList<S2STransferDto>>(
            items.Select(t => new S2STransferDto(
                t.Id, t.CtfExportId, t.Endpoint, t.Status, t.HttpStatusCode, t.Summary, t.SentAt)).ToList());
    }
}

internal static class TransferMapper
{
    public static CtfImportDto ToImport(CtfImport import) =>
        new(
            import.Id,
            import.FileName,
            import.Status,
            import.CreatedCount,
            import.UpdatedCount,
            import.SkippedCount,
            import.ImportedAt,
            import.Conflicts.Select(c => new CtfConflictDto(
                c.Id,
                c.ExistingPupilId,
                c.IncomingUpn,
                c.IncomingGivenName,
                c.IncomingFamilyName,
                c.IncomingDateOfBirth,
                c.Reason,
                c.Resolution)).ToList());
}
