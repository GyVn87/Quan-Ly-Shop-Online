using System.Windows;
using System.Windows.Controls;
using Quan_Ly_Shop_Online.Models;
using Quan_Ly_Shop_Online.ViewModels;

namespace Quan_Ly_Shop_Online.Views;

public partial class EmployeesView : UserControl {
    private EmployeesViewModel? _viewModel;

    public EmployeesView() {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e) {
        if (DataContext is not EmployeesViewModel viewModel || ReferenceEquals(_viewModel, viewModel))
            return;
        DetachViewModel();
        _viewModel = viewModel;
        _viewModel.EditEmployeeRequested += OnEditEmployeeRequested;
        _viewModel.DeleteEmployeeConfirmationRequested += OnDeleteEmployeeConfirmationRequested;
    }

    private void OnUnloaded(object sender, RoutedEventArgs e) => DetachViewModel();

    private void OnEditEmployeeRequested(UserModel? employee) {
        if (_viewModel is null)
            return;
        var editor = new EmployeeEditorViewModel(_viewModel.Repository, _viewModel.CurrentUser, employee);
        var dialog = new EmployeeEditorView(editor) { Owner = Window.GetWindow(this) };
        dialog.ShowDialog();
        // Also refresh after cancel, in case access changed while the dialog was open.
        _viewModel.Reload();
    }

    private bool OnDeleteEmployeeConfirmationRequested(UserModel employee) =>
        MessageBox.Show(Window.GetWindow(this),
            $"Bạn có chắc muốn xóa tài khoản \"{employee.Username}\" ({employee.Id})?",
            "Xóa tài khoản", MessageBoxButton.YesNo, MessageBoxImage.Warning,
            MessageBoxResult.No) == MessageBoxResult.Yes;

    private void DetachViewModel() {
        if (_viewModel is null)
            return;
        _viewModel.EditEmployeeRequested -= OnEditEmployeeRequested;
        _viewModel.DeleteEmployeeConfirmationRequested -= OnDeleteEmployeeConfirmationRequested;
        _viewModel = null;
    }
}
