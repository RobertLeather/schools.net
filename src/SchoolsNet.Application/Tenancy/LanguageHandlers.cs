using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Application.Tenancy;

public sealed record LanguageDto(Guid Id, Guid CountryId, string Name, string CultureCode, DateTimeOffset CreatedAt);

public static class LanguageMapper
{
    public static LanguageDto ToDto(Language language) =>
        new(language.Id, language.CountryId, language.Name, language.CultureCode, language.CreatedAt);
}

public sealed record CreateLanguageCommand(Guid CountryId, string Name, string CultureCode);

public sealed class CreateLanguageHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly ICountryRepository _countries;
    private readonly ILanguageRepository _languages;
    private readonly IAuditWriter _audit;

    public CreateLanguageHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        ICountryRepository countries,
        ILanguageRepository languages,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _countries = countries;
        _languages = languages;
        _audit = audit;
    }

    public async Task<Result<LanguageDto>> HandleAsync(
        CreateLanguageCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_currentTenant.IsResolved)
        {
            return Result.Failure<LanguageDto>(AppErrorCodes.TenantNotResolved, "Tenant is not resolved.");
        }

        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<LanguageDto>(AppErrorCodes.Unauthorized, "Not authenticated.");
        }

        var country = await _countries.GetByIdAsync(command.CountryId, cancellationToken);
        if (country is null || country.IsDeleted)
        {
            return Result.Failure<LanguageDto>(AppErrorCodes.NotFound, "Country was not found.");
        }

        Language language;
        try
        {
            language = Language.Create(country.Id, command.Name, command.CultureCode);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<LanguageDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }

        var existing = await _languages.GetByCultureCodeAsync(language.CountryId, language.CultureCode, cancellationToken);
        if (existing is not null)
        {
            return Result.Failure<LanguageDto>(AppErrorCodes.Conflict, "A language with this culture already exists for this country.");
        }

        await _languages.AddAsync(language, cancellationToken);
        await _audit.WriteAsync(
            AuditEvent.Create(
                "language.created",
                "Language",
                $"Language {language.Name} created for {country.Name}.",
                actorUserId: _currentUser.UserId,
                actorEmail: _currentUser.Email,
                entityId: language.Id),
            cancellationToken);

        return Result.Success(LanguageMapper.ToDto(language));
    }
}

public sealed record ListLanguagesQuery;

public sealed class ListLanguagesHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly ILanguageRepository _languages;

    public ListLanguagesHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        ILanguageRepository languages)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _languages = languages;
    }

    public async Task<Result<IReadOnlyList<LanguageDto>>> HandleAsync(
        ListLanguagesQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!_currentTenant.IsResolved)
        {
            return Result.Failure<IReadOnlyList<LanguageDto>>(
                AppErrorCodes.TenantNotResolved,
                "Tenant is not resolved.");
        }

        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<IReadOnlyList<LanguageDto>>(AppErrorCodes.Unauthorized, "Not authenticated.");
        }

        if (_currentTenant.CountryId is not Guid countryId)
        {
            return Result.Success<IReadOnlyList<LanguageDto>>([]);
        }

        var languages = await _languages.ListByCountryIdAsync(countryId, cancellationToken);
        return Result.Success<IReadOnlyList<LanguageDto>>(
            languages.Where(language => !language.IsDeleted).Select(LanguageMapper.ToDto).ToList());
    }
}

public sealed record GetLanguageQuery(Guid LanguageId);

public sealed class GetLanguageHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly ILanguageRepository _languages;

    public GetLanguageHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        ILanguageRepository languages)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _languages = languages;
    }

    public async Task<Result<LanguageDto>> HandleAsync(
        GetLanguageQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!_currentTenant.IsResolved)
        {
            return Result.Failure<LanguageDto>(AppErrorCodes.TenantNotResolved, "Tenant is not resolved.");
        }

        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<LanguageDto>(AppErrorCodes.Unauthorized, "Not authenticated.");
        }

        var language = await _languages.GetByIdAsync(query.LanguageId, cancellationToken);
        if (language is null || language.IsDeleted)
        {
            return Result.Failure<LanguageDto>(AppErrorCodes.NotFound, "Language was not found.");
        }

        return Result.Success(LanguageMapper.ToDto(language));
    }
}

public sealed record UpdateLanguageCommand(Guid LanguageId, string Name, string CultureCode);

public sealed class UpdateLanguageHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly ILanguageRepository _languages;
    private readonly IAuditWriter _audit;

    public UpdateLanguageHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        ILanguageRepository languages,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _languages = languages;
        _audit = audit;
    }

    public async Task<Result<LanguageDto>> HandleAsync(
        UpdateLanguageCommand command,
        CancellationToken cancellationToken = default)
    {
        if (!_currentTenant.IsResolved)
        {
            return Result.Failure<LanguageDto>(AppErrorCodes.TenantNotResolved, "Tenant is not resolved.");
        }

        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<LanguageDto>(AppErrorCodes.Unauthorized, "Not authenticated.");
        }

        var language = await _languages.GetByIdAsync(command.LanguageId, cancellationToken);
        if (language is null || language.IsDeleted)
        {
            return Result.Failure<LanguageDto>(AppErrorCodes.NotFound, "Language was not found.");
        }

        var existing = await _languages.GetByCultureCodeAsync(
            language.CountryId,
            command.CultureCode,
            cancellationToken);
        if (existing is not null && existing.Id != language.Id)
        {
            return Result.Failure<LanguageDto>(AppErrorCodes.Conflict, "A language with this culture already exists for this country.");
        }

        try
        {
            language.Update(command.Name, command.CultureCode);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<LanguageDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return Result.Failure<LanguageDto>(AppErrorCodes.Conflict, ex.Message);
        }

        await _languages.UpdateAsync(language, cancellationToken);
        await _audit.WriteAsync(
            AuditEvent.Create(
                "language.updated",
                "Language",
                $"Language {language.Name} updated.",
                actorUserId: _currentUser.UserId,
                actorEmail: _currentUser.Email,
                entityId: language.Id),
            cancellationToken);

        return Result.Success(LanguageMapper.ToDto(language));
    }
}

public sealed record DeleteLanguageCommand(Guid LanguageId);

public sealed class DeleteLanguageHandler
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly ILanguageRepository _languages;
    private readonly IAuditWriter _audit;

    public DeleteLanguageHandler(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        ILanguageRepository languages,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _languages = languages;
        _audit = audit;
    }

    public async Task<Result> HandleAsync(
        DeleteLanguageCommand command,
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

        var language = await _languages.GetByIdAsync(command.LanguageId, cancellationToken);
        if (language is null || language.IsDeleted)
        {
            return Result.Failure(AppErrorCodes.NotFound, "Language was not found.");
        }

        language.SoftDelete();
        await _languages.UpdateAsync(language, cancellationToken);
        await _audit.WriteAsync(
            AuditEvent.Create(
                "language.deleted",
                "Language",
                $"Language {language.Name} deleted.",
                actorUserId: _currentUser.UserId,
                actorEmail: _currentUser.Email,
                entityId: language.Id),
            cancellationToken);

        return Result.Success();
    }
}
