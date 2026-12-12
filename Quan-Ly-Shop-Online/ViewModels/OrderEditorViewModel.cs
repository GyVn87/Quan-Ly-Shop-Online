using Quan_Ly_Shop_Online.Models;
using Quan_Ly_Shop_Online.Repositories;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows.Data;
using System.Windows.Input;
using static Quan_Ly_Shop_Online.Models.OrderModel;

namespace Quan_Ly_Shop_Online.ViewModels {
    public class OrderEditorViewModel : ViewModelBase {
        public OrderEditorViewModel(OrderModel previousOrderState, OrderRepository orderRepository, ProductRepository productRepository) {
            _orderRepository = orderRepository;
            _productRepository = productRepository;

            AddToCartCommand = new RelayCommand(_ => ExecuteAddToCart(), _ => true);
            CancelCommand = new RelayCommand(_ => CloseRequested?.Invoke(false), _ => true);
            SaveChangesCommand = new RelayCommand(_ => ExecuteSaveChanges(), CanExecuteSaveOrder);
            DeleteItemCommand = new RelayCommand(ExecuteDeleteItem, _ => true);

            Initialize(previousOrderState);
            _previousOrderState = previousOrderState;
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

        private OrderModel _previousOrderState;

        private string _errorMessage = string.Empty;
        private string _customerName = string.Empty;
        private OrderStatus _orderStatus = OrderStatus.Processing;
        private ProductModel? _selectedProduct = null;
        private int _productQuantity;
        private readonly ObservableCollection<OrderItemModel> _orderDetails = [];

        private readonly ObservableCollection<ProductModel> _products = [];
        public ICollectionView FilteredProducts { get; private set; }

        public event Action<bool>? CloseRequested;
        public event Func<OrderItemModel, bool>? DeleteItemConfirmationRequested;

        public ICommand AddToCartCommand { get; }
        public ICommand CancelCommand { get; }
        public ICommand SaveChangesCommand { get; }
        public ICommand DeleteItemCommand { get; }

        public ObservableCollection<OrderItemModel> OrderDetails => _orderDetails;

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

        public int ProductQuantity {
            get => _productQuantity;
            set {
                if (_productQuantity == value)
                    return;

                _productQuantity = value;
                OnPropertyChanged();
            }
        }

        public string ErrorMessage {
            get => _errorMessage;
            private set {
                if (_errorMessage == value) {
                    return;
                }

                _errorMessage = value;
                OnPropertyChanged();
            }
        }

        public int TotalPrice => _orderDetails.Sum(item => item.LineTotal);

        private void Initialize(OrderModel previousOrderState) {
            _orderDetails.Clear();
            _products.Clear();

            List<ProductModel> latestProducts = _productRepository.GetAll();
            foreach (var product in latestProducts)
                _products.Add(product);

            CustomerName = previousOrderState.CustomerName;
            OrderStatus = previousOrderState.Status;

            var items = _orderRepository.GetDetails(previousOrderState.Id);
            foreach (var item in items) {
                _orderDetails.Add(item);
            }
            OnPropertyChanged(nameof(TotalPrice));
        }

        private void ExecuteAddToCart() {
            if (SelectedProduct == null) {
                ErrorMessage = "Sản phẩm còn trống hoặc không hợp lệ";
                return;
            }

            if (ProductQuantity <= 0) {
                ErrorMessage = "Số lượng sản phẩm còn trống hoặc không hợp lệ";
                return;
            }

            var existingItem = _orderDetails.FirstOrDefault(x => x.Product?.Id == SelectedProduct?.Id);
            int currentQuantity = existingItem?.Quantity ?? 0;

            if (currentQuantity + ProductQuantity > SelectedProduct.Stock) {
                ErrorMessage = "Số lượng sản phẩm thêm vào giỏ vượt quá số lượng tồn kho";
                return;
            }

            if (existingItem != null) {
                existingItem.Quantity += ProductQuantity;
            }
            else {
                OrderItemModel newItem = new() {
                    Product = SelectedProduct,
                    Quantity = ProductQuantity
                };
                _orderDetails.Add(newItem);
            }

            OnPropertyChanged(nameof(TotalPrice));
            ErrorMessage = string.Empty;
            SelectedProduct = null;
            ProductQuantity = 0;
        }

        private void ExecuteSaveChanges() {
            OrderModel newState = new() {
                Id = _previousOrderState.Id,
                CustomerName = CustomerName,
                TotalPrice = TotalPrice,
                PurchaseDate = _previousOrderState.PurchaseDate,
                Status = OrderStatus
            };
            _orderRepository.Update(_previousOrderState.Id, newState, _orderDetails.ToList());
            CloseRequested?.Invoke(true);
        }

        private bool CanExecuteSaveOrder(object parDeleteOrderCommandameter) => !string.IsNullOrWhiteSpace(CustomerName);

        private void ExecuteDeleteItem(object parameteter) {
            if (parameteter is not OrderItemModel item)
                return;

            if (!DeleteItemConfirmationRequested?.Invoke(item) ?? true)
                return;

            _orderDetails.Remove(item);
            OnPropertyChanged(nameof(TotalPrice));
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
