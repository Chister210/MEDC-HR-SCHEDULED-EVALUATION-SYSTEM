using ClosedXML.Excel;
using MEDC_HR_SCHEDULED_EVALUATION_SYSTEM.Models;

namespace MEDC_HR_SCHEDULED_EVALUATION_SYSTEM.Services;

/// <summary>
/// Interface for Excel import/export operations
/// </summary>
public interface IExcelService
{
    /// <summary>
    /// Export employees to an Excel file grouped by department/area
    /// </summary>
    void ExportEmployees(IEnumerable<Employee> employees, IEnumerable<Department> departments, string filePath);

    /// <summary>
    /// Import employees from an Excel file
    /// </summary>
    List<EmployeeImportResult> ImportEmployees(string filePath, IEnumerable<Department> departments);
}

/// <summary>
/// Represents the result of importing a single employee row
/// </summary>
public class EmployeeImportResult
{
    public Employee? Employee { get; set; }
    public int RowNumber { get; set; }
    public bool IsSuccess { get; set; }
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Service for Excel import and export operations using ClosedXML
/// </summary>
public class ExcelService : IExcelService
{
    // Expected column headers for import validation
    private static readonly string[] ExpectedHeaders =
    {
        "Employee Name", "Date Hired", "Department", "Branch", "Area",
        "1st Evaluation Date", "2nd Evaluation Date"
    };

    public void ExportEmployees(IEnumerable<Employee> employees, IEnumerable<Department> departments, string filePath)
    {
        using var workbook = new XLWorkbook();

        var deptLookup = departments.ToDictionary(d => d.DepartmentId, d => d.DepartmentName);
        var employeeList = employees.ToList();

        // ===== Sheet 1: All Employees =====
        var ws = workbook.Worksheets.Add("Employees");

        // Header row
        var headers = new[] { "Employee Name", "Date Hired", "Department", "Branch", "Area",
                              "1st Evaluation Date", "2nd Evaluation Date" };

        for (int i = 0; i < headers.Length; i++)
        {
            var cell = ws.Cell(1, i + 1);
            cell.Value = headers[i];
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#1B5E20");
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }

        // Data rows
        int row = 2;
        foreach (var emp in employeeList.OrderBy(e => e.Branch).ThenBy(e => e.Area).ThenBy(e => e.Department?.DepartmentName).ThenBy(e => e.EmployeeName))
        {
            ws.Cell(row, 1).Value = emp.EmployeeName;
            ws.Cell(row, 2).Value = emp.DateHired.ToString("yyyy-MM-dd");
            ws.Cell(row, 3).Value = emp.Department?.DepartmentName ?? "";
            ws.Cell(row, 4).Value = emp.Branch ?? "ADMIN HQ";
            ws.Cell(row, 5).Value = emp.Area ?? "";
            ws.Cell(row, 6).Value = emp.FirstEvaluationDate?.ToString("yyyy-MM-dd") ?? "";
            ws.Cell(row, 7).Value = emp.SecondEvaluationDate?.ToString("yyyy-MM-dd") ?? "";

            // Alternate row shading
            if (row % 2 == 0)
            {
                for (int c = 1; c <= headers.Length; c++)
                    ws.Cell(row, c).Style.Fill.BackgroundColor = XLColor.FromHtml("#F1F8E9");
            }

            row++;
        }

        // Auto-fit columns
        ws.Columns().AdjustToContents();
        ws.SheetView.FreezeRows(1);

        // ===== Sheet 2: Summary =====
        var summary = workbook.Worksheets.Add("Summary");

        summary.Cell(1, 1).Value = "MEDC HR Evaluation Summary";
        summary.Cell(1, 1).Style.Font.Bold = true;
        summary.Cell(1, 1).Style.Font.FontSize = 14;
        summary.Range(1, 1, 1, 4).Merge();

        summary.Cell(2, 1).Value = $"Generated: {DateTime.Now:MMMM dd, yyyy hh:mm tt}";
        summary.Cell(2, 1).Style.Font.Italic = true;
        summary.Range(2, 1, 2, 4).Merge();

        // Stats
        int statsRow = 4;
        var statHeaders = new[] { "Metric", "ADMIN HQ", "ADMIN BRANCH", "Total" };
        for (int i = 0; i < statHeaders.Length; i++)
        {
            var cell = summary.Cell(statsRow, i + 1);
            cell.Value = statHeaders[i];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#1B5E20");
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }

        var hqEmployees = employeeList.Where(e => e.Branch == "ADMIN HQ").ToList();
        var branchEmployees = employeeList.Where(e => e.Branch == "ADMIN BRANCH").ToList();

        void AddStatRow(int r, string label, Func<List<Employee>, int> selector)
        {
            summary.Cell(r, 1).Value = label;
            summary.Cell(r, 1).Style.Font.Bold = true;
            summary.Cell(r, 2).Value = selector(hqEmployees);
            summary.Cell(r, 3).Value = selector(branchEmployees);
            summary.Cell(r, 4).Value = selector(employeeList);
        }

        AddStatRow(statsRow + 1, "Total Employees", list => list.Count);
        AddStatRow(statsRow + 2, "1st Eval Completed", list => list.Count(e => e.FirstEvaluationDate.HasValue));
        AddStatRow(statsRow + 3, "2nd Eval Completed", list => list.Count(e => e.SecondEvaluationDate.HasValue));
        AddStatRow(statsRow + 4, "Both Evaluations Done", list => list.Count(e => e.FirstEvaluationDate.HasValue && e.SecondEvaluationDate.HasValue));
        AddStatRow(statsRow + 5, "Pending Evaluations", list => list.Count(e => !e.FirstEvaluationDate.HasValue || !e.SecondEvaluationDate.HasValue));

        summary.Columns().AdjustToContents();

        workbook.SaveAs(filePath);
    }

