using MEDC_HR_SCHEDULED_EVALUATION_SYSTEM.Data;
using MEDC_HR_SCHEDULED_EVALUATION_SYSTEM.Models;

namespace MEDC_HR_SCHEDULED_EVALUATION_SYSTEM.Services;

/// <summary>
/// Interface for employee service operations
/// </summary>
public interface IEmployeeService
{
    Task<IEnumerable<Employee>> GetAllEmployeesAsync();
    Task<IEnumerable<Employee>> GetEmployeesByBranchAsync(string branch);
    Task<Employee?> GetEmployeeByIdAsync(int id);
    Task<IEnumerable<Employee>> GetEmployeesByDepartmentAsync(int departmentId);
    Task<IEnumerable<Employee>> SearchEmployeesAsync(string searchTerm);
    Task<IEnumerable<Department>> GetAllDepartmentsAsync();
    Task<int> CreateEmployeeAsync(Employee employee);
    Task<bool> UpdateEmployeeAsync(Employee employee);
    Task<bool> DeleteEmployeeAsync(int id);
}

/// <summary>
/// Service for employee management operations
/// </summary>
public class EmployeeService : IEmployeeService
{
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IDepartmentRepository _departmentRepository;

    public EmployeeService(IEmployeeRepository employeeRepository, IDepartmentRepository departmentRepository)
    {
        _employeeRepository = employeeRepository;
        _departmentRepository = departmentRepository;
    }

    public async Task<IEnumerable<Employee>> GetAllEmployeesAsync()
    {
        return await _employeeRepository.GetAllAsync();
    }

    public async Task<IEnumerable<Employee>> GetEmployeesByBranchAsync(string branch)
    {
        return await _employeeRepository.GetByBranchAsync(branch);
    }

    public async Task<Employee?> GetEmployeeByIdAsync(int id)
    {
        return await _employeeRepository.GetByIdAsync(id);
    }

    public async Task<IEnumerable<Employee>> GetEmployeesByDepartmentAsync(int departmentId)
    {
        return await _employeeRepository.GetByDepartmentAsync(departmentId);
    }

    public async Task<IEnumerable<Employee>> SearchEmployeesAsync(string searchTerm)
    {
        return await _employeeRepository.SearchAsync(searchTerm);
    }

    public async Task<IEnumerable<Department>> GetAllDepartmentsAsync()
    {
        return await _departmentRepository.GetAllAsync();
    }

    public async Task<int> CreateEmployeeAsync(Employee employee)
    {
        employee.CreatedAt = DateTime.Now;
        return await _employeeRepository.CreateAsync(employee);
    }

    public async Task<bool> UpdateEmployeeAsync(Employee employee)
    {
        employee.UpdatedAt = DateTime.Now;
        return await _employeeRepository.UpdateAsync(employee);
    }

    public async Task<bool> DeleteEmployeeAsync(int id)
    {
        return await _employeeRepository.DeleteAsync(id);
    }
}
