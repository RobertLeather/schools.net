using SchoolsNet.Domain.Statutory;

namespace SchoolsNet.Domain.Assessments;

/// <summary>ASM-02: validation before statutory assessment submit.</summary>
public static class AssessmentValidator
{
    public static IReadOnlyList<AssessmentValidationIssue> Validate(
        AssessmentSubmission submission,
        IReadOnlyList<StatutoryAssessmentResult> results)
    {
        ArgumentNullException.ThrowIfNull(submission);
        ArgumentNullException.ThrowIfNull(results);

        var issues = new List<AssessmentValidationIssue>();
        var byId = results.ToDictionary(r => r.Id);
        foreach (var item in submission.Items)
        {
            if (!byId.TryGetValue(item.ResultId, out var result))
            {
                issues.Add(AssessmentValidationIssue.Create(
                    submission.Id,
                    "ASM_MISSING_RESULT",
                    CensusSeverities.Error,
                    "A selected assessment result was not found.",
                    item.ResultId));
                continue;
            }

            if (!string.Equals(result.AssessmentType, submission.AssessmentType, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(result.AcademicYear, submission.AcademicYear, StringComparison.OrdinalIgnoreCase))
            {
                issues.Add(AssessmentValidationIssue.Create(
                    submission.Id,
                    "ASM_MISMATCH",
                    CensusSeverities.Error,
                    "Result type or academic year does not match the submission.",
                    result.Id));
            }

            if (string.IsNullOrWhiteSpace(result.Result))
            {
                issues.Add(AssessmentValidationIssue.Create(
                    submission.Id,
                    "ASM_EMPTY_RESULT",
                    CensusSeverities.Error,
                    "Assessment result is empty.",
                    result.Id));
            }
        }

        if (submission.Items.Count == 0)
        {
            issues.Add(AssessmentValidationIssue.Create(
                submission.Id,
                "ASM_EMPTY",
                CensusSeverities.Error,
                "Select at least one stored result to submit."));
        }

        return issues;
    }
}
