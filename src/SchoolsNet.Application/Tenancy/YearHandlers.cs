using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Application.Tenancy;

public sealed record YearDto(
    Guid YearId,
    Guid CountryId,
    string Name,
    int Sequence,
    DateTimeOffset CreatedAt,
    DateTimeOffset? DeletedAt);

public static class YearMapper
{
    public static YearDto ToDto(SchoolYear year) =>
        new(year.Id, year.CountryId, year.Name, year.Sequence, year.CreatedAt, year.DeletedAt);
}

public sealed record CreateYearCommand(Guid CountryId, string Name, int Sequence);

public sealed class CreateYearHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly ICountryRepository _countries;
    private readonly ISchoolYearRepository _years;
    private readonly IAuditWriter _audit;

    public CreateYearHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        ICountryRepository countries,
        ISchoolYearRepository years,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _countries = countries;
        _years = years;
        _audit = audit;
    }

    public async Task<Result<YearDto>> HandleAsync(
        CreateYearCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_currentTenant.IsResolved)
        {
            return Result.Failure<YearDto>(AppErrorCodes.TenantNotResolved, "Tenant is not resolved.");
        }

        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<YearDto>(AppErrorCodes.Unauthorized, "Not authenticated.");
        }

        var country = await _countries.GetByIdAsync(command.CountryId, cancellationToken);
        if (country is null || country.IsDeleted)
        {
            return Result.Failure<YearDto>(AppErrorCodes.NotFound, "Country was not found.");
        }

        SchoolYear year;
        try
        {
            year = SchoolYear.Create(command.CountryId, command.Name, command.Sequence);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<YearDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }

        if (await _years.GetByNameAsync(year.CountryId, year.Name, cancellationToken) is not null)
        {
            return Result.Failure<YearDto>(
                AppErrorCodes.Conflict,
                "A school year with this name already exists for this country.");
        }

        if (await _years.GetBySequenceAsync(year.CountryId, year.Sequence, cancellationToken) is not null)
        {
            return Result.Failure<YearDto>(
                AppErrorCodes.Conflict,
                "A school year with this sequence already exists for this country.");
        }

        await _years.AddAsync(year, cancellationToken);
        await _audit.WriteAsync(
            AuditEvent.Create(
                "year.created",
                "Year",
                $"School year {year.Name} created for {country.Name}.",
                actorUserId: _currentUser.UserId,
                actorEmail: _currentUser.Email,
                entityId: year.Id),
            cancellationToken);

        return Result.Success(YearMapper.ToDto(year));
    }
}

public sealed record ListYearsQuery(Guid? CountryId = null);

public sealed class ListYearsHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly ISchoolYearRepository _years;

    public ListYearsHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        ISchoolYearRepository years)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _years = years;
    }

    public async Task<Result<IReadOnlyList<YearDto>>> HandleAsync(
        ListYearsQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!_currentTenant.IsResolved)
        {
            return Result.Failure<IReadOnlyList<YearDto>>(
                AppErrorCodes.TenantNotResolved,
                "Tenant is not resolved.");
        }

        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<IReadOnlyList<YearDto>>(AppErrorCodes.Unauthorized, "Not authenticated.");
        }

        var years = query.CountryId is Guid countryId
            ? await _years.ListByCountryIdAsync(countryId, cancellationToken)
            : await _years.ListAsync(cancellationToken);
        return Result.Success<IReadOnlyList<YearDto>>(years.Select(YearMapper.ToDto).ToList());
    }
}

public sealed record GetYearQuery(Guid YearId);

public sealed class GetYearHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly ISchoolYearRepository _years;

    public GetYearHandler(ICurrentTenant currentTenant, ICurrentUser currentUser, ISchoolYearRepository years)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _years = years;
    }

    public async Task<Result<YearDto>> HandleAsync(
        GetYearQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!_currentTenant.IsResolved)
        {
            return Result.Failure<YearDto>(AppErrorCodes.TenantNotResolved, "Tenant is not resolved.");
        }

        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<YearDto>(AppErrorCodes.Unauthorized, "Not authenticated.");
        }

        var year = await _years.GetByIdAsync(query.YearId, cancellationToken);
        return year is null
            ? Result.Failure<YearDto>(AppErrorCodes.NotFound, "School year was not found.")
            : Result.Success(YearMapper.ToDto(year));
    }
}

