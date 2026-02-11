using Dapper;
using MEDC_HR_SCHEDULED_EVALUATION_SYSTEM.Models;

namespace MEDC_HR_SCHEDULED_EVALUATION_SYSTEM.Data;

/// <summary>
/// Interface for Employee repository operations
/// </summary>
public interface IEmployeeRepository
{
    Task<IEnumerable<Employee>> GetAllAsync();
    Task<IEnumerable<Employee>> GetByBranchAsync(string branch);
    Task<Employee?> GetByIdAsync(int id);
    Task<IEnumerable<Employee>> GetByDepartmentAsync(int departmentId);
    Task<IEnumerable<Employee>> SearchAsync(string searchTerm);
    Task<int> CreateAsync(Employee employee);
    Task<bool> UpdateAsync(Employee employee);
    Task<bool> DeleteAsync(int id);
}

/// <summary>
/// Repository for Employee data operations
/// </summary>
public class EmployeeRepository : IEmployeeRepository
{
    private readonly IDatabaseContext _context;

    public EmployeeRepository(IDatabaseContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Employee>> GetAllAsync()
    {
        using var connection = _context.CreateConnection();
        const string sql = @"
            SELECT e.*, d.*
            FROM Employees e
            LEFT JOIN Departments d ON e.DepartmentId = d.DepartmentId
            ORDER BY e.Branch, e.Area, d.DepartmentName, e.EmployeeName";
        
        var employees = await connection.QueryAsync<Employee, Department, Employee>(
            sql,
            (employee, department) =>
            {
                employee.Department = department;
                return employee;
            },
            splitOn: "DepartmentId");
        
        return employees;
    }

    public async Task<IEnumerable<Employee>> GetByBranchAsync(string branch)
    {
        using var connection = _context.CreateConnection();
        const string sql = @"
            SELECT e.*, d.*
            FROM Employees e
            LEFT JOIN Departments d ON e.DepartmentId = d.DepartmentId
            WHERE e.Branch = @Branch
            ORDER BY e.Area, d.DepartmentName, e.EmployeeName";
        
        var employees = await connection.QueryAsync<Employee, Department, Employee>(
            sql,
            (employee, department) =>
            {
                employee.Department = department;
                return employee;
            },
            new { Branch = branch },
            splitOn: "DepartmentId");
        
        return employees;
    }

    public async Task<Employee?> GetByIdAsync(int id)
    {
        using var connection = _context.CreateConnection();
        const string sql = @"
            SELECT e.*, d.*
            FROM Employees e
            LEFT JOIN Departments d ON e.DepartmentId = d.DepartmentId
            WHERE e.EmployeeId = @Id";
        
        var result = await connection.QueryAsync<Employee, Department, Employee>(
            sql,
            (employee, department) =>
            {
                employee.Department = department;
                return employee;
            },
            new { Id = id },
            splitOn: "DepartmentId");
        
        return result.FirstOrDefault();
    }

    public async Task<IEnumerable<Employee>> GetByDepartmentAsync(int departmentId)
    {
        using var connection = _context.CreateConnection();
        const string sql = @"
            SELECT e.*, d.*
            FROM Employees e
            LEFT JOIN Departments d ON e.DepartmentId = d.DepartmentId
            WHERE e.DepartmentId = @DepartmentId
            ORDER BY e.EmployeeName";
        
        var employees = await connection.QueryAsync<Employee, Department, Employee>(
            sql,
            (employee, department) =>
            {
                employee.Department = department;
                return employee;
            },
            new { DepartmentId = departmentId },
            splitOn: "DepartmentId");
        
        return employees;
    }

    public async Task<IEnumerable<Employee>> SearchAsync(string searchTerm)
    {
        using var connection = _context.CreateConnection();
        const string sql = @"
            SELECT e.*, d.*
            FROM Employees e
            LEFT JOIN Departments d ON e.DepartmentId = d.DepartmentId
            WHERE e.EmployeeName ILIKE @SearchTerm
            ORDER BY e.EmployeeName";
        
        var employees = await connection.QueryAsync<Employee, Department, Employee>(
            sql,
            (employee, department) =>
            {
                employee.Department = department;
                return employee;
            },
            new { SearchTerm = $"%{searchTerm}%" },
            splitOn: "DepartmentId");
        
        return employees;
    }

    public async Task<int> CreateAsync(Employee employee)
    {
        using var connection = _context.CreateConnection();
        const string sql = @"
            INSERT INTO Employees (EmployeeName, DateHired, FirstEvaluationDate, SecondEvaluationDate, DepartmentId, Branch, Area, CreatedAt)
            VALUES (@EmployeeName, @DateHired, @FirstEvaluationDate, @SecondEvaluationDate, @DepartmentId, @Branch, @Area, CURRENT_TIMESTAMP)
            RETURNING EmployeeId";
        return await connection.QuerySingleAsync<int>(sql, employee);
    }

    public async Task<bool> UpdateAsync(Employee employee)
    {
        using var connection = _context.CreateConnection();
        const string sql = @"
            UPDATE Employees 
            SET EmployeeName = @EmployeeName, 
                DateHired = @DateHired, 
                FirstEvaluationDate = @FirstEvaluationDate,
                SecondEvaluationDate = @SecondEvaluationDate,
                DepartmentId = @DepartmentId,
                Branch = @Branch,
                Area = @Area,
                UpdatedAt = CURRENT_TIMESTAMP
            WHERE EmployeeId = @EmployeeId";
        var affected = await connection.ExecuteAsync(sql, employee);
        return affected > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var connection = _context.CreateConnection();
        const string sql = "DELETE FROM Employees WHERE EmployeeId = @Id";
        var affected = await connection.ExecuteAsync(sql, new { Id = id });
        return affected > 0;
    }
}