    public List<EmployeeImportResult> ImportEmployees(string filePath, IEnumerable<Department> departments)
    {
        var results = new List<EmployeeImportResult>();
        var deptList = departments.ToList();

        // Build multiple lookup strategies for departments: exact, uppercase, and partial/contains
        var deptExactLookup = deptList.ToDictionary(d => d.DepartmentName.Trim().ToUpperInvariant(), d => d.DepartmentId);

        // Known area names for auto-detecting ADMIN BRANCH employees
        var knownAreas = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Bacolod", "Butuan", "Cagayan", "Cebu", "Dumaguete", "FDC",
            "Gensan", "IloIlo", "Luzon", "Pagadian", "Valencia", "Zamboanga"
        };

        using var workbook = new XLWorkbook(filePath);

        // Process ALL worksheets — each sheet may represent a different branch or department group
        foreach (var ws in workbook.Worksheets)
        {
            var sheetName = ws.Name.Trim();

            // Detect if the sheet name itself indicates a branch
            bool sheetIsBranch = sheetName.Contains("branch", StringComparison.OrdinalIgnoreCase);
            bool sheetIsHQ = sheetName.Contains("hq", StringComparison.OrdinalIgnoreCase) ||
                             sheetName.Contains("headquarters", StringComparison.OrdinalIgnoreCase);

            // Check if sheet name matches a known area → implies ADMIN BRANCH
            bool sheetIsArea = knownAreas.Contains(sheetName);

            // Read headers
            var lastCol = ws.LastColumnUsed()?.ColumnNumber() ?? 0;
            if (lastCol == 0) continue;

            var rawHeaders = new Dictionary<int, string>();
            for (int col = 1; col <= lastCol; col++)
            {
                var text = ws.Row(1).Cell(col).GetString().Trim();
                if (!string.IsNullOrEmpty(text))
                    rawHeaders[col] = text;
            }

            // Flexible column detection
            int? nameCol = FindColumn(rawHeaders, "name", "employee");
            int? dateHiredCol = FindColumn(rawHeaders, "date hired", "hired", "date of hire", "hire date", "start date", "date");
            int? deptCol = FindColumn(rawHeaders, "department", "dept");
            int? branchCol = FindColumn(rawHeaders, "branch");
            int? areaCol = FindColumn(rawHeaders, "area", "location");
            int? firstEvalCol = FindColumn(rawHeaders, "1st eval", "first eval", "1st evaluation", "first evaluation");
            int? secondEvalCol = FindColumn(rawHeaders, "2nd eval", "second eval", "2nd evaluation", "second evaluation");

            if (nameCol == null)
            {
                // If multi-sheet workbook and can't find name column on this sheet, skip it
                if (workbook.Worksheets.Count > 1)
                    continue;

                results.Add(new EmployeeImportResult
                {
                    RowNumber = 0,
                    IsSuccess = false,
                    ErrorMessage = $"Could not find a column for employee name in sheet '{sheetName}'. " +
                                   $"Your headers: [{string.Join(", ", rawHeaders.Values)}]. " +
                                   $"Please include a column with 'Name' or 'Employee Name' in the header."
                });
                return results;
            }

            // Parse data rows
            var lastRow = ws.LastRowUsed()?.RowNumber() ?? 1;

            for (int row = 2; row <= lastRow; row++)
            {
                var result = new EmployeeImportResult { RowNumber = row };

                try
                {
                    var name = GetCellStringByCol(ws, row, nameCol);
                    var dateHiredStr = GetCellStringByCol(ws, row, dateHiredCol);
                    var branchStr = GetCellStringByCol(ws, row, branchCol);
                    var deptName = GetCellStringByCol(ws, row, deptCol);
                    var area = GetCellStringByCol(ws, row, areaCol);
                    var firstEvalStr = GetCellStringByCol(ws, row, firstEvalCol);
                    var secondEvalStr = GetCellStringByCol(ws, row, secondEvalCol);

                    // Skip empty rows
                    if (string.IsNullOrWhiteSpace(name))
                        continue;

                    // Parse date hired
                    DateTime dateHired = DateTime.Today;
                    if (dateHiredCol.HasValue && !string.IsNullOrWhiteSpace(dateHiredStr))
                    {
                        if (!TryParseDate(dateHiredStr, ws, row, dateHiredCol.Value, out dateHired))
                        {
                            result.IsSuccess = false;
                            result.ErrorMessage = $"[Sheet '{sheetName}'] Invalid date: '{dateHiredStr}'.";
                            results.Add(result);
                            continue;
                        }
                    }

                    // Determine branch from multiple signals
                    string branch = ResolveBranch(branchStr, area, sheetName, sheetIsBranch, sheetIsHQ, sheetIsArea, knownAreas);

                    // Resolve area for ADMIN BRANCH
                    string? resolvedArea = null;
                    if (branch == "ADMIN BRANCH")
                    {
                        if (!string.IsNullOrWhiteSpace(area))
                            resolvedArea = area.Trim();
                        else if (sheetIsArea)
                            resolvedArea = sheetName.Trim(); // Sheet name IS the area
                    }

                    // Resolve department using fuzzy matching
                    int? departmentId = ResolveDepartment(deptName, sheetName, branch, deptExactLookup, deptList);

                    // Parse optional evaluation dates
                    DateTime? firstEvalDate = null;
                    DateTime? secondEvalDate = null;

                    if (firstEvalCol.HasValue && !string.IsNullOrWhiteSpace(firstEvalStr))
                    {
                        if (TryParseDate(firstEvalStr, ws, row, firstEvalCol.Value, out var d1))
                            firstEvalDate = d1;
                    }

                    if (secondEvalCol.HasValue && !string.IsNullOrWhiteSpace(secondEvalStr))
                    {
                        if (TryParseDate(secondEvalStr, ws, row, secondEvalCol.Value, out var d2))
                            secondEvalDate = d2;
                    }

                    var formattedName = name.Trim().ToUpperInvariant();

                    result.Employee = new Employee
                    {
                        EmployeeName = formattedName,
                        DateHired = dateHired,
                        Branch = branch,
                        Area = resolvedArea,
                        DepartmentId = departmentId,
                        FirstEvaluationDate = firstEvalDate,
                        SecondEvaluationDate = secondEvalDate
                    };
                    result.IsSuccess = true;
                }
                catch (Exception ex)
                {
                    result.IsSuccess = false;
                    result.ErrorMessage = $"[Sheet '{sheetName}'] Error parsing row: {ex.Message}";
                }

                results.Add(result);
            }
        }

