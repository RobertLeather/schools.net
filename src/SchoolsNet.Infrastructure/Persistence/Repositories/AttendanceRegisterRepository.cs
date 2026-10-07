using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.Attendance;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class AttendanceRegisterRepository : IAttendanceRegisterRepository
{
    private readonly ISchoolDbContextAccessor _accessor;

    public AttendanceRegisterRepository(ISchoolDbContextAccessor accessor) => _accessor = accessor;

    private SchoolDbContext Db => _accessor.DbContext;

    public async Task<AttendanceRegister?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var register = await Db.AttendanceRegisters.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        if (register is null)
        {
            return null;
        }

        await HydrateAsync(register, cancellationToken);
        return register;
    }

    public async Task<AttendanceRegister?> GetByGroupSessionAsync(
        Guid teachingGroupId,
        DateOnly sessionDate,
        string session,
        CancellationToken cancellationToken = default)
    {
        var normalised = AttendanceSessions.IsValid(session)
            ? AttendanceSessions.Normalise(session)
            : session;
        var register = await Db.AttendanceRegisters.FirstOrDefaultAsync(
            r => r.TeachingGroupId == teachingGroupId
                 && r.SessionDate == sessionDate
                 && r.Session == normalised,
            cancellationToken);
        if (register is null)
        {
            return null;
        }

        await HydrateAsync(register, cancellationToken);
        return register;
    }

    public async Task<IReadOnlyList<AttendanceRegister>> ListAsync(
        DateOnly? from,
        DateOnly? to,
        Guid? teachingGroupId,
        CancellationToken cancellationToken = default)
    {
        var query = Db.AttendanceRegisters.AsQueryable();
        if (from is not null)
        {
            query = query.Where(r => r.SessionDate >= from);
        }

        if (to is not null)
        {
            query = query.Where(r => r.SessionDate <= to);
        }

        if (teachingGroupId is not null)
        {
            query = query.Where(r => r.TeachingGroupId == teachingGroupId);
        }

        var registers = await query
            .OrderByDescending(r => r.SessionDate)
            .ThenBy(r => r.Session)
            .ToListAsync(cancellationToken);
        await HydrateManyAsync(registers, cancellationToken);
        return registers;
    }

    public async Task<IReadOnlyList<AttendanceRegister>> ListForPupilsAsync(
        IReadOnlyCollection<Guid> pupilIds,
        DateOnly from,
        DateOnly to,
        CancellationToken cancellationToken = default)
    {
        if (pupilIds.Count == 0)
        {
            return [];
        }

        var registerIds = await Db.AttendanceMarks
            .Where(m => pupilIds.Contains(m.PupilId))
            .Select(m => m.RegisterId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var registers = await Db.AttendanceRegisters
            .Where(r => registerIds.Contains(r.Id) && r.SessionDate >= from && r.SessionDate <= to)
            .OrderByDescending(r => r.SessionDate)
            .ToListAsync(cancellationToken);
        await HydrateManyAsync(registers, cancellationToken);
        return registers;
    }

    public async Task AddAsync(AttendanceRegister register, CancellationToken cancellationToken = default)
    {
        Db.AttendanceRegisters.Add(register);
        SyncMarks(register);
        await Db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(AttendanceRegister register, CancellationToken cancellationToken = default)
    {
        Db.AttendanceRegisters.Update(register);
        SyncMarks(register);
        await Db.SaveChangesAsync(cancellationToken);
    }

    private async Task HydrateAsync(AttendanceRegister register, CancellationToken cancellationToken)
    {
        var marks = await Db.AttendanceMarks
            .Where(m => m.RegisterId == register.Id)
            .ToListAsync(cancellationToken);
        register.HydrateMarks(marks);
    }

    private async Task HydrateManyAsync(IReadOnlyList<AttendanceRegister> registers, CancellationToken cancellationToken)
    {
        if (registers.Count == 0)
        {
            return;
        }

        var ids = registers.Select(r => r.Id).ToList();
        var marks = await Db.AttendanceMarks
            .Where(m => ids.Contains(m.RegisterId))
            .ToListAsync(cancellationToken);
        var byRegister = marks.GroupBy(m => m.RegisterId).ToDictionary(g => g.Key, g => g.ToList());
        foreach (var register in registers)
        {
            register.HydrateMarks(byRegister.GetValueOrDefault(register.Id) ?? []);
        }
    }

    private void SyncMarks(AttendanceRegister register)
    {
        foreach (var mark in register.Marks)
        {
            var entry = Db.Entry(mark);
            if (entry.State == EntityState.Detached)
            {
                Db.AttendanceMarks.Add(mark);
            }
        }
    }
}
