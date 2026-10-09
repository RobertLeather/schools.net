using SchoolsNet.Domain.Assessments;

namespace SchoolsNet.Domain.Tracker;

/// <summary>PT-03 / ASM-03: map stored statutory results onto Tracker subjects and outcomes.</summary>
public static class StatutoryTrackerMapper
{
    public static TrackerFeedMapping? Map(StatutoryAssessmentResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        var subject = MapSubject(result.AssessmentType, result.Subject);
        if (subject is null || !TrackerSubjects.IsValid(subject))
        {
            return null;
        }

        var outcome = MapOutcome(result.AssessmentType, result.Result);
        if (outcome is null || !TrackerOutcomes.IsValid(outcome))
        {
            return null;
        }

        var term = TrackerCalendar.TermFor(result.ResultDate);
        return new TrackerFeedMapping(result.Id, result.PupilId, subject, result.AcademicYear, term, outcome);
    }

    public static string? MapSubject(string assessmentType, string subject)
    {
        var type = StatutoryAssessmentTypes.Normalise(assessmentType);
        if (type == StatutoryAssessmentTypes.Phonics)
        {
            return TrackerSubjects.Phonics;
        }

        return TrackerSubjects.Normalise(subject);
    }

    public static string? MapOutcome(string assessmentType, string result)
    {
        if (string.IsNullOrWhiteSpace(result))
        {
            return null;
        }

        var token = result.Trim().ToLowerInvariant();
        var type = StatutoryAssessmentTypes.Normalise(assessmentType);
        if (type == StatutoryAssessmentTypes.Phonics)
        {
            return token switch
            {
                "wa" or "wt+" => TrackerOutcomes.Expected,
                "wt" => TrackerOutcomes.WorkingTowards,
                "a" or "q" or "d" => TrackerOutcomes.Below,
                _ => TrackerOutcomes.IsValid(TrackerOutcomes.Normalise(token))
                    ? TrackerOutcomes.Normalise(token)
                    : null
            };
        }

        try
        {
            var normalised = TrackerOutcomes.Normalise(token);
            return TrackerOutcomes.IsValid(normalised) ? normalised : null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}

public sealed record TrackerFeedMapping(
    Guid StatutoryResultId,
    Guid PupilId,
    string Subject,
    string AcademicYear,
    string Term,
    string Outcome);
