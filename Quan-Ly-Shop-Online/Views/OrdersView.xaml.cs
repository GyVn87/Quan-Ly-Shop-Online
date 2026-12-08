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
        }

        private void OnUnloaded(object sender, RoutedEventArgs e) {
            DetachViewModel();
        }

        private void DetachViewModel() {
            if (_viewModel is null) {
                return;
            }

            _viewModel.AddOrderRequested -= OnAddOrderRequested;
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
    }
}
