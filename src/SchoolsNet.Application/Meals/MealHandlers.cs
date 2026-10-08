using System.Text.Json;
using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Records;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Meals;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Application.Meals;

public sealed record ListMealChoicesQuery;

public sealed class ListMealChoicesHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;

    public ListMealChoicesHandler(ICurrentTenant currentTenant, ICurrentUser currentUser, IModuleRepository modules)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
    }

    public async Task<Result<IReadOnlyList<MealChoiceOptionDto>>> HandleAsync(
        ListMealChoicesQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.MealsAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<IReadOnlyList<MealChoiceOptionDto>>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        IReadOnlyList<MealChoiceOptionDto> options =
        [
            new(MealChoices.Hot, "Hot meal"),
            new(MealChoices.Packed, "Packed lunch"),
            new(MealChoices.None, "No meal"),
            new(MealChoices.Special, "Special diet")
        ];
        return Result.Success(options);
    }
}

public sealed record ListMealEligibilityQuery;

public sealed class ListMealEligibilityHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IPupilMealEligibilityRepository _eligibility;
    private readonly IPupilRepository _pupils;

    public ListMealEligibilityHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IPupilMealEligibilityRepository eligibility,
        IPupilRepository pupils)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _eligibility = eligibility;
        _pupils = pupils;
    }

    public async Task<Result<IReadOnlyList<MealEligibilityDto>>> HandleAsync(
        ListMealEligibilityQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.MealsAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<IReadOnlyList<MealEligibilityDto>>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        var records = await _eligibility.ListAsync(cancellationToken);
        var pupils = (await _pupils.ListAsync(cancellationToken)).ToDictionary(p => p.Id);
        var dtos = records.Select(r => MapEligibility(r, pupils)).ToList();
        return Result.Success<IReadOnlyList<MealEligibilityDto>>(dtos);
    }

    internal static MealEligibilityDto MapEligibility(
        PupilMealEligibility record,
        IReadOnlyDictionary<Guid, Domain.People.Pupil> pupils)
    {
        pupils.TryGetValue(record.PupilId, out var pupil);
        return new MealEligibilityDto(
            record.Id,
            record.PupilId,
            pupil?.Name.GivenName ?? string.Empty,
            pupil?.Name.FamilyName ?? string.Empty,
            record.Status,
            record.DefaultChoice,
            record.EvidenceNotes,
            record.EffectiveFrom,
            record.EffectiveTo);
    }
}

public sealed record UpsertMealEligibilityCommand(
    Guid PupilId,
    string Status,
    string DefaultChoice,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    string? EvidenceNotes);

public sealed class UpsertMealEligibilityHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IPupilMealEligibilityRepository _eligibility;
    private readonly IPupilRepository _pupils;
    private readonly IAuditWriter _audit;

    public UpsertMealEligibilityHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IPupilMealEligibilityRepository eligibility,
        IPupilRepository pupils,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _eligibility = eligibility;
        _pupils = pupils;
        _audit = audit;
    }

    public async Task<Result<MealEligibilityDto>> HandleAsync(
        UpsertMealEligibilityCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.MealsAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<MealEligibilityDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanManageMealEligibility(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<MealEligibilityDto>(AppErrorCodes.Forbidden, "Not permitted to manage meal eligibility.");
        }

        var pupil = await _pupils.GetByIdAsync(command.PupilId, cancellationToken);
        if (pupil is null)
        {
            return Result.Failure<MealEligibilityDto>(AppErrorCodes.NotFound, "Pupil was not found.");
        }

        try
        {
            var existing = await _eligibility.GetByPupilIdAsync(command.PupilId, cancellationToken);
            if (existing is null)
            {
                existing = PupilMealEligibility.Record(
                    command.PupilId,
                    command.Status,
                    command.DefaultChoice,
                    _currentUser.UserId.Value,
                    command.EffectiveFrom,
                    command.EffectiveTo,
                    command.EvidenceNotes);
                await _eligibility.AddAsync(existing, cancellationToken);
            }
            else
            {
                existing.Update(
                    command.Status,
                    command.DefaultChoice,
                    _currentUser.UserId.Value,
                    command.EffectiveFrom,
                    command.EffectiveTo,
                    command.EvidenceNotes);
                await _eligibility.UpdateAsync(existing, cancellationToken);
            }

            await _audit.WriteAsync(
                AuditEvent.Create(
                    "meals.eligibility_updated",
                    "PupilMealEligibility",
                    $"Meal eligibility set to {existing.Status} for pupil {pupil.Name.FamilyName}.",
                    _currentUser.UserId,
                    _currentUser.Email,
                    existing.Id,
                    JsonSerializer.Serialize(new { existing.PupilId, existing.Status, existing.DefaultChoice })),
                cancellationToken);

            return Result.Success(ListMealEligibilityHandler.MapEligibility(
                existing,
                new Dictionary<Guid, Domain.People.Pupil> { [pupil.Id] = pupil }));
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<MealEligibilityDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
    }
}

