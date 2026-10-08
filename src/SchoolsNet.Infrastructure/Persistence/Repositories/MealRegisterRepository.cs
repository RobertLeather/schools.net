using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.Meals;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class MealRegisterRepository : IMealRegisterRepository
{
    private readonly ISchoolDbContextAccessor _accessor;

    public MealRegisterRepository(ISchoolDbContextAccessor accessor) => _accessor = accessor;

    private SchoolDbContext Db => _accessor.DbContext;

    public async Task<MealRegister?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var register = await Db.MealRegisters.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (register is null)
        {
            return null;
        }

        await HydrateAsync(register, cancellationToken);
        return register;
    }

    public async Task<MealRegister?> GetByDateAsync(DateOnly serviceDate, CancellationToken cancellationToken = default)
    {
        var register = await Db.MealRegisters.FirstOrDefaultAsync(r => r.ServiceDate == serviceDate, cancellationToken);
        if (register is null)
        {
            return null;
        }

        await HydrateAsync(register, cancellationToken);
        return register;
    }

    public async Task<IReadOnlyList<MealRegister>> ListAsync(
        DateOnly? from,
        DateOnly? to,
        CancellationToken cancellationToken = default)
    {
        var query = Db.MealRegisters.AsQueryable();
        if (from is not null)
        {
            query = query.Where(r => r.ServiceDate >= from);
        }

        if (to is not null)
        {
            query = query.Where(r => r.ServiceDate <= to);
        }

        var registers = await query.OrderByDescending(r => r.ServiceDate).ToListAsync(cancellationToken);
        await HydrateManyAsync(registers, cancellationToken);
        return registers;
    }

    public async Task AddAsync(MealRegister register, CancellationToken cancellationToken = default)
    {
        Db.MealRegisters.Add(register);
        SyncChoices(register);
        await Db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(MealRegister register, CancellationToken cancellationToken = default)
    {
        Db.MealRegisters.Update(register);
        SyncChoices(register);
        await Db.SaveChangesAsync(cancellationToken);
    }

    private async Task HydrateAsync(MealRegister register, CancellationToken cancellationToken)
    {
        var choices = await Db.MealChoices.Where(c => c.RegisterId == register.Id).ToListAsync(cancellationToken);
        register.HydrateChoices(choices);
    }

    private async Task HydrateManyAsync(IReadOnlyList<MealRegister> registers, CancellationToken cancellationToken)
    {
        if (registers.Count == 0)
        {
            return;
        }

        var ids = registers.Select(r => r.Id).ToList();
        var choices = await Db.MealChoices.Where(c => ids.Contains(c.RegisterId)).ToListAsync(cancellationToken);
        var byRegister = choices.GroupBy(c => c.RegisterId).ToDictionary(g => g.Key, g => g.ToList());
        foreach (var register in registers)
        {
            register.HydrateChoices(byRegister.GetValueOrDefault(register.Id) ?? []);
        }
    }

    private void SyncChoices(MealRegister register)
    {
        foreach (var choice in register.Choices)
        {
            var entry = Db.Entry(choice);
            if (entry.State == EntityState.Detached)
            {
                Db.MealChoices.Add(choice);
            }
        }
    }
}
