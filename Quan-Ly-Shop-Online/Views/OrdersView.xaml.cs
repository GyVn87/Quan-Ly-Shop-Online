using Quan_Ly_Shop_Online.Models;
using Quan_Ly_Shop_Online.ViewModels;
using System.Windows;
using System.Windows.Controls;
namespace Quan_Ly_Shop_Online.Views {
    public partial class OrdersView : UserControl {
        private OrdersViewModel? _viewModel;
        public OrdersView() {
            InitializeComponent();
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e) {
            if (DataContext is not OrdersViewModel viewModel || ReferenceEquals(_viewModel, viewModel)) {
                return;
            }

            DetachViewModel();
            _viewModel = viewModel;
            _viewModel.AddOrderRequested += OnAddOrderRequested;
            _viewModel.DeleteOrderRequested += OnDeleteOrderRequested;
            _viewModel.EditOrderRequested += OnEditOrderRequested;
        }

        private void OnUnloaded(object sender, RoutedEventArgs e) {
            DetachViewModel();
        }

        private void DetachViewModel() {
            if (_viewModel is null) {
                return;
            }

            _viewModel.AddOrderRequested -= OnAddOrderRequested;
            _viewModel.DeleteOrderRequested -= OnDeleteOrderRequested;
            _viewModel.EditOrderRequested -= OnEditOrderRequested;
            _viewModel = null;
        }

        private void OnAddOrderRequested(object? sender, EventArgs e) {
            if (_viewModel is null)
                return;

            var addViewModel = new AddOrderViewModel(_viewModel.OrderRepository, _viewModel.ProductRepository);
            var dialog = new AddOrderView(addViewModel) {
                Owner = Window.GetWindow(this)
            };

            dialog.ShowDialog();
        }

        private bool OnDeleteOrderRequested(OrderModel order) {
            return MessageBox.Show(Window.GetWindow(this),
                $"Bạn có chắc muốn xóa đơn hàng này ra khỏi dữ liệu \"{order.Id}\"?",
                "Xóa đơn hàng?", MessageBoxButton.YesNo, MessageBoxImage.Warning,
                MessageBoxResult.No) == MessageBoxResult.Yes;
        }

        private void OnEditOrderRequested(OrderModel order) {
            if (_viewModel is null)
                return;

            var editorViewModel = new OrderEditorViewModel(order, _viewModel.OrderRepository, _viewModel.ProductRepository);
            var dialog = new OrderEditorView(editorViewModel) {
                Owner = Window.GetWindow(this)
            };

            dialog.ShowDialog();
        }
    }
}
