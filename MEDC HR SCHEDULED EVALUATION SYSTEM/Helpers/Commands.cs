using System.Windows;
using System.Windows.Input;

namespace MEDC_HR_SCHEDULED_EVALUATION_SYSTEM.Helpers;

/// <summary>
/// Relay command implementation for MVVM pattern
/// </summary>
public class RelayCommand : ICommand
{
    private readonly Action<object?> _execute;
    private readonly Func<object?, bool>? _canExecute;

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
        _canExecute = canExecute;
    }

    public bool CanExecute(object? parameter)
    {
        return _canExecute?.Invoke(parameter) ?? true;
    }

    public void Execute(object? parameter)
    {
        _execute(parameter);
    }

    public void RaiseCanExecuteChanged()
    {
        CommandManager.InvalidateRequerySuggested();
    }
}

/// <summary>
/// Async relay command implementation
/// </summary>
public class AsyncRelayCommand : ICommand
{
    private readonly Func<object?, Task> _execute;
    private readonly Func<object?, bool>? _canExecute;
    private bool _isExecuting;

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public AsyncRelayCommand(Func<object?, Task> execute, Func<object?, bool>? canExecute = null)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
        _canExecute = canExecute;
    }

    public bool CanExecute(object? parameter)
    {
        return !_isExecuting && (_canExecute?.Invoke(parameter) ?? true);
    }

    public async void Execute(object? parameter)
    {
        if (!CanExecute(parameter))
            return;

        try
        {
            _isExecuting = true;
            RaiseCanExecuteChanged();
            await _execute(parameter);
        }
        finally
        {
            _isExecuting = false;
            RaiseCanExecuteChanged();
        }
    }

    public void RaiseCanExecuteChanged()
    {
        CommandManager.InvalidateRequerySuggested();
    }
}

/// <summary>
/// Extension methods for common operations
/// </summary>
public static class Extensions
{
    /// <summary>
    /// Safely runs an action on the UI thread
    /// </summary>
    public static void RunOnUIThread(Action action)
    {
        if (Application.Current.Dispatcher.CheckAccess())
        {
            action();
        }
        else
        {
            Application.Current.Dispatcher.Invoke(action);
        }
    }

    /// <summary>
    /// Truncates a string to a specified length
    /// </summary>
    public static string Truncate(this string value, int maxLength)
    {
        if (string.IsNullOrEmpty(value)) return value;
        return value.Length <= maxLength ? value : value.Substring(0, maxLength) + "...";
    }

    /// <summary>
    /// Converts a string to title case
    /// </summary>
    public static string ToTitleCase(this string value)
    {
        if (string.IsNullOrEmpty(value)) return value;
        return System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(value.ToLower());
    }
}

/// <summary>
/// Constants used throughout the application
/// </summary>
public static class AppConstants
{
    // Evaluation Status
    public const string StatusPending = "Pending";
    public const string StatusInProgress = "InProgress";
    public const string StatusSubmitted = "Submitted";
    public const string StatusReviewed = "Reviewed";
    public const string StatusApproved = "Approved";
    public const string StatusRejected = "Rejected";

    // Employment Status
    public const string EmploymentProbationary = "Probationary";
    public const string EmploymentRegular = "Regular";
    public const string EmploymentContractual = "Contractual";

    // User Roles
    public const string RoleAdmin = "Admin";
    public const string RoleHR = "HR";
    public const string RoleSupervisor = "Supervisor";
    public const string RoleUser = "User";

    // Ratings
    public const string RatingOutstanding = "Outstanding";
    public const string RatingVerySatisfactory = "Very Satisfactory";
    public const string RatingSatisfactory = "Satisfactory";
    public const string RatingNeedsImprovement = "Needs Improvement";
    public const string RatingUnsatisfactory = "Unsatisfactory";

    // Evaluation Types
    public const string EvalTypeProbationary = "Probationary";
    public const string EvalTypeRegular = "Regular";
    public const string EvalTypeAnnual = "Annual";
    public const string EvalTypeSpecial = "Special";
}
