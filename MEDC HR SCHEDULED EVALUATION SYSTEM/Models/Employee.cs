namespace MEDC_HR_SCHEDULED_EVALUATION_SYSTEM.Models;

/// <summary>
/// Represents an employee in the MEDC HR system
/// </summary>
public class Employee
{
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public DateTime DateHired { get; set; }
    public DateTime? FirstEvaluationDate { get; set; }
    public DateTime? SecondEvaluationDate { get; set; }
    public int? DepartmentId { get; set; } // Nullable for ADMIN BRANCH employees
    public string Branch { get; set; } = "ADMIN HQ"; // ADMIN HQ or ADMIN BRANCH
    public string? Area { get; set; } // For ADMIN BRANCH: Bacolod, Butuan, Cagayan, Cebu, Dumaguete, FDC
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    // Navigation Property
    public Department? Department { get; set; }
}
