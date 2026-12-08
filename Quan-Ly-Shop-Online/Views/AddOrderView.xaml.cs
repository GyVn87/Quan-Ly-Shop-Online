using Quan_Ly_Shop_Online.ViewModels;
using System.Windows;

namespace Quan_Ly_Shop_Online.Views {
    public partial class AddOrderView : Window {
        public AddOrderView(AddOrderViewModel viewModel) {
            InitializeComponent();
            _viewModel = viewModel;
            DataContext = _viewModel;
            _viewModel.CloseRequested += OnCloseRequested;
        }

        private readonly AddOrderViewModel _viewModel;

        protected override void OnClosed(EventArgs e) {
            _viewModel.CloseRequested -= OnCloseRequested;
            base.OnClosed(e);
        }

        private void OnCloseRequested(bool accepted) {
            DialogResult = accepted;
        }
    }
}
