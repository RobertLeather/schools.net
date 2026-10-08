using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.Meals;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class PupilMealEligibilityRepository : IPupilMealEligibilityRepository
{
    private readonly ISchoolDbContextAccessor _accessor;

    public PupilMealEligibilityRepository(ISchoolDbContextAccessor accessor) => _accessor = accessor;

    private SchoolDbContext Db => _accessor.DbContext;

    public Task<PupilMealEligibility?> GetByPupilIdAsync(Guid pupilId, CancellationToken cancellationToken = default) =>
        Db.MealEligibilities.FirstOrDefaultAsync(e => e.PupilId == pupilId, cancellationToken);

    public async Task<IReadOnlyList<PupilMealEligibility>> ListAsync(CancellationToken cancellationToken = default) =>
        await Db.MealEligibilities.OrderBy(e => e.PupilId).ToListAsync(cancellationToken);

    public async Task AddAsync(PupilMealEligibility eligibility, CancellationToken cancellationToken = default)
    {
        Db.MealEligibilities.Add(eligibility);
        await Db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(PupilMealEligibility eligibility, CancellationToken cancellationToken = default)
    {
        Db.MealEligibilities.Update(eligibility);
        await Db.SaveChangesAsync(cancellationToken);
    }
}
