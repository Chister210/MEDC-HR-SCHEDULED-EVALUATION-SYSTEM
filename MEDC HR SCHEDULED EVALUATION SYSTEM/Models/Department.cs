namespace MEDC_HR_SCHEDULED_EVALUATION_SYSTEM.Models;

/// <summary>
/// Represents a department in the organization
/// </summary>
public class Department
{
    public int DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
