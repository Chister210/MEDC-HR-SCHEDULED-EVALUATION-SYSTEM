using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.ComponentModel;

namespace MEDC_HR_SCHEDULED_EVALUATION_SYSTEM.ViewModels;

/// <summary>
/// Base ViewModel class with common functionality
/// </summary>
public abstract partial class ViewModelBase : ObservableObject
{
    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _hasError;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    /// <summary>
    /// Initialize the ViewModel - called when view is loaded
    /// </summary>
    public virtual Task InitializeAsync()
    {
        return Task.CompletedTask;
    }

    /// <summary>
    /// Cleanup resources when ViewModel is disposed
    /// </summary>
    public virtual void Cleanup()
    {
    }

    /// <summary>
    /// Execute an async operation with loading indicator
    /// </summary>
    protected async Task ExecuteWithLoadingAsync(Func<Task> operation, string? loadingMessage = null)
    {
        try
        {
            IsLoading = true;
            IsBusy = true;
            HasError = false;
            ErrorMessage = string.Empty;
            StatusMessage = loadingMessage ?? "Loading...";
            
            await operation();
            
            StatusMessage = string.Empty;
        }
        catch (Exception ex)
        {
            HasError = true;
            ErrorMessage = ex.Message;
            StatusMessage = "An error occurred.";
        }
        finally
        {
            IsLoading = false;
            IsBusy = false;
        }
    }

    /// <summary>
    /// Execute an async operation that returns a result
    /// </summary>
    protected async Task<T?> ExecuteWithLoadingAsync<T>(Func<Task<T>> operation, string? loadingMessage = null)
    {
        try
        {
            IsLoading = true;
            IsBusy = true;
            HasError = false;
            ErrorMessage = string.Empty;
            StatusMessage = loadingMessage ?? "Loading...";
            
            var result = await operation();
            
            StatusMessage = string.Empty;
            return result;
        }
        catch (Exception ex)
        {
            HasError = true;
            ErrorMessage = ex.Message;
            StatusMessage = "An error occurred.";
            return default;
        }
        finally
        {
            IsLoading = false;
            IsBusy = false;
        }
    }

    /// <summary>
    /// Show success message
    /// </summary>
    protected void ShowSuccess(string message)
    {
        HasError = false;
        StatusMessage = message;
    }

    /// <summary>
    /// Show error message
    /// </summary>
    protected void ShowError(string message)
    {
        HasError = true;
        ErrorMessage = message;
        StatusMessage = message;
    }

    /// <summary>
    /// Clear status messages
    /// </summary>
    protected void ClearStatus()
    {
        HasError = false;
        ErrorMessage = string.Empty;
        StatusMessage = string.Empty;
    }
}
