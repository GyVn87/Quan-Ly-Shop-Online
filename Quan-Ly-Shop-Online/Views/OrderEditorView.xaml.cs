using Quan_Ly_Shop_Online.Models;
using Quan_Ly_Shop_Online.ViewModels;
using System.Windows;

namespace Quan_Ly_Shop_Online.Views {
    public partial class OrderEditorView : Window {
        private readonly OrderEditorViewModel _viewModel;

        public OrderEditorView(OrderEditorViewModel viewModel) {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = _viewModel;
            _viewModel.CloseRequested += OnCloseRequested;
            _viewModel.DeleteItemConfirmationRequested += OnDeleteItemConfirmationRequested;
        }

        private void OnCloseRequested(bool accepted) {
            DialogResult = accepted;
        }

        private bool OnDeleteItemConfirmationRequested(OrderItemModel item) {
            return MessageBox.Show(Window.GetWindow(this),
                $"Bạn có chắc muốn xóa sản phẩm sau ra khỏi giỏ hàng? \"{item.Product!.ProductName}\" ({item.ProductId})?",
                "Xóa sản phẩm khỏi giỏ hàng", MessageBoxButton.YesNo, MessageBoxImage.Warning,
                MessageBoxResult.No) == MessageBoxResult.Yes;
        }
    }
}
