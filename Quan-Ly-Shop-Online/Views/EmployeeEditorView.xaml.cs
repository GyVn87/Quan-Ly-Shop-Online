using System.Windows;
using Quan_Ly_Shop_Online.ViewModels;

namespace Quan_Ly_Shop_Online.Views;

public partial class EmployeeEditorView : Window {
    private readonly EmployeeEditorViewModel _viewModel;

    public EmployeeEditorView(EmployeeEditorViewModel viewModel) {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;
        _viewModel.CloseRequested += OnCloseRequested;
    }

    private void OnCloseRequested(bool accepted) => DialogResult = accepted;

    protected override void OnClosed(EventArgs e) {
        _viewModel.CloseRequested -= OnCloseRequested;
        _viewModel.Password = string.Empty;
        _viewModel.ConfirmPassword = string.Empty;
        base.OnClosed(e);
    }
}
