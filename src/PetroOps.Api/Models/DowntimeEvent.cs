namespace PetroOps.Api.Models;

public class DowntimeEvent
{
    public int Id { get; set; }
    public int ProductionReportId { get; set; }
    public ProductionReport ProductionReport { get; set; } = null!;
    public DowntimeCategory Category { get; set; }
    public decimal Hours { get; set; }
    public decimal DeferredOilBbl { get; set; }
    public string? Description { get; set; }
}