        return results;
    }

    /// <summary>
    /// Determines the branch from multiple signals: explicit branch column, area value, sheet name.
    /// </summary>
    private static string ResolveBranch(string? branchStr, string? area, string sheetName,
        bool sheetIsBranch, bool sheetIsHQ, bool sheetIsArea, HashSet<string> knownAreas)
    {
        // 1. Explicit branch column value
        if (!string.IsNullOrWhiteSpace(branchStr))
        {
            var b = branchStr.Trim().ToUpperInvariant();
            if (b.Contains("BRANCH")) return "ADMIN BRANCH";
            if (b.Contains("HQ") || b.Contains("HEAD")) return "ADMIN HQ";
        }

        // 2. If area column has a known area name → ADMIN BRANCH
        if (!string.IsNullOrWhiteSpace(area) && knownAreas.Contains(area.Trim()))
            return "ADMIN BRANCH";

        // 3. Sheet name indicates branch
        if (sheetIsBranch || sheetIsArea) return "ADMIN BRANCH";
        if (sheetIsHQ) return "ADMIN HQ";

        // 4. Default
        return "ADMIN HQ";
    }

    /// <summary>
    /// Resolves department ID using fuzzy matching: exact, contains, starts-with, or sheet name as department.
    /// </summary>
    private static int? ResolveDepartment(string? deptName, string sheetName, string branch,
        Dictionary<string, int> exactLookup, List<Department> allDepts)
    {
        // Try from the department column first
        var nameToMatch = deptName?.Trim();

        // If no dept column value, try using the sheet name as department (common pattern: each sheet = a department)
        if (string.IsNullOrWhiteSpace(nameToMatch) && branch == "ADMIN HQ")
            nameToMatch = sheetName.Trim();

        if (string.IsNullOrWhiteSpace(nameToMatch))
            return null;

        var upper = nameToMatch.ToUpperInvariant();

        // 1. Exact match
        if (exactLookup.TryGetValue(upper, out var exactId))
            return exactId;

        // 2. Contains match (dept name contains search term or search term contains dept name)
        foreach (var dept in allDepts)
        {
            var deptUpper = dept.DepartmentName.Trim().ToUpperInvariant();
            if (deptUpper.Contains(upper) || upper.Contains(deptUpper))
                return dept.DepartmentId;
        }

        // 3. Starts-with match
        foreach (var dept in allDepts)
        {
            var deptUpper = dept.DepartmentName.Trim().ToUpperInvariant();
            if (deptUpper.StartsWith(upper) || upper.StartsWith(deptUpper))
                return dept.DepartmentId;
        }

        return null;
    }

