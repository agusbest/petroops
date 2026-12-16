namespace PetroOps.Api.Models;

public class Well
{
    public int Id { get; set; }
    public int FieldId { get; set; }
    public Field Field { get; set; } = null!;
    public string Code { get; set; } = string.Empty;
    public LiftMethod LiftMethod { get; set; }
    public WellStatus Status { get; set; } = WellStatus.Active;

    /// <summary>First production date. No report is expected before it.</summary>
    public DateOnly OnStreamDate { get; set; }

    /// <summary>Expected oil rate for a full 24-hour day. Basis for deferred production.</summary>
    public decimal PotentialOilBopd { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
