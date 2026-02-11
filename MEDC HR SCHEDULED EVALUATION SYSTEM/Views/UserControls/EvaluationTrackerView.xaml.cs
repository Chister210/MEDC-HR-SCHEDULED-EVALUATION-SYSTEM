using System.Windows.Controls;
using Microsoft.Extensions.DependencyInjection;
using MEDC_HR_SCHEDULED_EVALUATION_SYSTEM.ViewModels;

namespace MEDC_HR_SCHEDULED_EVALUATION_SYSTEM.Views.UserControls;

/// <summary>
/// Interaction logic for EvaluationTrackerView.xaml
/// </summary>
public partial class EvaluationTrackerView : UserControl
{
    public EvaluationTrackerView()
    {
        InitializeComponent();
        
        // Get ViewModel from DI container and initialize
        var viewModel = App.ServiceProvider.GetRequiredService<EvaluationTrackerViewModel>();
        DataContext = viewModel;
        
        Loaded += async (s, e) => await viewModel.InitializeAsync();
    }
}