    /// <summary>
    /// Find a column number by matching the header text against multiple keywords (case-insensitive, partial match).
    /// Returns the first matching column, or null if no match found.
    /// </summary>
    private static int? FindColumn(Dictionary<int, string> headers, params string[] keywords)
    {
        foreach (var keyword in keywords)
        {
            foreach (var (col, headerText) in headers)
            {
                if (headerText.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                    return col;
            }
        }
        return null;
    }

    private static string GetCellStringByCol(IXLWorksheet ws, int row, int? col)
    {
        if (!col.HasValue) return string.Empty;
        return ws.Cell(row, col.Value).GetString().Trim();
    }

    private static bool TryParseDate(string dateStr, IXLWorksheet ws, int row, int col, out DateTime result)
    {
        result = default;

        // First try the cell's native DateTime value (Excel stores dates as numbers)
        if (col > 0)
        {
            try
            {
                var cell = ws.Cell(row, col);
                if (cell.DataType == XLDataType.DateTime)
                {
                    result = cell.GetDateTime();
                    return true;
                }
                if (cell.DataType == XLDataType.Number)
                {
                    result = DateTime.FromOADate(cell.GetDouble());
                    return true;
                }
            }
            catch { /* fall through to string parsing */ }
        }

        // String-based parsing
        if (string.IsNullOrWhiteSpace(dateStr))
            return false;

        // Try multiple formats
        string[] formats = { "yyyy-MM-dd", "MM/dd/yyyy", "M/d/yyyy", "dd/MM/yyyy",
                             "MMM d, yyyy", "MMMM d, yyyy", "yyyy/MM/dd" };

        return DateTime.TryParseExact(dateStr, formats,
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out result)
            || DateTime.TryParse(dateStr, out result);
    }
}
