using System.Windows;
using System.Windows.Input;
using Quan_Ly_Shop_Online.ViewModels;

namespace Quan_Ly_Shop_Online.Views;

public partial class AddProductView : Window {
    private readonly AddProductViewModel _viewModel;

    public AddProductView(AddProductViewModel viewModel) {
        InitializeComponent();

        _viewModel = viewModel;
        DataContext = _viewModel;
        _viewModel.CloseRequested += OnCloseRequested;
    }

    protected override void OnClosed(EventArgs e) {
        _viewModel.CloseRequested -= OnCloseRequested;
        base.OnClosed(e);
    }

    private void OnCloseRequested(bool accepted) {
        DialogResult = accepted;
    }

    private void OnHeaderMouseLeftButtonDown(object sender, MouseButtonEventArgs e) {
        if (e.LeftButton == MouseButtonState.Pressed) {
            DragMove();
        }
    }
}
