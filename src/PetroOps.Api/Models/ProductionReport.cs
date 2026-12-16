using PetroOps.Api.Common;

namespace PetroOps.Api.Models;

/// <summary>Daily production of one well. Status changes only through the methods below.</summary>
public class ProductionReport
{
    public int Id { get; set; }
    public int WellId { get; set; }
    public Well Well { get; set; } = null!;
    public DateOnly ReportDate { get; set; }

    // Measured input
    public decimal HoursOnline { get; set; }
    public decimal GrossLiquidBbl { get; set; }
    public decimal WaterCutPercent { get; set; }
    public decimal GasMscf { get; set; }
    public decimal? TubingPressurePsi { get; set; }
    public string? Remarks { get; set; }

    // Calculated on save and stored, so later master-data changes do not rewrite history
    public decimal OilBbl { get; set; }
    public decimal WaterBbl { get; set; }
    public decimal DeferredOilBbl { get; set; }

    // Workflow
    public ReportStatus Status { get; private set; } = ReportStatus.Draft;
    public string? RejectionReason { get; private set; }
    public int CreatedById { get; set; }
    public User CreatedBy { get; set; } = null!;
    public DateTime? SubmittedAt { get; private set; }
    public int? ReviewedById { get; private set; }
    public User? ReviewedBy { get; private set; }
    public DateTime? ReviewedAt { get; private set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Optimistic concurrency token, mapped to PostgreSQL's xmin.</summary>
    public uint Version { get; set; }

    public ICollection<DowntimeEvent> DowntimeEvents { get; set; } = new List<DowntimeEvent>();

    public bool IsEditable => Status is ReportStatus.Draft or ReportStatus.Rejected;

    public void EnsureCanBeChangedBy(int userId)
    {
        if (CreatedById != userId)
            throw new ForbiddenException("Only the operator who created this report can change it.");

        if (!IsEditable)
            throw new BusinessRuleException($"A report with status {Status} can no longer be changed.");
    }

    public void Submit(int userId, DateTime now)
    {
        EnsureCanBeChangedBy(userId);

        Status = ReportStatus.Submitted;
        SubmittedAt = now;
        RejectionReason = null;
        ReviewedById = null;
        ReviewedAt = null;
        UpdatedAt = now;
    }

    public void Approve(int reviewerId, DateTime now)
    {
        EnsureCanBeReviewedBy(reviewerId);

        Status = ReportStatus.Approved;
        SetReviewed(reviewerId, now);
    }

    public void Reject(int reviewerId, string reason, DateTime now)
    {
        EnsureCanBeReviewedBy(reviewerId);

        if (string.IsNullOrWhiteSpace(reason))
            throw new BusinessRuleException("A rejection reason is required.");

        Status = ReportStatus.Rejected;
        RejectionReason = reason.Trim();
        SetReviewed(reviewerId, now);
    }

    private void EnsureCanBeReviewedBy(int reviewerId)
    {
        if (Status != ReportStatus.Submitted)
            throw new BusinessRuleException("Only a submitted report can be reviewed.");

        // Segregation of duties still holds if a user's role changes later
        if (CreatedById == reviewerId)
            throw new ForbiddenException("You cannot review your own report.");
    }

    private void SetReviewed(int reviewerId, DateTime now)
    {
        ReviewedById = reviewerId;
        ReviewedAt = now;
        UpdatedAt = now;
    }
}