public sealed record UpdateYearCommand(Guid YearId, Guid CountryId, string Name, int Sequence);

public sealed class UpdateYearHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly ICountryRepository _countries;
    private readonly ISchoolYearRepository _years;
    private readonly IAuditWriter _audit;

    public UpdateYearHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        ICountryRepository countries,
        ISchoolYearRepository years,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _countries = countries;
        _years = years;
        _audit = audit;
    }

    public async Task<Result<YearDto>> HandleAsync(
        UpdateYearCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_currentTenant.IsResolved)
        {
            return Result.Failure<YearDto>(AppErrorCodes.TenantNotResolved, "Tenant is not resolved.");
        }

        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<YearDto>(AppErrorCodes.Unauthorized, "Not authenticated.");
        }

        var year = await _years.GetByIdAsync(command.YearId, cancellationToken);
        if (year is null)
        {
            return Result.Failure<YearDto>(AppErrorCodes.NotFound, "School year was not found.");
        }

        var country = await _countries.GetByIdAsync(command.CountryId, cancellationToken);
        if (country is null || country.IsDeleted)
        {
            return Result.Failure<YearDto>(AppErrorCodes.NotFound, "Country was not found.");
        }

        SchoolYear updated;
        try
        {
            updated = SchoolYear.Create(command.CountryId, command.Name, command.Sequence);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<YearDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }

        var existingName = await _years.GetByNameAsync(updated.CountryId, updated.Name, cancellationToken);
        if (existingName is not null && existingName.Id != year.Id)
        {
            return Result.Failure<YearDto>(
                AppErrorCodes.Conflict,
                "A school year with this name already exists for this country.");
        }

        var existingSequence = await _years.GetBySequenceAsync(
            updated.CountryId,
            updated.Sequence,
            cancellationToken);
        if (existingSequence is not null && existingSequence.Id != year.Id)
        {
            return Result.Failure<YearDto>(
                AppErrorCodes.Conflict,
                "A school year with this sequence already exists for this country.");
        }

        try
        {
            year.Update(command.CountryId, command.Name, command.Sequence);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<YearDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return Result.Failure<YearDto>(AppErrorCodes.Conflict, ex.Message);
        }

        await _years.UpdateAsync(year, cancellationToken);
        await _audit.WriteAsync(
            AuditEvent.Create(
                "year.updated",
                "Year",
                $"School year {year.Name} updated.",
                actorUserId: _currentUser.UserId,
                actorEmail: _currentUser.Email,
                entityId: year.Id),
            cancellationToken);

        return Result.Success(YearMapper.ToDto(year));
    }
}

public sealed record DeleteYearCommand(Guid YearId);

public sealed class DeleteYearHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly ISchoolYearRepository _years;
    private readonly IAuditWriter _audit;

    public DeleteYearHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        ISchoolYearRepository years,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _years = years;
        _audit = audit;
    }

    public async Task<Result> HandleAsync(
        DeleteYearCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_currentTenant.IsResolved)
        {
            return Result.Failure(AppErrorCodes.TenantNotResolved, "Tenant is not resolved.");
        }

        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure(AppErrorCodes.Unauthorized, "Not authenticated.");
        }

        var year = await _years.GetByIdAsync(command.YearId, cancellationToken);
        if (year is null)
        {
            return Result.Failure(AppErrorCodes.NotFound, "School year was not found.");
        }

        year.SoftDelete();
        await _years.UpdateAsync(year, cancellationToken);
        await _audit.WriteAsync(
            AuditEvent.Create(
                "year.deleted",
                "Year",
                $"School year {year.Name} deleted.",
                actorUserId: _currentUser.UserId,
                actorEmail: _currentUser.Email,
                entityId: year.Id),
            cancellationToken);

        return Result.Success();
    }
}