public sealed record ListMealRegistersQuery(DateOnly? From, DateOnly? To);

public sealed class ListMealRegistersHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IMealRegisterRepository _registers;

    public ListMealRegistersHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IMealRegisterRepository registers)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _registers = registers;
    }

    public async Task<Result<IReadOnlyList<MealRegisterSummaryDto>>> HandleAsync(
        ListMealRegistersQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.MealsAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<IReadOnlyList<MealRegisterSummaryDto>>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        var registers = await _registers.ListAsync(query.From, query.To, cancellationToken);
        var dtos = registers
            .Select(r => new MealRegisterSummaryDto(r.Id, r.ServiceDate, r.Status, r.Choices.Count))
            .ToList();
        return Result.Success<IReadOnlyList<MealRegisterSummaryDto>>(dtos);
    }
}

public sealed record OpenMealRegisterCommand(DateOnly ServiceDate);

public sealed class OpenMealRegisterHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IMealRegisterRepository _registers;
    private readonly IPupilMealEligibilityRepository _eligibility;
    private readonly IPupilRepository _pupils;
    private readonly IAuditWriter _audit;

    public OpenMealRegisterHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IMealRegisterRepository registers,
        IPupilMealEligibilityRepository eligibility,
        IPupilRepository pupils,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _registers = registers;
        _eligibility = eligibility;
        _pupils = pupils;
        _audit = audit;
    }

    public async Task<Result<MealRegisterDto>> HandleAsync(
        OpenMealRegisterCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.MealsAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<MealRegisterDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanTakeMealRegister(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<MealRegisterDto>(AppErrorCodes.Forbidden, "Not permitted to take meal registers.");
        }

        var existing = await _registers.GetByDateAsync(command.ServiceDate, cancellationToken);
        if (existing is not null)
        {
            return Result.Success(await MealRegisterMapper.MapAsync(existing, _pupils, _eligibility, cancellationToken));
        }

        var register = MealRegister.Open(command.ServiceDate, _currentUser.UserId.Value);
        var pupils = await _pupils.ListAsync(cancellationToken);
        var eligibility = (await _eligibility.ListAsync(cancellationToken)).ToDictionary(e => e.PupilId);
        var defaults = pupils.ToDictionary(
            p => p.Id,
            p => eligibility.TryGetValue(p.Id, out var record) && record.IsActiveOn(command.ServiceDate)
                ? record.DefaultChoice
                : MealChoices.Hot);
        var inputs = pupils
            .Select(p => new MealChoiceInput(p.Id, defaults[p.Id], null))
            .ToList();
        register.SaveChoices(inputs, defaults, _currentUser.UserId.Value);
        register.Reopen();
        await _registers.AddAsync(register, cancellationToken);
        await _audit.WriteAsync(
            AuditEvent.Create(
                "meals.register_opened",
                "MealRegister",
                $"Opened meal register for {command.ServiceDate:yyyy-MM-dd}.",
                _currentUser.UserId,
                _currentUser.Email,
                register.Id),
            cancellationToken);

        return Result.Success(await MealRegisterMapper.MapAsync(register, _pupils, _eligibility, cancellationToken));
    }
}

public sealed record GetMealRegisterQuery(Guid Id);

public sealed class GetMealRegisterHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IMealRegisterRepository _registers;
    private readonly IPupilMealEligibilityRepository _eligibility;
    private readonly IPupilRepository _pupils;

    public GetMealRegisterHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IMealRegisterRepository registers,
        IPupilMealEligibilityRepository eligibility,
        IPupilRepository pupils)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _registers = registers;
        _eligibility = eligibility;
        _pupils = pupils;
    }

    public async Task<Result<MealRegisterDto>> HandleAsync(
        GetMealRegisterQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.MealsAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<MealRegisterDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        var register = await _registers.GetByIdAsync(query.Id, cancellationToken);
        if (register is null)
        {
            return Result.Failure<MealRegisterDto>(AppErrorCodes.NotFound, "Meal register was not found.");
        }

        return Result.Success(await MealRegisterMapper.MapAsync(register, _pupils, _eligibility, cancellationToken));
    }
}

public sealed record SaveMealChoice(Guid PupilId, string Choice, string? Notes);

public sealed record SaveMealRegisterCommand(Guid Id, IReadOnlyList<SaveMealChoice> Choices);

