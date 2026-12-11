using SaleConnect.Core.Entities;
using SaleConnect.Core.Enums;
using SaleConnect.Core.Exceptions;
using Xunit;

namespace SaleConnect.UnitTests.Entities;

public class ActivityTests
{
    private static readonly DateTime Now = new(2026, 12, 12, 9, 0, 0);
    private static readonly TimeSpan LeadTime = TimeSpan.FromMinutes(60);

    private static Activity Meeting(DateTime? due)
        => new(ActivityType.Meeting, "Họp với khách", null, due, customerId: 1, leadId: null, dealId: null, createdByUserId: "u1");

    [Fact]
    public void MeetingWithinLeadTime_NeedsReminder()
        => Assert.True(Meeting(Now.AddMinutes(30)).NeedsReminder(Now, LeadTime));

    [Fact]
    public void MeetingTooFarOrInThePast_DoesNotNeedReminder()
    {
        Assert.False(Meeting(Now.AddHours(3)).NeedsReminder(Now, LeadTime));
        Assert.False(Meeting(Now.AddMinutes(-5)).NeedsReminder(Now, LeadTime));
    }

    [Fact]
    public void Reminder_IsSentOnlyOnce_UntilRescheduled()
    {
        var a = Meeting(Now.AddMinutes(30));
        a.MarkReminderSent(Now);
        Assert.False(a.NeedsReminder(Now, LeadTime));

        a.Reschedule(Now.AddMinutes(45));
        Assert.True(a.NeedsReminder(Now, LeadTime));
    }

    [Fact]
    public void NoteWithoutDueDate_IsCompletedImmediately()
    {
        var note = new Activity(ActivityType.Note, "Ghi chú", null, null, 1, null, null, "u1");
        Assert.True(note.IsCompleted);
        Assert.False(note.NeedsReminder(Now, LeadTime));
    }

    [Fact]
    public void Activity_MustBelongToSomething()
        => Assert.Throws<DomainException>(() => new Activity(ActivityType.Call, "Gọi", null, null, null, null, null, "u1"));
}
