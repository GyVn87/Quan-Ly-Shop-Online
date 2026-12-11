using Quan_Ly_Shop_Online.Events;
using Quan_Ly_Shop_Online.Models;
using Quan_Ly_Shop_Online.Repositories;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using static Quan_Ly_Shop_Online.Models.OrderModel;

namespace Quan_Ly_Shop_Online.ViewModels {
    public class OrdersViewModel : ViewModelBase {
        public OrdersViewModel(OrderRepository orderRepository, ProductRepository productRepository) {
            _orderRepository = orderRepository;
            _productRepository = productRepository;
            ShopEvents.OrdersChanged += ReloadFromRepository;

            FilteredOrders = CollectionViewSource.GetDefaultView(_orders);
            FilteredOrders.Filter = FilterOrder;

            AddNewOrderCommand = new RelayCommand(ExecuteAddOrder, _ => true);
            EditOrderCommand = new RelayCommand(ExecuteEditOrder, _ => true);
            DeleteOrderCommand = new RelayCommand(ExecuteDeleteOrder, _ => true);

            ReloadFromRepository();
        }

        public enum DateFilterOption {
            All,
            Today,
            Yesterday,
            Last3Days,
            Last7Days,
            ThisMonth,
            ThisYear
        }

        public record DateFilterItem(DateFilterOption Option, string Label);
        public record StatusFilterItem(OrderStatus Option, string Label);
    
        public ObservableCollection<DateFilterItem> DateFilterOptions { get; } = [
            new(DateFilterOption.All, "Toàn bộ"),
            new(DateFilterOption.Today, "Hôm nay"),
            new(DateFilterOption.Yesterday, "Hôm qua"),
            new(DateFilterOption.Last3Days, "3 ngày qua"),
            new(DateFilterOption.Last7Days, "1 tuần qua"),
            new(DateFilterOption.ThisMonth, "Tháng này"),
            new(DateFilterOption.ThisYear, "Năm nay")
        ];

        public ObservableCollection<StatusFilterItem> StatusFilterOptions { get; } = [
            new(OrderStatus.All, "Tất cả trạng thái"),
            new(OrderStatus.Processing, "Đang xử lý"),
            new(OrderStatus.Completed, "Đã hoàn tất"),
            new(OrderStatus.Cancelled, "Đã hủy")
        ];

        private readonly OrderRepository _orderRepository;
        private readonly ProductRepository _productRepository;

        private int _totalOrders;
        private int _processingOrders;
        private int _cancelledOrders;
        private string _searchText = string.Empty;
        private DateFilterOption _selectedDateFilter = DateFilterOption.All;
        private OrderStatus _selectedStatusFilter = OrderStatus.All;

        public ICommand AddNewOrderCommand { get; }
        public ICommand EditOrderCommand { get; }
        public ICommand DeleteOrderCommand { get; }

        public event EventHandler? AddOrderRequested;
        public event Func<OrderModel, bool>? DeleteOrderRequested;
        public event Action<OrderModel>? EditOrderRequested;

        public ProductRepository ProductRepository => _productRepository;
        public OrderRepository OrderRepository => _orderRepository;
        private readonly ObservableCollection<OrderModel> _orders = [];
        public ICollectionView FilteredOrders { get; }
        public int ResultCount => FilteredOrders.Cast<object>().Count();

        public int TotalOrders {
            get => _totalOrders;
            private set {
                _totalOrders = value;
                OnPropertyChanged();
            }
        }

        public int ProcessingOrders {
            get => _processingOrders;
            private set {
                _processingOrders = value;
                OnPropertyChanged();
            }
        }

        public int CancelledOrders {
            get => _cancelledOrders;
            private set {
                _cancelledOrders = value;
                OnPropertyChanged();
            }
        }

        public string SearchText {
            get => _searchText;
            set {
                if (_searchText == value) 
                    return;

                _searchText = value;
                OnPropertyChanged();
                RefreshOrdersView();
            }
        }

        public DateFilterOption SelectedDateFilter {
            get => _selectedDateFilter;
            set {
                if (_selectedDateFilter == value)
                    return;

                _selectedDateFilter = value;
                OnPropertyChanged();
                RefreshOrdersView();
            }
        }

        public OrderStatus SelectedStatusFilter {
            get => _selectedStatusFilter;
            set {
                if (_selectedStatusFilter == value)
                    return;

                _selectedStatusFilter = value;
                OnPropertyChanged();
                RefreshOrdersView();
            }
        }

        private void ExecuteAddOrder(object parameter) {
            AddOrderRequested?.Invoke(this, EventArgs.Empty);
        }

        private void ExecuteDeleteOrder(object parameter) {
            if (parameter is not OrderModel order)
                return;

            if (!DeleteOrderRequested?.Invoke(order) ?? true)
                return;

            _orderRepository.Delete(order.Id);
        }

        private void ExecuteEditOrder(object parameter) {
            if (parameter is not OrderModel order)
                return;

            EditOrderRequested?.Invoke(order);
        }

        private bool FilterOrder(object item) {
            if (item is not OrderModel order)
                return false;

            bool matchesSearch = string.IsNullOrWhiteSpace(SearchText) 
                              || order.Id.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                              || order.CustomerName.Contains(SearchText, StringComparison.OrdinalIgnoreCase);
            bool matchesDateRange = MatchesDateFilter(order, DateTime.Now);
            bool matchesStatus = SelectedStatusFilter == OrderStatus.All 
                              || SelectedStatusFilter == order.Status;

            return matchesSearch && matchesDateRange && matchesStatus;
        }

        private bool MatchesDateFilter(OrderModel order, DateTime now) {
            DateTime today = now.Date;

            return SelectedDateFilter switch {
                DateFilterOption.All => true,
                DateFilterOption.Today => order.PurchaseDate >= today && order.PurchaseDate < today.AddDays(1),
                DateFilterOption.Yesterday => order.PurchaseDate >= today.AddDays(-1) && order.PurchaseDate < today,
                DateFilterOption.Last3Days => order.PurchaseDate >= today.AddDays(-2) && order.PurchaseDate < today.AddDays(1),
                DateFilterOption.Last7Days => order.PurchaseDate >= today.AddDays(-6) && order.PurchaseDate < today.AddDays(1),
                DateFilterOption.ThisMonth => order.PurchaseDate >= new DateTime(now.Year, now.Month, 1)
                                           && order.PurchaseDate < new DateTime(now.Year, now.Month, 1).AddMonths(1),
                DateFilterOption.ThisYear => order.PurchaseDate >= new DateTime(now.Year, 1, 1)
                                          && order.PurchaseDate < new DateTime(now.Year + 1, 1, 1),
                _ => true
            };
        }

        private void ReloadFromRepository() {
            List<OrderModel> latestOrders = _orderRepository.GetAll();

            _orders.Clear();
            foreach (var order in latestOrders)
                _orders.Add(order);

            TotalOrders = latestOrders.Count;
            ProcessingOrders = latestOrders.Count(order => order.Status == OrderStatus.Processing);
            CancelledOrders = latestOrders.Count(order => order.Status == OrderStatus.Cancelled);

            RefreshOrdersView();
        }

        private void RefreshOrdersView() {
            FilteredOrders.Refresh();
            OnPropertyChanged(nameof(ResultCount));
        }
    }
}
