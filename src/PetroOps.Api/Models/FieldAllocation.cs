namespace PetroOps.Api.Models;

/// <summary>Fiscal meter volume of a field for one day, shared out over its wells.</summary>
public class FieldAllocation
{
    public int Id { get; set; }
    public int FieldId { get; set; }
    public Field Field { get; set; } = null!;
    public DateOnly ProductionDate { get; set; }
    public decimal MeteredOilBbl { get; set; }
    public decimal TheoreticalOilBbl { get; set; }
    public decimal AllocationFactor { get; set; }
    public int CalculatedById { get; set; }
    public User CalculatedBy { get; set; } = null!;
    public DateTime CalculatedAt { get; set; }
    public ICollection<AllocationLine> Lines { get; set; } = new List<AllocationLine>();
}

public class AllocationLine
{
    public int Id { get; set; }
    public int FieldAllocationId { get; set; }
    public FieldAllocation FieldAllocation { get; set; } = null!;
    public int WellId { get; set; }
    public Well Well { get; set; } = null!;
    public decimal TheoreticalOilBbl { get; set; }
    public decimal AllocatedOilBbl { get; set; }
}
