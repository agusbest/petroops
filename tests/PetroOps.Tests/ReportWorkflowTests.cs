using PetroOps.Api.Common;
using PetroOps.Api.Models;

namespace PetroOps.Tests;

public class ReportWorkflowTests
{
    private const int OperatorId = 1;
    private const int SupervisorId = 2;
    private static readonly DateTime Now = new(2026, 1, 2, 3, 0, 0, DateTimeKind.Utc);

    private static ProductionReport Draft() => new() { CreatedById = OperatorId };

    private static ProductionReport Submitted()
    {
        var report = Draft();
        report.Submit(OperatorId, Now);
        return report;
    }

    [Fact]
    public void Submitted_report_can_be_approved()
    {
        var report = Submitted();
        report.Approve(SupervisorId, Now);

        Assert.Equal(ReportStatus.Approved, report.Status);
        Assert.Equal(SupervisorId, report.ReviewedById);
    }

    [Fact]
    public void Draft_cannot_be_approved() =>
        Assert.Throws<BusinessRuleException>(() => Draft().Approve(SupervisorId, Now));

    [Fact]
    public void Creator_cannot_review_own_report() =>
        Assert.Throws<ForbiddenException>(() => Submitted().Approve(OperatorId, Now));

    [Fact]
    public void Only_the_creator_can_submit() =>
        Assert.Throws<ForbiddenException>(() => Draft().Submit(99, Now));

    [Fact]
    public void Rejection_needs_a_reason() =>
        Assert.Throws<BusinessRuleException>(() => Submitted().Reject(SupervisorId, " ", Now));

    [Fact]
    public void Rejected_report_can_be_fixed_and_submitted_again()
    {
        var report = Submitted();
        report.Reject(SupervisorId, "Check the water cut", Now);
        report.Submit(OperatorId, Now);

        Assert.Equal(ReportStatus.Submitted, report.Status);
        Assert.Null(report.RejectionReason);
    }

    [Fact]
    public void Approved_report_is_locked()
    {
        var report = Submitted();
        report.Approve(SupervisorId, Now);

        Assert.Throws<BusinessRuleException>(() => report.EnsureCanBeChangedBy(OperatorId));
    }
}
