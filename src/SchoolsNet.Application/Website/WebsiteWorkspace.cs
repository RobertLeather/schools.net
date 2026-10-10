using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Application.Records;
using SchoolsNet.Domain.Audit;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Tenancy;
using SchoolsNet.Domain.Website;

namespace SchoolsNet.Application.Website;

public sealed class WebsiteWorkspace
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ICurrentUser _currentUser;
    private readonly IModuleRepository _modules;
    private readonly ITenantRepository _tenants;
    private readonly ISchoolWebsiteRepository _websites;
    private readonly ITeachingGroupRepository _groups;
    private readonly IAuditWriter _audit;

    public WebsiteWorkspace(
        ICurrentTenant currentTenant,
        ICurrentUser currentUser,
        IModuleRepository modules,
        ITenantRepository tenants,
        ISchoolWebsiteRepository websites,
        ITeachingGroupRepository groups,
        IAuditWriter audit)
    {
        _currentTenant = currentTenant;
        _currentUser = currentUser;
        _modules = modules;
        _tenants = tenants;
        _websites = websites;
        _groups = groups;
        _audit = audit;
    }

    public async Task<Result<WebsiteEditorDto>> GetEditorAsync(CancellationToken cancellationToken)
    {
        var ready = await ReadyAsync(publicSite: false, cancellationToken);
        if (ready.Error is not null)
        {
            return Result.Failure<WebsiteEditorDto>(ready.Error.ErrorCode!, ready.Error.ErrorMessage!);
        }

        if (!AccessPolicies.CanViewWebsite(_currentUser.Roles))
        {
            return Result.Failure<WebsiteEditorDto>(AppErrorCodes.Forbidden, "Not permitted to view the school website.");
        }

        var canEdit = AccessPolicies.CanManageWebsite(_currentUser.Roles);
        var site = await _websites.GetAsync(cancellationToken);
        if (site is null)
        {
            if (!canEdit)
            {
                return Result.Success(WebsiteMapper.EmptyEditor(ready.Tenant!));
            }

            site = SchoolWebsite.Open(ready.Tenant!.Name, ready.Tenant.Urn, ready.Tenant.Phase);
            await _websites.AddAsync(site, cancellationToken);
            await AuditAsync("website.opened", site.Id, $"Opened the school website for {site.SchoolName}.", cancellationToken);
            return Result.Success(WebsiteMapper.ToEditor(site, canEdit));
        }

        if (site.BindSchoolIdentity(ready.Tenant!.Name, ready.Tenant.Urn, ready.Tenant.Phase))
        {
            await _websites.UpdateAsync(site, cancellationToken);
        }

        return Result.Success(WebsiteMapper.ToEditor(site, canEdit));
    }

    public async Task<Result<PublicWebsiteDto>> GetPublicAsync(CancellationToken cancellationToken)
    {
        var ready = await ReadyAsync(publicSite: true, cancellationToken);
        if (ready.Error is not null)
        {
            return Result.Failure<PublicWebsiteDto>(ready.Error.ErrorCode!, ready.Error.ErrorMessage!);
        }

        var site = await _websites.GetAsync(cancellationToken);
        var groups = await _groups.ListAsync(cancellationToken);
        var names = groups.ToDictionary(group => group.Id, group => group.Name);
        return Result.Success(WebsiteMapper.ToPublic(ready.Tenant!, site, names));
    }

    public async Task<Result<WebsiteEditorDto>> EditAsync(
        Func<SchoolWebsite, Task> mutate,
        string auditAction,
        string auditSummary,
        CancellationToken cancellationToken)
    {
        var ready = await ReadyAsync(publicSite: false, cancellationToken);
        if (ready.Error is not null)
        {
            return Result.Failure<WebsiteEditorDto>(ready.Error.ErrorCode!, ready.Error.ErrorMessage!);
        }

        if (!AccessPolicies.CanManageWebsite(_currentUser.Roles) || _currentUser.UserId is null)
        {
            return Result.Failure<WebsiteEditorDto>(AppErrorCodes.Forbidden, "Not permitted to edit the school website.");
        }

        var site = await _websites.GetAsync(cancellationToken);
        if (site is null)
        {
            return Result.Failure<WebsiteEditorDto>(AppErrorCodes.NotFound, "School website was not found.");
        }

        site.BindSchoolIdentity(ready.Tenant!.Name, ready.Tenant.Urn, ready.Tenant.Phase);

        try
        {
            await mutate(site);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure<WebsiteEditorDto>(AppErrorCodes.ValidationFailed, ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            var code = ex.Message.Contains("not found", StringComparison.OrdinalIgnoreCase)
                ? AppErrorCodes.NotFound
                : ex.Message.Contains("already exists", StringComparison.OrdinalIgnoreCase)
                    ? AppErrorCodes.Conflict
                    : AppErrorCodes.ValidationFailed;
            return Result.Failure<WebsiteEditorDto>(code, ex.Message);
        }

        await _websites.UpdateAsync(site, cancellationToken);
        await AuditAsync(auditAction, site.Id, auditSummary, cancellationToken);
        return Result.Success(WebsiteMapper.ToEditor(site, canEdit: true));
    }

    public async Task<Result?> RequireGroupAsync(Guid? groupId, CancellationToken cancellationToken)
    {
        if (groupId is null || groupId == Guid.Empty)
        {
            return null;
        }

        var group = await _groups.GetByIdAsync(groupId.Value, cancellationToken);
        return group is null
            ? Result.Failure(AppErrorCodes.ValidationFailed, "Class was not found in this school.")
            : null;
    }

    private async Task<(Tenant? Tenant, Result? Error)> ReadyAsync(bool publicSite, CancellationToken cancellationToken)
    {
        var gate = publicSite
            ? await RequestGuard.PublicWebsiteAsync(_currentTenant, _modules, cancellationToken)
            : await RequestGuard.WebsiteAsync(_currentTenant, _currentUser, _modules, cancellationToken);
        if (gate is not null)
        {
            return (null, gate);
        }

        var tenant = await _tenants.GetByIdAsync(_currentTenant.TenantId!.Value, cancellationToken);
        if (tenant is null)
        {
            return (null, Result.Failure(AppErrorCodes.TenantNotFound, "School tenant was not found."));
        }

        return (tenant, null);
    }

    private Task AuditAsync(string action, Guid entityId, string summary, CancellationToken cancellationToken) =>
        _audit.WriteAsync(
            AuditEvent.Create(action, "school_website", summary, _currentUser.UserId, _currentUser.Email, entityId),
            cancellationToken);
}
