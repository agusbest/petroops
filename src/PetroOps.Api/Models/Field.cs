namespace PetroOps.Api.Models;

/// <summary>An oil field: a group of wells flowing to one fiscal meter.</summary>
public class Field
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public ICollection<Well> Wells { get; set; } = new List<Well>();
}
