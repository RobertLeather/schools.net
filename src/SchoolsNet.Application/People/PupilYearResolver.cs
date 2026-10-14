using SchoolsNet.Application.Abstractions;
using SchoolsNet.Application.Common;
using SchoolsNet.Domain.Ports;
using SchoolsNet.Domain.Tenancy;

namespace SchoolsNet.Application.People;

internal static class PupilYearResolver
{
    public static async Task<Result<SchoolYear?>> ResolveAsync(
        Guid? yearId,
        ICurrentTenant tenant,
        ISchoolYearRepository years,
        CancellationToken cancellationToken)
    {
        if (yearId is null || yearId == Guid.Empty)
        {
            return Result.Success<SchoolYear?>(null);
        }

        if (tenant.CountryId is not Guid countryId)
        {
            return Result.Failure<SchoolYear?>(
                AppErrorCodes.ValidationFailed,
                "Set the school's country before assigning a year.");
        }

        var year = await years.GetByIdAsync(yearId.Value, cancellationToken);
        if (year is null || year.IsDeleted)
        {
            return Result.Failure<SchoolYear?>(AppErrorCodes.ValidationFailed, "Year was not found.");
        }

        if (year.CountryId != countryId)
        {
            return Result.Failure<SchoolYear?>(
                AppErrorCodes.ValidationFailed,
                "Year does not belong to the school's country.");
        }

        return Result.Success<SchoolYear?>(year);
    }
}
