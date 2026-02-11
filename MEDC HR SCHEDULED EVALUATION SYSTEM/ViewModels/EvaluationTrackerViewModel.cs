using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MEDC_HR_SCHEDULED_EVALUATION_SYSTEM.Models;
using MEDC_HR_SCHEDULED_EVALUATION_SYSTEM.Services;
using Microsoft.Win32;
using System.Collections.ObjectModel;

namespace MEDC_HR_SCHEDULED_EVALUATION_SYSTEM.ViewModels;

/// <summary>
/// Represents a department section with its employees
/// </summary>
public class DepartmentSection
{
    public string DepartmentName { get; set; } = string.Empty;
    public ObservableCollection<EmployeeDisplay> Employees { get; set; } = new();
}

/// <summary>
/// Display model for overdue evaluation reminder items
/// </summary>
public class OverdueItem
{
    public string EmployeeName { get; set; } = string.Empty;
    public string EvalType { get; set; } = string.Empty;
    public string OverdueText { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public bool IsDueToday { get; set; }
}

/// <summary>
/// Display model for employee with evaluation status
/// </summary>
public partial class EmployeeDisplay : ObservableObject
{
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public int? DepartmentId { get; set; }
    public DateTime DateHired { get; set; }
    public DateTime? FirstEvaluationDate { get; set; }
    public DateTime? SecondEvaluationDate { get; set; }
    public string Branch { get; set; } = "ADMIN HQ";
    public string? Area { get; set; }
    
    // Due dates: 1st eval = 2 months after hire, 2nd eval = 5 months after hire
    public DateTime FirstEvalDueDate => DateHired.AddMonths(2);
    public DateTime SecondEvalDueDate => DateHired.AddMonths(5);
    
    // Completion status
    public bool IsFirstEvalCompleted => FirstEvaluationDate.HasValue;
    public bool IsSecondEvalCompleted => SecondEvaluationDate.HasValue;
    
    // Display text for completed evaluations with checkmark
    public string FirstEvalCompletedDisplay => FirstEvaluationDate.HasValue 
        ? $"✓ {FirstEvaluationDate.Value:MMM d, yyyy}" : "";
    public string SecondEvalCompletedDisplay => SecondEvaluationDate.HasValue 
        ? $"✓ {SecondEvaluationDate.Value:MMM d, yyyy}" : "";
    
    // Can mark done - show button when applicable
    public bool CanMarkDone => !IsFirstEvalCompleted || (IsFirstEvalCompleted && !IsSecondEvalCompleted);
    
    // Status text and color for current evaluation status
    public string StatusText
    {
        get
        {
            // If both completed, show completed
            if (IsFirstEvalCompleted && IsSecondEvalCompleted)
                return "All Evaluations Complete";
            
            // If 1st not completed, show 1st eval status
            if (!IsFirstEvalCompleted)
            {
                var daysUntil = (FirstEvalDueDate - DateTime.Today).Days;
                if (daysUntil < 0)
                    return $"1st Eval: DUE NOW ({Math.Abs(daysUntil)} days overdue)";
                if (daysUntil == 0)
                    return "1st Eval: DUE TODAY";
                return $"1st Eval: Due in {daysUntil} days";
            }
            
            // 1st completed, show 2nd eval status
            var days2 = (SecondEvalDueDate - DateTime.Today).Days;
            if (days2 < 0)
                return $"2nd Eval: DUE NOW ({Math.Abs(days2)} days overdue)";
            if (days2 == 0)
                return "2nd Eval: DUE TODAY";
            return $"2nd Eval: Due in {days2} days";
        }
    }
    
    public string StatusColor
    {
        get
        {
            if (IsFirstEvalCompleted && IsSecondEvalCompleted)
                return "#1B5E20"; // Dark Green - all complete
            
            DateTime dueDate = !IsFirstEvalCompleted ? FirstEvalDueDate : SecondEvalDueDate;
            var daysUntil = (dueDate - DateTime.Today).Days;
            
            if (daysUntil <= 0)
                return "#F44336"; // Red - overdue or due today
            if (daysUntil <= 14)
                return "#FF9800"; // Orange - upcoming
            return "#1B5E20"; // Dark Green - not due yet
        }
    }

