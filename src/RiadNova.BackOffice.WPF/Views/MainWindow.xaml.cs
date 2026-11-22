using System.Windows;
using RiadNova.BackOffice.WPF.Services;
using RiadNova.BackOffice.WPF.ViewModels;

namespace RiadNova.BackOffice.WPF.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;

    public MainWindow(ApiClient api)
    {
        InitializeComponent();
        _viewModel = new MainViewModel(api);
        DataContext = _viewModel;
        Loaded += async (_, _) => await _viewModel.InitializeAsync();
    }
}