public sealed class SaveMealRegisterHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IMealRegisterRepository _registers;
    private readonly IPupilMealEligibilityRepository _eligibility;
    private readonly IPupilRepository _pupils;
    private readonly IAuditWriter _audit;

    public SaveMealRegisterHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IMealRegisterRepository registers,
        IPupilMealEligibilityRepository eligibility,
        IPupilRepository pupils,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _registers = registers;
        _eligibility = eligibility;
        _pupils = pupils;
        _audit = audit;
    }

    public async Task<Result<MealRegisterDto>> HandleAsync(
        SaveMealRegisterCommand command,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.MealsAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<MealRegisterDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        if (!AccessPolicies.CanTakeMealRegister(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<MealRegisterDto>(AppErrorCodes.Forbidden, "Not permitted to take meal registers.");
        }

        var register = await _registers.GetByIdAsync(command.Id, cancellationToken);
        if (register is null)
        {
            return Result.Failure<MealRegisterDto>(AppErrorCodes.NotFound, "Meal register was not found.");
        }

        var eligibility = (await _eligibility.ListAsync(cancellationToken)).ToDictionary(e => e.PupilId);
        var defaults = eligibility.ToDictionary(
            kv => kv.Key,
            kv => kv.Value.IsActiveOn(register.ServiceDate) ? kv.Value.DefaultChoice : MealChoices.Hot);

        try
        {
            register.SaveChoices(
                command.Choices.Select(c => new MealChoiceInput(c.PupilId, c.Choice, c.Notes)),
                defaults,
                _currentUser.UserId.Value);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return Result.Failure<MealRegisterDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }

        await _registers.UpdateAsync(register, cancellationToken);
        await _audit.WriteAsync(
            AuditEvent.Create(
                "meals.register_taken",
                "MealRegister",
                $"Saved meal register for {register.ServiceDate:yyyy-MM-dd}.",
                _currentUser.UserId,
                _currentUser.Email,
                register.Id),
            cancellationToken);

        return Result.Success(await MealRegisterMapper.MapAsync(register, _pupils, _eligibility, cancellationToken));
    }
}

public sealed record GetMealReportQuery(DateOnly From, DateOnly To);

public sealed class GetMealReportHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly IMealRegisterRepository _registers;
    private readonly IPupilMealEligibilityRepository _eligibility;

    public GetMealReportHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        IMealRegisterRepository registers,
        IPupilMealEligibilityRepository eligibility)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _registers = registers;
        _eligibility = eligibility;
    }

    public async Task<Result<MealReportDto>> HandleAsync(
        GetMealReportQuery query,
        CancellationToken cancellationToken = default)
    {
        var gate = await RequestGuard.MealsAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return Result.Failure<MealReportDto>(gate.ErrorCode!, gate.ErrorMessage!);
        }

        var registers = await _registers.ListAsync(query.From, query.To, cancellationToken);
        var eligibility = (await _eligibility.ListAsync(cancellationToken)).ToDictionary(e => e.PupilId);
        var summary = MealCountsCalculator.Summarise(registers, eligibility);
        return Result.Success(new MealReportDto(
            query.From,
            query.To,
            summary.Rows.Select(r => new MealCountRowDto(r.ServiceDate, r.Choice, r.Eligibility, r.Count)).ToList(),
            summary.ByChoice.Select(c => new MealChoiceTotalDto(c.Choice, c.Count)).ToList(),
            summary.ByEligibility.Select(e => new MealEligibilityTotalDto(e.Eligibility, e.Count)).ToList()));
    }
}

internal static class MealRegisterMapper
{
    public static async Task<MealRegisterDto> MapAsync(
        MealRegister register,
        IPupilRepository pupils,
        IPupilMealEligibilityRepository eligibility,
        CancellationToken cancellationToken)
    {
        var pupilMap = (await pupils.ListByIdsAsync(register.Choices.Select(c => c.PupilId), cancellationToken))
            .ToDictionary(p => p.Id);
        var eligibilityMap = (await eligibility.ListAsync(cancellationToken)).ToDictionary(e => e.PupilId);
        var choices = register.Choices
            .OrderBy(c => pupilMap.TryGetValue(c.PupilId, out var pupil) ? pupil.Name.FamilyName : string.Empty)
            .ThenBy(c => pupilMap.TryGetValue(c.PupilId, out var pupil) ? pupil.Name.GivenName : string.Empty)
            .Select(c =>
            {
                pupilMap.TryGetValue(c.PupilId, out var pupil);
                var status = eligibilityMap.TryGetValue(c.PupilId, out var record) && record.IsActiveOn(register.ServiceDate)
                    ? record.Status
                    : MealEligibilityStatuses.None;
                return new MealChoiceDto(
                    c.PupilId,
                    pupil?.Name.GivenName ?? string.Empty,
                    pupil?.Name.FamilyName ?? string.Empty,
                    c.Choice,
                    c.IsException,
                    c.Notes,
                    status);
            })
            .ToList();

        return new MealRegisterDto(
            register.Id,
            register.ServiceDate,
            register.Status,
            register.TakenByUserId,
            register.TakenAt,
            choices);
    }
}
