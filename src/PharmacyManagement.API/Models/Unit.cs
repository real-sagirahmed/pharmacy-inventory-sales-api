namespace PharmacyManagement.API.Models;

public class Unit
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Abbreviation { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    public ICollection<Medicine> Medicines { get; set; } = new List<Medicine>();
}