    /// <summary>
    /// Priority rank for sorting: 0 = overdue, 1 = due today, 2 = upcoming (≤14 days), 3 = future, 4 = all complete
    /// </summary>
    public int UrgencyRank
    {
        get
        {
            if (IsFirstEvalCompleted && IsSecondEvalCompleted)
                return 4; // Completed - lowest priority

            DateTime dueDate = !IsFirstEvalCompleted ? FirstEvalDueDate : SecondEvalDueDate;
            var daysUntil = (dueDate - DateTime.Today).Days;

            if (daysUntil < 0) return 0;  // Overdue
            if (daysUntil == 0) return 1; // Due today
            if (daysUntil <= 14) return 2; // Upcoming
            return 3; // Future
        }
    }

    /// <summary>
    /// The next evaluation due date used for secondary sorting within the same urgency rank.
    /// </summary>
    public DateTime NextDueDate =>
        (IsFirstEvalCompleted && IsSecondEvalCompleted) ? DateTime.MaxValue
        : !IsFirstEvalCompleted ? FirstEvalDueDate
        : SecondEvalDueDate;

    public static EmployeeDisplay FromEmployee(Employee emp)
    {
        return new EmployeeDisplay
        {
            EmployeeId = emp.EmployeeId,
            EmployeeName = emp.EmployeeName,
            DepartmentName = emp.Department?.DepartmentName ?? "",
            DepartmentId = emp.DepartmentId,
            DateHired = emp.DateHired,
            FirstEvaluationDate = emp.FirstEvaluationDate,
            SecondEvaluationDate = emp.SecondEvaluationDate,
            Branch = emp.Branch ?? "ADMIN HQ",
            Area = emp.Area
        };
    }
}

/// <summary>
/// ViewModel for the Evaluation Tracker
/// </summary>
public partial class EvaluationTrackerViewModel : ViewModelBase
{
    private readonly IEmployeeService _employeeService;
    private readonly IToastNotificationService _toastService;
    private readonly IExcelService _excelService;

    // All employees from both branches (for universal search)
    private List<EmployeeDisplay> _allBranchEmployees = new();

    [ObservableProperty]
    private ObservableCollection<EmployeeDisplay> _allEmployees = new();

    [ObservableProperty]
    private bool _isSearchingAcrossBranches;

    [ObservableProperty]
    private ObservableCollection<DepartmentSection> _departmentSections = new();

    [ObservableProperty]
    private ObservableCollection<Department> _departments = new();

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private string _selectedFilter = "All";

    // Branch selection
    [ObservableProperty]
    private string _selectedBranch = "ADMIN HQ";

    [ObservableProperty]
    private bool _isAdminHQSelected = true;

    [ObservableProperty]
    private bool _isAdminBranchSelected = false;

    // Add dialog properties
    [ObservableProperty]
    private string _newLastName = string.Empty;

    [ObservableProperty]
    private string _newFirstName = string.Empty;

    [ObservableProperty]
    private string _newMiddleInitial = string.Empty;

    [ObservableProperty]
    private Department? _selectedDepartment;

    [ObservableProperty]
    private string? _newEmployeeArea;

    [ObservableProperty]
    private bool _isAddToHQ = true;

    [ObservableProperty]
    private bool _isAddToBranch = false;

    [ObservableProperty]
    private DateTime _newHireDate = DateTime.Today;

    [ObservableProperty]
    private bool _isAddDialogOpen;

    [ObservableProperty]
    private bool _isEditDialogOpen;

    [ObservableProperty]
    private EmployeeDisplay? _selectedEmployee;

    [ObservableProperty]
    private bool _isConfirmDialogOpen;

    [ObservableProperty]
    private EmployeeDisplay? _employeeToMarkDone;

    [ObservableProperty]
    private string _confirmDialogMessage = string.Empty;

    [ObservableProperty]
    private bool _isMarkingFirstEval;

    [ObservableProperty]
    private bool _isDeleteDialogOpen;

    [ObservableProperty]
    private EmployeeDisplay? _employeeToDelete;

    [ObservableProperty]
    private bool _isAlertDialogOpen;

    [ObservableProperty]
    private string _alertMessage = string.Empty;

    [ObservableProperty]
    private bool _isReminderDialogOpen;

    [ObservableProperty]
    private ObservableCollection<OverdueItem> _overdueItems = new();

    [ObservableProperty]
    private int _overdueCount;

    public string CurrentDateDisplay => DateTime.Today.ToString("dddd, MMMM dd, yyyy");

