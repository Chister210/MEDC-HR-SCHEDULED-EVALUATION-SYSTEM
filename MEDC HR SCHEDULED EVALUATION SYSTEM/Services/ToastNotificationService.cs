using Microsoft.Toolkit.Uwp.Notifications;
using MEDC_HR_SCHEDULED_EVALUATION_SYSTEM.Models;

namespace MEDC_HR_SCHEDULED_EVALUATION_SYSTEM.Services;

/// <summary>
/// Service for scheduling Windows toast notifications for employee evaluations.
/// Uses Scheduled Toast Notifications — once scheduled, Windows delivers them
/// even if the application is not running.
/// </summary>
public interface IToastNotificationService
{
    /// <summary>
    /// Schedules reminder notifications (1 day before) for an employee's evaluations.
    /// </summary>
    void ScheduleEvaluationReminders(Employee employee);

    /// <summary>
    /// Removes all scheduled notifications for a specific employee.
    /// </summary>
    void RemoveScheduledNotifications(int employeeId);

    /// <summary>
    /// Refreshes all scheduled notifications based on current employee data.
    /// Clears old ones and reschedules future ones.
    /// </summary>
    Task RefreshAllNotificationsAsync(IEmployeeService employeeService);
}

/// <summary>
/// Implementation using Microsoft.Toolkit.Uwp.Notifications for scheduled toast notifications.
/// </summary>
public class ToastNotificationService : IToastNotificationService
{
    private const string FirstEvalTagPrefix = "eval1_";
    private const string SecondEvalTagPrefix = "eval2_";
    private const string DayOfFirstEvalTagPrefix = "eval1day_";
    private const string DayOfSecondEvalTagPrefix = "eval2day_";
    private const string NotificationGroup = "EvalReminders";

    public void ScheduleEvaluationReminders(Employee employee)
    {
        // Calculate due dates (same logic as EmployeeDisplay)
        var firstEvalDueDate = employee.DateHired.AddMonths(2);
        var secondEvalDueDate = firstEvalDueDate.AddMonths(4);

        // Schedule 1st evaluation reminders (only if not already completed)
        if (!employee.FirstEvaluationDate.HasValue)
        {
            ScheduleReminderOneDayBefore(employee, firstEvalDueDate, "1st", FirstEvalTagPrefix);
            ScheduleDayOfReminder(employee, firstEvalDueDate, "1st", DayOfFirstEvalTagPrefix);
        }

        // Schedule 2nd evaluation reminders (only if 1st is done but 2nd is not)
        if (employee.FirstEvaluationDate.HasValue && !employee.SecondEvaluationDate.HasValue)
        {
            ScheduleReminderOneDayBefore(employee, secondEvalDueDate, "2nd", SecondEvalTagPrefix);
            ScheduleDayOfReminder(employee, secondEvalDueDate, "2nd", DayOfSecondEvalTagPrefix);
        }

        // If 1st eval is not done yet, still pre-schedule the 2nd eval reminders
        if (!employee.FirstEvaluationDate.HasValue && !employee.SecondEvaluationDate.HasValue)
        {
            ScheduleReminderOneDayBefore(employee, secondEvalDueDate, "2nd", SecondEvalTagPrefix);
            ScheduleDayOfReminder(employee, secondEvalDueDate, "2nd", DayOfSecondEvalTagPrefix);
        }
    }

    public void RemoveScheduledNotifications(int employeeId)
    {
        var notifier = ToastNotificationManagerCompat.CreateToastNotifier();
        var scheduled = notifier.GetScheduledToastNotifications();

        foreach (var notification in scheduled)
        {
            // Match by tag which contains the employee ID
            if (notification.Tag.EndsWith($"_{employeeId}"))
            {
                notifier.RemoveFromSchedule(notification);
            }
        }
    }

    public async Task RefreshAllNotificationsAsync(IEmployeeService employeeService)
    {
        try
        {
            // Clear all existing scheduled evaluation notifications
            ClearAllScheduledNotifications();

            // Get all employees and schedule future notifications
            var employees = await employeeService.GetAllEmployeesAsync();

            foreach (var emp in employees)
            {
                // Skip fully completed
                if (emp.FirstEvaluationDate.HasValue && emp.SecondEvaluationDate.HasValue)
                    continue;

                ScheduleEvaluationReminders(emp);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error refreshing notifications: {ex.Message}");
        }
    }

    private void ScheduleReminderOneDayBefore(Employee employee, DateTime evalDueDate, string evalType, string tagPrefix)
    {
        var reminderDate = evalDueDate.AddDays(-1);

        // Set notification time to 8:00 AM
        var deliveryTime = new DateTimeOffset(reminderDate.Year, reminderDate.Month, reminderDate.Day, 8, 0, 0, TimeSpan.Zero).ToLocalTime();

        // Don't schedule if the date is in the past
        if (deliveryTime <= DateTimeOffset.Now)
            return;

        var tag = $"{tagPrefix}{employee.EmployeeId}";

        var content = new ToastContentBuilder()
            .AddArgument("action", "viewEmployee")
            .AddArgument("employeeId", employee.EmployeeId)
            .AddText($"📋 Evaluation Reminder — Tomorrow")
            .AddText($"{employee.EmployeeName}'s {evalType} evaluation is due TOMORROW ({evalDueDate:MMM d, yyyy}).")
            .AddText("Please prepare the evaluation documents.")
            .GetToastContent();

        ScheduleToast(content, deliveryTime, tag);
    }

    private void ScheduleDayOfReminder(Employee employee, DateTime evalDueDate, string evalType, string tagPrefix)
    {
        // Set notification time to 8:00 AM on the due date itself
        var deliveryTime = new DateTimeOffset(evalDueDate.Year, evalDueDate.Month, evalDueDate.Day, 8, 0, 0, TimeSpan.Zero).ToLocalTime();

        // Don't schedule if the date is in the past
        if (deliveryTime <= DateTimeOffset.Now)
            return;

        var tag = $"{tagPrefix}{employee.EmployeeId}";

        var content = new ToastContentBuilder()
            .AddArgument("action", "viewEmployee")
            .AddArgument("employeeId", employee.EmployeeId)
            .AddText($"🔔 Evaluation Due TODAY")
            .AddText($"{employee.EmployeeName}'s {evalType} evaluation is due TODAY ({evalDueDate:MMM d, yyyy})!")
            .AddText("Please conduct the evaluation as soon as possible.")
            .GetToastContent();

        ScheduleToast(content, deliveryTime, tag);
    }

    private void ScheduleToast(Microsoft.Toolkit.Uwp.Notifications.ToastContent content, DateTimeOffset deliveryTime, string tag)
    {
        try
        {
            var notif = new Windows.UI.Notifications.ScheduledToastNotification(content.GetXml(), deliveryTime)
            {
                Tag = tag.Length > 64 ? tag[..64] : tag, // Tag max 64 chars
                Group = NotificationGroup
            };

            ToastNotificationManagerCompat.CreateToastNotifier().AddToSchedule(notif);
            System.Diagnostics.Debug.WriteLine($"Scheduled notification '{tag}' for {deliveryTime:g}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to schedule toast '{tag}': {ex.Message}");
        }
    }

    private void ClearAllScheduledNotifications()
    {
        try
        {
            var notifier = ToastNotificationManagerCompat.CreateToastNotifier();
            var scheduled = notifier.GetScheduledToastNotifications();

            foreach (var notification in scheduled)
            {
                if (notification.Group == NotificationGroup)
                {
                    notifier.RemoveFromSchedule(notification);
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error clearing notifications: {ex.Message}");
        }
    }
}
