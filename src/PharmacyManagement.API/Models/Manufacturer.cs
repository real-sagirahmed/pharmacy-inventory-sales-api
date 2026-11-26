namespace PharmacyManagement.API.Models;

public class Manufacturer
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Country { get; set; }

    public string? ContactInfo { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    public ICollection<Medicine> Medicines { get; set; } = new List<Medicine>();
}
