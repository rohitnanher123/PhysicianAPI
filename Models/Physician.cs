
namespace PhysicianAPI.Models;

public class Physician
{
    public int Id { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Specialty { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public int YearsOfExperience { get; set; }

    public DateTime CreatedAt { get; set; }
}
