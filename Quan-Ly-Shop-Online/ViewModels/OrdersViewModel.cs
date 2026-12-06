using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Quan_Ly_Shop_Online.ViewModels {
    public class OrdersViewModel : ViewModelBase {
        public OrdersViewModel() {
            AddNewOrder = new RelayCommand(_ => { }, _ => true);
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

        public enum OrderStatus {
            All,
            Completed,
            Processing,
            Cancelled
        }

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

        private int _totalOrders;
        private int _processingOrders;
        private int _cancelledOrders;
        private string _searchText = string.Empty;
        private DateFilterOption _selectedDateFilter = DateFilterOption.All;
        private OrderStatus _selectedStatusFilter = OrderStatus.All;

        public ICommand AddNewOrder { get; }

        public record DateFilterItem(DateFilterOption Option, string Label);
        public record StatusFilterItem(OrderStatus Option, string Label);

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
            }
        }

        public DateFilterOption SelectedDateFilter {
            get => _selectedDateFilter;
            set {
                if (_selectedDateFilter == value)
                    return;

                _selectedDateFilter = value;
                OnPropertyChanged();
            }
        }

        public OrderStatus SelectedStatusFilter {
            get => _selectedStatusFilter;
            set {
                if (_selectedStatusFilter == value)
                    return;

                _selectedStatusFilter = value;
                OnPropertyChanged();
            }
        }

        
    }
}
