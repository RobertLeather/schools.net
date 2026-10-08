using SchoolsNet.Domain.Meals;

namespace SchoolsNet.Domain.Ports;

public interface IPupilMealEligibilityRepository
{
    Task<PupilMealEligibility?> GetByPupilIdAsync(Guid pupilId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PupilMealEligibility>> ListAsync(CancellationToken cancellationToken = default);

    Task AddAsync(PupilMealEligibility eligibility, CancellationToken cancellationToken = default);

    Task UpdateAsync(PupilMealEligibility eligibility, CancellationToken cancellationToken = default);
}
