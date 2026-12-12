using System.Collections.ObjectModel;
using System.Windows.Input;
using Quan_Ly_Shop_Online.Models;
using Quan_Ly_Shop_Online.Repositories;

namespace Quan_Ly_Shop_Online.ViewModels;

public class MainViewModel : ViewModelBase {
    private object _currentViewModel;

    private readonly ProductRepository _productRepository;
    private readonly OrderRepository _orderRepository;

    public MainViewModel(UserModel currentUser) {
        CurrentUser = currentUser;
        _productRepository = new();
        _orderRepository = new(_productRepository);
        
        Dashboard = new DashboardViewModel(_productRepository);
        Goods = new GoodsViewModel(_productRepository);
        Employees = new EmployeesViewModel(new UserRepository(), currentUser);
        Orders = new OrdersViewModel(_orderRepository, _productRepository);

        NavigationItems = [
            new("Trang chủ", "pack://application:,,,/Assets/home.png", NavigationTarget.Dashboard),
            new("Hàng hóa", "pack://application:,,,/Assets/product.png", NavigationTarget.Goods),
            new("Đơn hàng", "pack://application:,,,/Assets/bill.png", NavigationTarget.Orders)
        ];
        if (currentUser.Role == UserRoles.Admin)
            NavigationItems.Add(new("Nhân viên", "pack://application:,,,/Assets/team.png", NavigationTarget.Employees));

        NavigateCommand = new RelayCommand(Navigate, CanNavigate);
        _currentViewModel = Dashboard;
        NavigationItems[0].IsSelected = true;
    }

    public DashboardViewModel Dashboard { get; }
    public GoodsViewModel Goods { get; }
    public UserModel CurrentUser { get; }
    public EmployeesViewModel Employees { get; }
    public OrdersViewModel Orders { get; } 

    public ObservableCollection<NavigationItemViewModel> NavigationItems { get; }

    public ICommand NavigateCommand { get; }

    public object CurrentViewModel {
        get => _currentViewModel;
        private set {
            if (ReferenceEquals(_currentViewModel, value)) {
                return;
            }

            _currentViewModel = value;
            OnPropertyChanged();
        }
    }

    private bool CanNavigate(object parameter) => parameter is NavigationItemViewModel item && item.IsEnabled
        && NavigationItems.Contains(item)
        && (item.Target != NavigationTarget.Employees || CurrentUser.Role == UserRoles.Admin);

    private void Navigate(object parameter) {
        if (parameter is not NavigationItemViewModel selectedItem || !CanNavigate(parameter)) {
            return;
        }

        CurrentViewModel = selectedItem.Target switch {
            NavigationTarget.Goods => Goods,
            NavigationTarget.Employees => Employees,
            NavigationTarget.Orders => Orders,
            _ => Dashboard
        };
        if (selectedItem.Target == NavigationTarget.Employees)
            Employees.Reload();

        foreach (var item in NavigationItems) {
            item.IsSelected = item == selectedItem;
        }
    }
}
