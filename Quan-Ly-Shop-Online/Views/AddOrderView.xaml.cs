using Quan_Ly_Shop_Online.Models;
using Quan_Ly_Shop_Online.ViewModels;
using System.Windows;

namespace Quan_Ly_Shop_Online.Views {
    public partial class AddOrderView : Window {
        public AddOrderView(AddOrderViewModel viewModel) {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = _viewModel;
            _viewModel.CloseRequested += OnCloseRequested;
            _viewModel.DeleteItemConfirmationRequested += OnDeleteItemConfirmationRequested;
        }

        private readonly AddOrderViewModel _viewModel;

        protected override void OnClosed(EventArgs e) {
            _viewModel.CloseRequested -= OnCloseRequested;
            base.OnClosed(e);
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