    public ObservableCollection<string> FilterOptions { get; } = new()
    {
        "All",
        "Due Now",
        "Upcoming",
        "Completed"
    };

    // Areas for ADMIN BRANCH
    public ObservableCollection<string> AreaOptions { get; } = new()
    {
        "Bacolod", "Butuan", "Cagayan", "Cebu", "Dumaguete", "FDC",
        "Gensan", "IloIlo", "Luzon", "Pagadian", "Valencia", "Zamboanga"
    };

    public EvaluationTrackerViewModel(IEmployeeService employeeService, IToastNotificationService toastNotificationService, IExcelService excelService)
    {
        _employeeService = employeeService;
        _toastService = toastNotificationService;
        _excelService = excelService;
    }

    [RelayCommand]
    private async Task SelectAdminHQAsync()
    {
        SelectedBranch = "ADMIN HQ";
        IsAdminHQSelected = true;
        IsAdminBranchSelected = false;
        await LoadDataAsync();
    }

    [RelayCommand]
    private async Task SelectAdminBranchAsync()
    {
        SelectedBranch = "ADMIN BRANCH";
        IsAdminHQSelected = false;
        IsAdminBranchSelected = true;
        await LoadDataAsync();
    }

    public override async Task InitializeAsync()
    {
        await LoadDataAsync();
        await CheckOverdueEmployeesAsync();
    }

    private async Task CheckOverdueEmployeesAsync()
    {
        try
        {
            var allEmployees = await _employeeService.GetAllEmployeesAsync();
            var items = new List<OverdueItem>();

            foreach (var emp in allEmployees)
            {
                var display = EmployeeDisplay.FromEmployee(emp);

                // Skip fully completed
                if (display.IsFirstEvalCompleted && display.IsSecondEvalCompleted)
                    continue;

                DateTime dueDate = !display.IsFirstEvalCompleted ? display.FirstEvalDueDate : display.SecondEvalDueDate;
                var daysOverdue = (DateTime.Today - dueDate).Days;

                if (daysOverdue >= 0)
                {
                    var evalType = !display.IsFirstEvalCompleted ? "1st Evaluation" : "2nd Evaluation";
                    var branch = emp.Branch ?? "ADMIN HQ";
                    var location = branch == "ADMIN BRANCH" ? (emp.Area ?? "Unknown Area") : (emp.Department?.DepartmentName ?? "Unknown Dept");

                    items.Add(new OverdueItem
                    {
                        EmployeeName = emp.EmployeeName,
                        EvalType = evalType,
                        OverdueText = daysOverdue == 0 ? "DUE TODAY" : $"{daysOverdue} day(s) overdue",
                        Location = location,
                        IsDueToday = daysOverdue == 0
                    });
                }
            }

            if (items.Count > 0)
            {
                // Sort: due today first, then most overdue
                var sorted = items.OrderBy(i => i.IsDueToday ? 1 : 0).ThenByDescending(i => i.OverdueText).ToList();
                OverdueItems = new ObservableCollection<OverdueItem>(sorted);
                OverdueCount = items.Count;
                IsReminderDialogOpen = true;
            }
        }
        catch
        {
            // Silently fail — don't block app startup for reminder
        }
    }

    [RelayCommand]
    private void CloseReminderDialog()
    {
        IsReminderDialogOpen = false;
    }

