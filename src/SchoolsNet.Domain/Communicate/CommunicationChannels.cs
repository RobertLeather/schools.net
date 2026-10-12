namespace SchoolsNet.Domain.Communicate;

public static class CommunicationChannels
{
    public const string Email = "email";
    public const string Sms = "sms";

    public static readonly IReadOnlyList<string> All = [Email, Sms];

    public static bool IsValid(string channel) =>
        All.Contains(Normalise(channel), StringComparer.Ordinal);

    public static string Normalise(string channel)
    {
        if (string.IsNullOrWhiteSpace(channel))
        {
            throw new ArgumentException("Channel is required.", nameof(channel));
        }

        return channel.Trim().ToLowerInvariant() switch
        {
            "mail" or "e-mail" => Email,
            "text" or "txt" => Sms,
            var value => value
        };
    }
}

public static class CommunicationAudienceTypes
{
    public const string Year = "year";
    public const string Class = "class";
    public const string Cohort = "cohort";
    public const string Custom = "custom";

    public static readonly IReadOnlyList<string> All = [Year, Class, Cohort, Custom];

    public static bool IsValid(string audienceType) =>
        All.Contains(Normalise(audienceType), StringComparer.Ordinal);

    public static string Normalise(string audienceType)
    {
        if (string.IsNullOrWhiteSpace(audienceType))
        {
            throw new ArgumentException("Audience type is required.", nameof(audienceType));
        }

        return audienceType.Trim().ToLowerInvariant() switch
        {
            "year_group" or "yeargroup" => Year,
            "teaching_group" or "registration" => Class,
            "year_cohort" => Cohort,
            "list" or "custom_list" => Custom,
            var value => value
        };
    }
}

public static class CommunicationStatuses
{
    public const string Draft = "draft";
    public const string Queued = "queued";
    public const string Sent = "sent";
    public const string Failed = "failed";
}

public static class CommunicationRecipientStatuses
{
    public const string Pending = "pending";
    public const string Sent = "sent";
    public const string Skipped = "skipped";
    public const string Failed = "failed";
}
