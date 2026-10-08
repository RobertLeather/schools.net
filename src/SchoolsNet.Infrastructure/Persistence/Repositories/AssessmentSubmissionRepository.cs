using Microsoft.EntityFrameworkCore;
using SchoolsNet.Domain.Assessments;
using SchoolsNet.Domain.Ports;

namespace SchoolsNet.Infrastructure.Persistence.Repositories;

public sealed class AssessmentSubmissionRepository : IAssessmentSubmissionRepository
{
    private readonly ISchoolDbContextAccessor _accessor;

    public AssessmentSubmissionRepository(ISchoolDbContextAccessor accessor) => _accessor = accessor;

    private SchoolDbContext Db => _accessor.DbContext;

    public async Task<AssessmentSubmission?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var submission = await Db.AssessmentSubmissions.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (submission is null)
        {
            return null;
        }

        await HydrateAsync(submission, cancellationToken);
        return submission;
    }

    public async Task<IReadOnlyList<AssessmentSubmission>> ListAsync(CancellationToken cancellationToken = default)
    {
        var items = await Db.AssessmentSubmissions.OrderByDescending(s => s.CreatedAt).ToListAsync(cancellationToken);
        foreach (var submission in items)
        {
            await HydrateAsync(submission, cancellationToken);
        }

        return items;
    }

    public async Task AddAsync(AssessmentSubmission submission, CancellationToken cancellationToken = default)
    {
        Db.AssessmentSubmissions.Add(submission);
        SyncChildren(submission);
        await Db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(AssessmentSubmission submission, CancellationToken cancellationToken = default)
    {
        Db.AssessmentSubmissions.Update(submission);
        SyncChildren(submission);
        await Db.SaveChangesAsync(cancellationToken);
    }

    private async Task HydrateAsync(AssessmentSubmission submission, CancellationToken cancellationToken)
    {
        var items = await Db.AssessmentSubmissionItems
            .Where(i => i.SubmissionId == submission.Id)
            .ToListAsync(cancellationToken);
        var issues = await Db.AssessmentValidationIssues
            .Where(i => i.SubmissionId == submission.Id)
            .ToListAsync(cancellationToken);
        submission.Hydrate(items, issues);
    }

    private void SyncChildren(AssessmentSubmission submission)
    {
        foreach (var item in submission.Items)
        {
            if (Db.Entry(item).State == EntityState.Detached)
            {
                Db.AssessmentSubmissionItems.Add(item);
            }
        }

        var existingIssues = Db.AssessmentValidationIssues.Local.Where(i => i.SubmissionId == submission.Id).ToList();
        foreach (var issue in existingIssues)
        {
            if (submission.Issues.All(i => i.Id != issue.Id))
            {
                Db.AssessmentValidationIssues.Remove(issue);
            }
        }

        foreach (var issue in submission.Issues)
        {
            if (Db.Entry(issue).State == EntityState.Detached)
            {
                Db.AssessmentValidationIssues.Add(issue);
            }
        }
    }
}