    private async Task LoadDataAsync()
    {
        try
        {
            IsLoading = true;
            
            var departments = await _employeeService.GetAllDepartmentsAsync();
            Departments = new ObservableCollection<Department>(departments);
            
            // Load ALL employees from both branches (for universal search)
            var allEmployees = await _employeeService.GetAllEmployeesAsync();
            _allBranchEmployees = allEmployees.Select(EmployeeDisplay.FromEmployee).ToList();

            // Set current branch employees
            AllEmployees = new ObservableCollection<EmployeeDisplay>(
                _allBranchEmployees.Where(e => e.Branch == SelectedBranch));
            
            ApplyFilter();
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error loading data: {ex.Message}";
            HasError = true;
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void OpenAddDialog()
    {
        NewLastName = string.Empty;
        NewFirstName = string.Empty;
        NewMiddleInitial = string.Empty;
        SelectedDepartment = null;
        NewHireDate = DateTime.Today;
        NewEmployeeArea = null;
        // Default to current view's selection
        IsAddToHQ = IsAdminHQSelected;
        IsAddToBranch = IsAdminBranchSelected;
        IsAddDialogOpen = true;
    }

    [RelayCommand]
    private void CloseAddDialog()
    {
        IsAddDialogOpen = false;
    }

    [RelayCommand]
    private void CloseAlertDialog()
    {
        IsAlertDialogOpen = false;
    }

    private void ShowAlert(string message)
    {
        AlertMessage = message;
        IsAlertDialogOpen = true;
    }

    [RelayCommand]
    private async Task AddEmployeeAsync()
    {
        if (string.IsNullOrWhiteSpace(NewLastName))
        {
            ShowAlert("Please enter the last name.");
            return;
        }

        if (string.IsNullOrWhiteSpace(NewFirstName))
        {
            ShowAlert("Please enter the first name.");
            return;
        }

        // For HQ, require department. For Branch, require area.
        if (IsAddToHQ && SelectedDepartment == null)
        {
            ShowAlert("Please select a department.");
            return;
        }

        if (IsAddToBranch && string.IsNullOrWhiteSpace(NewEmployeeArea))
        {
            ShowAlert("Please select an area.");
            return;
        }

        // Format: LASTNAME, FIRSTNAME MI.
        var lastName = NewLastName.Trim().ToUpper();
        var firstName = NewFirstName.Trim().ToUpper();
        var mi = NewMiddleInitial.Trim().ToUpper();

        string formattedName;
        if (!string.IsNullOrEmpty(mi))
        {
            // Take only the first character as middle initial
            var initial = mi[0] + ".";
            formattedName = $"{lastName}, {firstName} {initial}";
        }
        else
        {
            formattedName = $"{lastName}, {firstName}";
        }

        // Check for duplicate employee name across all branches
        var duplicate = _allBranchEmployees.FirstOrDefault(e =>
            e.EmployeeName.Equals(formattedName, StringComparison.OrdinalIgnoreCase));
        if (duplicate != null)
        {
            var location = string.IsNullOrEmpty(duplicate.Area)
                ? duplicate.DepartmentName
                : duplicate.Area;
            ShowAlert($"Employee '{formattedName}' already exists in {duplicate.Branch ?? "ADMIN HQ"} — {location}.");
            return;
        }

        try
        {
            var branchToUse = IsAddToHQ ? "ADMIN HQ" : "ADMIN BRANCH";
            var employee = new Employee
            {
                EmployeeName = formattedName,
                DepartmentId = IsAddToHQ ? SelectedDepartment?.DepartmentId : null,
                DateHired = NewHireDate,
                Branch = branchToUse,
                Area = IsAddToBranch ? NewEmployeeArea : null
            };

            await _employeeService.CreateEmployeeAsync(employee);

            // Schedule toast notifications for evaluation reminders
            _toastService.ScheduleEvaluationReminders(employee);

            await LoadDataAsync();
            IsAddDialogOpen = false;
            NewEmployeeArea = null;
            StatusMessage = $"Employee '{formattedName}' added successfully!";
        }
        catch (Exception ex)
        {
            ShowAlert($"Error adding employee: {ex.Message}");
        }
    }

    [RelayCommand]
    private void MarkEvaluationDone(EmployeeDisplay? employee)
    {
        if (employee == null) return;
        EmployeeToMarkDone = employee;
        
        // Determine which evaluation to mark
        if (!employee.IsFirstEvalCompleted)
        {
            IsMarkingFirstEval = true;
            ConfirmDialogMessage = $"Mark 1st evaluation as completed for '{employee.EmployeeName}'?";
        }
        else
        {
            IsMarkingFirstEval = false;
            ConfirmDialogMessage = $"Mark 2nd evaluation as completed for '{employee.EmployeeName}'?";
        }
        IsConfirmDialogOpen = true;
    }

    [RelayCommand]
    private void MarkFirstEvaluation(EmployeeDisplay? employee)
    {
        if (employee == null) return;
        EmployeeToMarkDone = employee;
        IsMarkingFirstEval = true;
        ConfirmDialogMessage = $"Mark 1st evaluation as completed for '{employee.EmployeeName}'?";
        IsConfirmDialogOpen = true;
    }

    [RelayCommand]
    private void MarkSecondEvaluation(EmployeeDisplay? employee)
    {
        if (employee == null) return;
        EmployeeToMarkDone = employee;
        IsMarkingFirstEval = false;
        ConfirmDialogMessage = $"Mark 2nd evaluation as completed for '{employee.EmployeeName}'?";
        IsConfirmDialogOpen = true;
    }

    [RelayCommand]
    private async Task ConfirmMarkAsDoneAsync()
    {
        if (EmployeeToMarkDone == null) return;

        try
        {
            var emp = await _employeeService.GetEmployeeByIdAsync(EmployeeToMarkDone.EmployeeId);
            if (emp == null) return;

            if (IsMarkingFirstEval)
            {
                emp.FirstEvaluationDate = EmployeeToMarkDone.FirstEvalDueDate;
            }
            else
            {
                emp.SecondEvaluationDate = EmployeeToMarkDone.SecondEvalDueDate;
            }

            await _employeeService.UpdateEmployeeAsync(emp);

            // Reschedule notifications — remove old ones and schedule remaining
            _toastService.RemoveScheduledNotifications(emp.EmployeeId);
            _toastService.ScheduleEvaluationReminders(emp);

            await LoadDataAsync();
            
            StatusMessage = $"Evaluation marked as completed for '{EmployeeToMarkDone.EmployeeName}'!";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error: {ex.Message}";
            HasError = true;
        }
        finally
        {
            IsConfirmDialogOpen = false;
            EmployeeToMarkDone = null;
        }
    }

    [RelayCommand]
    private void CancelMarkAsDone()
    {
        IsConfirmDialogOpen = false;
        EmployeeToMarkDone = null;
    }

    [RelayCommand]
    private void DeleteEmployee(EmployeeDisplay? employee)
    {
        if (employee == null) return;
        EmployeeToDelete = employee;
        IsDeleteDialogOpen = true;
    }

    [RelayCommand]
    private async Task ConfirmDeleteEmployeeAsync()
    {
        if (EmployeeToDelete == null) return;

        try
        {
            var name = EmployeeToDelete.EmployeeName;
            var empId = EmployeeToDelete.EmployeeId;
            await _employeeService.DeleteEmployeeAsync(empId);

            // Remove any scheduled notifications for deleted employee
            _toastService.RemoveScheduledNotifications(empId);

            await LoadDataAsync();
            StatusMessage = $"'{name}' has been removed.";
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error: {ex.Message}";
            HasError = true;
        }
        finally
        {
            IsDeleteDialogOpen = false;
            EmployeeToDelete = null;
        }
    }

    [RelayCommand]
    private void CancelDeleteEmployee()
    {
        IsDeleteDialogOpen = false;
        EmployeeToDelete = null;
    }

    [RelayCommand]
    private void ViewDetails(EmployeeDisplay? employee)
    {
        SelectedEmployee = employee;
        IsEditDialogOpen = true;
    }

    [RelayCommand]
    private void CloseDetailsDialog()
    {
        IsEditDialogOpen = false;
        SelectedEmployee = null;
    }

    [RelayCommand]
    private async Task RefreshDataAsync()
    {
        await LoadDataAsync();
    }

    partial void OnSearchTextChanged(string value)
    {
        ApplyFilter();
    }

    partial void OnSelectedFilterChanged(string value)
    {
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        var isSearching = !string.IsNullOrWhiteSpace(SearchText);

        // When searching, search across ALL branches; otherwise show current branch only
        IEnumerable<EmployeeDisplay> filtered;
        if (isSearching)
        {
            var search = SearchText.ToLower();
            filtered = _allBranchEmployees.Where(e =>
                e.EmployeeName.ToLower().Contains(search) ||
                e.DepartmentName.ToLower().Contains(search) ||
                (e.Area ?? "").ToLower().Contains(search) ||
                (e.Branch ?? "").ToLower().Contains(search));
        }
        else
        {
            filtered = AllEmployees.AsEnumerable();
        }

        IsSearchingAcrossBranches = isSearching;

        // Apply status filter
        filtered = SelectedFilter switch
        {
            "Due Now" => filtered.Where(e => 
                (!e.FirstEvaluationDate.HasValue && (e.FirstEvalDueDate - DateTime.Today).Days <= 0) ||
                (e.FirstEvaluationDate.HasValue && !e.SecondEvaluationDate.HasValue && (e.SecondEvalDueDate - DateTime.Today).Days <= 0)),
            "Upcoming" => filtered.Where(e => 
                (!e.FirstEvaluationDate.HasValue && (e.FirstEvalDueDate - DateTime.Today).Days is > 0 and <= 7) ||
                (e.FirstEvaluationDate.HasValue && !e.SecondEvaluationDate.HasValue && (e.SecondEvalDueDate - DateTime.Today).Days is > 0 and <= 7)),
            "Completed" => filtered.Where(e => e.FirstEvaluationDate.HasValue && e.SecondEvaluationDate.HasValue),
            _ => filtered
        };

        // Grouping logic
        IEnumerable<DepartmentSection> grouped;

        if (isSearching)
        {
            // Universal search: group by "Branch > Department/Area"
            grouped = filtered
                .GroupBy(e =>
                {
                    var branch = e.Branch ?? "ADMIN HQ";
                    var location = branch == "ADMIN BRANCH"
                        ? (e.Area ?? "Unknown Area")
                        : (string.IsNullOrEmpty(e.DepartmentName) ? "Unknown Dept" : e.DepartmentName);
                    return $"{branch} ► {location}";
                })
                .Select(g => new DepartmentSection
                {
                    DepartmentName = g.Key,
                    Employees = new ObservableCollection<EmployeeDisplay>(
                        g.OrderBy(e => e.UrgencyRank)
                         .ThenBy(e => e.NextDueDate)
                         .ThenBy(e => e.EmployeeName))
                })
                .OrderBy(d => d.Employees.Min(e => e.UrgencyRank))
                .ThenBy(d => d.Employees.Min(e => e.NextDueDate))
                .ThenBy(d => d.DepartmentName);
        }
        else if (SelectedBranch == "ADMIN BRANCH")
        {
            // For ADMIN BRANCH, group by Area
            grouped = filtered
                .GroupBy(e => e.Area ?? "Unknown Area")
                .Select(g => new DepartmentSection
                {
                    DepartmentName = g.Key,
                    Employees = new ObservableCollection<EmployeeDisplay>(
                        g.OrderBy(e => e.UrgencyRank)
                         .ThenBy(e => e.NextDueDate)
                         .ThenBy(e => e.EmployeeName))
                })
                .OrderBy(d => d.Employees.Min(e => e.UrgencyRank))
                .ThenBy(d => d.Employees.Min(e => e.NextDueDate))
                .ThenBy(d => d.DepartmentName);
        }
        else
        {
            // For ADMIN HQ, group by Department
            grouped = filtered
                .GroupBy(e => e.DepartmentName)
                .Select(g => new DepartmentSection
                {
                    DepartmentName = g.Key,
                    Employees = new ObservableCollection<EmployeeDisplay>(
                        g.OrderBy(e => e.UrgencyRank)
                         .ThenBy(e => e.NextDueDate)
                         .ThenBy(e => e.EmployeeName))
                })
                .OrderBy(d => d.Employees.Min(e => e.UrgencyRank))
                .ThenBy(d => d.Employees.Min(e => e.NextDueDate))
                .ThenBy(d => d.DepartmentName);
        }

        DepartmentSections = new ObservableCollection<DepartmentSection>(grouped);
    }

    [RelayCommand]
    private async Task ExportToExcelAsync()
    {
        try
        {
            var saveDialog = new SaveFileDialog
            {
                Title = "Export Employees to Excel",
                Filter = "Excel Files (*.xlsx)|*.xlsx",
                FileName = $"MEDC_Employees_{DateTime.Now:yyyyMMdd}",
                DefaultExt = ".xlsx"
            };

            if (saveDialog.ShowDialog() != true)
                return;

            IsLoading = true;

            var employees = await _employeeService.GetAllEmployeesAsync();
            var departments = await _employeeService.GetAllDepartmentsAsync();

            _excelService.ExportEmployees(employees, departments, saveDialog.FileName);

            StatusMessage = $"Successfully exported {employees.Count()} employees to Excel!";

            // Open the file location in explorer
            var dir = System.IO.Path.GetDirectoryName(saveDialog.FileName);
            if (dir != null)
                System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{saveDialog.FileName}\"");
        }
        catch (Exception ex)
        {
            ShowAlert($"Error exporting to Excel: {ex.Message}");
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void CloseImportResultDialog()
    {
        // Kept for backward compatibility
    }
}
