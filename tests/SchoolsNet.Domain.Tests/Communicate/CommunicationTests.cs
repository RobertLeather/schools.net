using SchoolsNet.Domain.Communicate;
using SchoolsNet.Domain.Organisation;
using SchoolsNet.Domain.People;

namespace SchoolsNet.Domain.Tests.Communicate;

public sealed class CommunicationTests
{
    [Fact]
    public void Year_audience_resolves_contacts_with_email_for_the_channel()
    {
        var pupil = Pupil.Create(PersonName.Create("Alice", "Oakley"), yearGroup: "Y3");
        var other = Pupil.Create(PersonName.Create("Tom", "Oaks"), yearGroup: "Y4");
        var contact = Contact.Create(PersonName.Create("Carol", "Oakley"), email: "carol@example.com", phone: "01150001001");
        var link = PupilContactLink.Create(pupil.Id, contact.Id, "Mother", 1, true);

        var pupilIds = CommunicationAudienceResolver.ResolvePupilIds(
            CommunicationAudienceTypes.Year,
            "Y3",
            [pupil, other],
            [],
            [],
            []);
        Assert.Equal([pupil.Id], pupilIds);

        var resolved = CommunicationAudienceResolver.ResolveContacts(
            pupilIds, [link], [contact], CommunicationChannels.Email);
        Assert.Single(resolved);
        Assert.Equal("carol@example.com", resolved[0].Address);
    }

    [Fact]
    public void Class_audience_uses_teaching_group_membership()
    {
        var pupil = Pupil.Create(PersonName.Create("Bob", "Rivers"), yearGroup: "Y10");
        var group = TeachingGroup.Create("Class 10B", "10B", GroupTypes.Registration, "Y10");
        var membership = group.AddMember(pupil.Id);

        var ids = CommunicationAudienceResolver.ResolvePupilIds(
            CommunicationAudienceTypes.Class,
            group.Id.ToString(),
            [pupil],
            [group],
            [membership],
            []);
        Assert.Equal([pupil.Id], ids);
    }

    [Fact]
    public void Draft_queues_and_sends_when_every_recipient_has_an_address()
    {
        var user = Guid.CreateVersion7();
        var message = CommunicationMessage.Draft(
            CommunicationChannels.Sms,
            "Club reminder",
            "Football club is on Thursday.",
            CommunicationAudienceTypes.Year,
            "Y3",
            user);
        var contactId = Guid.CreateVersion7();
        var pupilId = Guid.CreateVersion7();
        message.Queue([new CommunicationRecipientDraft(contactId, pupilId, "01150001001")]);
        message.MarkRecipientSent(message.Recipients[0].Id);
        message.CompleteDispatch();

        Assert.Equal(CommunicationStatuses.Sent, message.Status);
        Assert.Equal(CommunicationRecipientStatuses.Sent, message.Recipients[0].Status);
        Assert.NotNull(message.SentAt);
    }

    [Fact]
    public void Custom_list_requires_pupils()
    {
        var user = Guid.CreateVersion7();
        Assert.Throws<ArgumentException>(() => CustomRecipientList.Create("Empty", [], user));
        var list = CustomRecipientList.Create("Year 3 families", [Guid.CreateVersion7()], user);
        Assert.Equal("Year 3 families", list.Name);
        Assert.Single(list.PupilIds);
    }
}
