using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Application.Tenancy;

public sealed record CountryDto(Guid Id, string Name, string CountryCode, DateTimeOffset CreatedAt);

public static class CountryMapper
{
    public static CountryDto ToDto(Country country) =>
        new(country.Id, country.Name, country.CountryCode, country.CreatedAt);
}

public sealed record CreateCountryCommand(string Name, string CountryCode);

public sealed class CreateCountryHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly ICountryRepository _countries;
    private readonly IAuditWriter _audit;

    public CreateCountryHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        ICountryRepository countries,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _countries = countries;
        _audit = audit;
    }

    public async Task<Result<CountryDto>> HandleAsync(
        CreateCountryCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_currentTenant.IsResolved)
        {
            return Result.Failure<CountryDto>(AppErrorCodes.TenantNotResolved, "Tenant is not resolved.");
        }

        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<CountryDto>(AppErrorCodes.Unauthorized, "Not authenticated.");
        }

        Country country;
        try
        {
            country = Country.Create(command.Name, command.CountryCode);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<CountryDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }

        var existing = await _countries.GetByNameAsync(country.Name, cancellationToken);
        if (existing is not null)
        {
            return Result.Failure<CountryDto>(AppErrorCodes.Conflict, "A country with this name already exists.");
        }

        await _countries.AddAsync(country, cancellationToken);

        await _audit.WriteAsync(
            AuditEvent.Create(
                "country.created",
                "Country",
                $"Country {country.Name} created.",
                actorUserId: _currentUser.UserId,
                actorEmail: _currentUser.Email,
                entityId: country.Id),
            cancellationToken);

        return Result.Success(CountryMapper.ToDto(country));
    }
}

public sealed record ListCountriesQuery;

public sealed class ListCountriesHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly ICountryRepository _countries;

    public ListCountriesHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        ICountryRepository countries)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _countries = countries;
    }

    public async Task<Result<IReadOnlyList<CountryDto>>> HandleAsync(
        ListCountriesQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!_currentTenant.IsResolved)
        {
            return Result.Failure<IReadOnlyList<CountryDto>>(
                AppErrorCodes.TenantNotResolved,
                "Tenant is not resolved.");
        }

        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<IReadOnlyList<CountryDto>>(
                AppErrorCodes.Unauthorized,
                "Not authenticated.");
        }

        var countries = await _countries.ListAsync(cancellationToken);
        var dtos = countries
            .Where(c => !c.IsDeleted)
            .Select(CountryMapper.ToDto)
            .ToList();

        return Result.Success<IReadOnlyList<CountryDto>>(dtos);
    }
}

public sealed record GetCountryQuery(Guid CountryId);

public sealed class GetCountryHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly ICountryRepository _countries;

    public GetCountryHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        ICountryRepository countries)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _countries = countries;
    }

    public async Task<Result<CountryDto>> HandleAsync(
        GetCountryQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!_currentTenant.IsResolved)
        {
            return Result.Failure<CountryDto>(AppErrorCodes.TenantNotResolved, "Tenant is not resolved.");
        }

        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<CountryDto>(AppErrorCodes.Unauthorized, "Not authenticated.");
        }

        var country = await _countries.GetByIdAsync(query.CountryId, cancellationToken);
        if (country is null || country.IsDeleted)
        {
            return Result.Failure<CountryDto>(AppErrorCodes.NotFound, "Country was not found.");
        }

        return Result.Success(CountryMapper.ToDto(country));
    }
}

public sealed record UpdateCountryCommand(Guid CountryId, string Name, string CountryCode);

public sealed class UpdateCountryHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly ICountryRepository _countries;
    private readonly IAuditWriter _audit;

    public UpdateCountryHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        ICountryRepository countries,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _countries = countries;
        _audit = audit;
    }

    public async Task<Result<CountryDto>> HandleAsync(
        UpdateCountryCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_currentTenant.IsResolved)
        {
            return Result.Failure<CountryDto>(AppErrorCodes.TenantNotResolved, "Tenant is not resolved.");
        }

        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<CountryDto>(AppErrorCodes.Unauthorized, "Not authenticated.");
        }

        var country = await _countries.GetByIdAsync(command.CountryId, cancellationToken);
        if (country is null || country.IsDeleted)
        {
            return Result.Failure<CountryDto>(AppErrorCodes.NotFound, "Country was not found.");
        }

        var existing = await _countries.GetByNameAsync(command.Name ?? string.Empty, cancellationToken);
        if (existing is not null && existing.Id != country.Id)
        {
            return Result.Failure<CountryDto>(AppErrorCodes.Conflict, "A country with this name already exists.");
        }

        try
        {
            country.Update(command.Name, command.CountryCode);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<CountryDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return Result.Failure<CountryDto>(AppErrorCodes.Conflict, ex.Message);
        }

        await _countries.UpdateAsync(country, cancellationToken);

        await _audit.WriteAsync(
            AuditEvent.Create(
                "country.updated",
                "Country",
                $"Country {country.Name} updated.",
                actorUserId: _currentUser.UserId,
                actorEmail: _currentUser.Email,
                entityId: country.Id),
            cancellationToken);

        return Result.Success(CountryMapper.ToDto(country));
    }
}

public sealed record DeleteCountryCommand(Guid CountryId);

public sealed class DeleteCountryHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly ICountryRepository _countries;
    private readonly IAuditWriter _audit;

    public DeleteCountryHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        ICountryRepository countries,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _countries = countries;
        _audit = audit;
    }

    public async Task<Result> HandleAsync(
        DeleteCountryCommand command,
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

        var country = await _countries.GetByIdAsync(command.CountryId, cancellationToken);
        if (country is null || country.IsDeleted)
        {
            return Result.Failure(AppErrorCodes.NotFound, "Country was not found.");
        }

        country.SoftDelete();
        await _countries.UpdateAsync(country, cancellationToken);

        await _audit.WriteAsync(
            AuditEvent.Create(
                "country.deleted",
                "Country",
                $"Country {country.Name} deleted.",
                actorUserId: _currentUser.UserId,
                actorEmail: _currentUser.Email,
                entityId: country.Id),
            cancellationToken);

        return Result.Success();
    }
}
