using Dapper;
using MEDC_HR_SCHEDULED_EVALUATION_SYSTEM.Models;

namespace MEDC_HR_SCHEDULED_EVALUATION_SYSTEM.Data;

/// <summary>
/// Interface for Department repository operations
/// </summary>
public interface IDepartmentRepository
{
    Task<IEnumerable<Department>> GetAllAsync();
    Task<Department?> GetByIdAsync(int id);
}

/// <summary>
/// Repository for Department data operations
/// </summary>
public class DepartmentRepository : IDepartmentRepository
{
    private readonly IDatabaseContext _context;

    public DepartmentRepository(IDatabaseContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Department>> GetAllAsync()
    {
        using var connection = _context.CreateConnection();
        const string sql = "SELECT * FROM Departments ORDER BY DepartmentName";
        return await connection.QueryAsync<Department>(sql);
    }

    public async Task<Department?> GetByIdAsync(int id)
    {
        using var connection = _context.CreateConnection();
        const string sql = "SELECT * FROM Departments WHERE DepartmentId = @Id";
        return await connection.QueryFirstOrDefaultAsync<Department>(sql, new { Id = id });
    }
}
