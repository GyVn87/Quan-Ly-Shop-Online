using Quan_Ly_Shop_Online.Models;
using Quan_Ly_Shop_Online.Repositories;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using static Quan_Ly_Shop_Online.Models.OrderModel;

namespace Quan_Ly_Shop_Online.ViewModels {
    public class AddOrderViewModel : ViewModelBase {
        public AddOrderViewModel(OrderRepository orderRepository, ProductRepository productRepository) {
            _orderRepository = orderRepository;
            _productRepository = productRepository;

            AddToCartCommand = new RelayCommand(_ => { }, _ => true);
            CancelCommand = new RelayCommand(_ => CloseRequested?.Invoke(false), _ => true);

            Initialize();
            FilteredProducts = CollectionViewSource.GetDefaultView(_products);
            FilteredProducts.Filter = MatchesFilter;
        }

        public record StatusFilterItem(OrderStatus Option, string Label);

        public ObservableCollection<StatusFilterItem> StatusOptions { get; } = [
            new(OrderStatus.Processing, "Đang xử lý"),
            new(OrderStatus.Completed, "Đã hoàn tất"),
            new(OrderStatus.Cancelled, "Đã hủy")
        ];

        private readonly OrderRepository _orderRepository;
        private readonly ProductRepository _productRepository;

        private string _customerName = string.Empty;
        private OrderStatus _orderStatus;
        private ProductModel? _selectedProduct = null;
        private int _productQuanity;
        private readonly ObservableCollection<OrderItemModel> _orderDetails = [];
        
        private readonly ObservableCollection<ProductModel> _products = [];
        public ICollectionView FilteredProducts { get; private set; }

        public event Action<bool>? CloseRequested;

        public ICommand AddToCartCommand { get; }
        public ICommand CancelCommand { get; }

        public string CustomerName {
            get => _customerName;
            set {
                if (_customerName == value)
                    return;

                _customerName = value;
                OnPropertyChanged();
            }
        }

        public OrderStatus OrderStatus {
            get => _orderStatus;
            set {
                if (_orderStatus == value)
                    return;

                _orderStatus = value;
                OnPropertyChanged();
            }
        }

        public ProductModel? SelectedProduct {
            get => _selectedProduct;
            set {
                if (_selectedProduct == value)
                    return;

                _selectedProduct = value;
                OnPropertyChanged();
            }
        }

        public int ProductQuanity {
            get => _productQuanity;
            set {
                if (_productQuanity == value)
                    return;

                _productQuanity = value;
                OnPropertyChanged();
            }
        }

        private void Initialize() {
            List<ProductModel> latestProducts = _productRepository.GetAll();

            _products.Clear();
            foreach (var product in latestProducts)
                _products.Add(product);

        }

        private bool MatchesFilter(object item) {
            if (item is not ProductModel product)
                return false;

            if (product.Stock <= 0)
                return false;

            return true;
        }
    }
}
