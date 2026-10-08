using SchoolsNet.Domain.Meals;

namespace SchoolsNet.Domain.Ports;

public interface IMealRegisterRepository
{
    Task<MealRegister?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<MealRegister?> GetByDateAsync(DateOnly serviceDate, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MealRegister>> ListAsync(
        DateOnly? from,
        DateOnly? to,
        CancellationToken cancellationToken = default);

    Task AddAsync(MealRegister register, CancellationToken cancellationToken = default);

    Task UpdateAsync(MealRegister register, CancellationToken cancellationToken = default);
}
