using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Input;
using Microsoft.Data.SqlClient;
using Quan_Ly_Shop_Online.Models;
using Quan_Ly_Shop_Online.Repositories;

namespace Quan_Ly_Shop_Online.ViewModels;

public class EmployeesViewModel : ViewModelBase {
    private readonly ObservableCollection<UserModel> _users = [];
    private readonly UserModel _currentUser;
    private bool _hasAccess;
    private string _searchText = string.Empty;
    private string _selectedRole = "Tất cả quyền";
    private string _errorMessage = string.Empty;

    public EmployeesViewModel(UserRepository repository, UserModel currentUser) {
        Repository = repository;
        _currentUser = currentUser;
        _hasAccess = currentUser.Role == UserRoles.Admin;
        FilteredUsers = CollectionViewSource.GetDefaultView(_users);
        FilteredUsers.Filter = MatchesFilter;
        AddEmployeeCommand = new RelayCommand(_ => OpenEditor(null), _ => CanManage);
        EditEmployeeCommand = new RelayCommand(p => OpenEditor(p as UserModel), p => CanManage && p is UserModel);
        DeleteEmployeeCommand = new RelayCommand(DeleteEmployee,
            p => CanManage && p is UserModel user && user.Id != _currentUser.Id);
        ReloadCommand = new RelayCommand(_ => Reload(), _ => _currentUser.Role == UserRoles.Admin);
    }

    public UserRepository Repository { get; }
    public UserModel CurrentUser => _currentUser;
    public bool CanManage => _hasAccess && _currentUser.Role == UserRoles.Admin;
    public ICollectionView FilteredUsers { get; }
    public string[] RoleFilters { get; } = ["Tất cả quyền", "Nhân viên", "Chủ"];
    public int ResultCount => FilteredUsers.Cast<object>().Count();
    public int TotalCount => _users.Count;
    public int AdminCount => _users.Count(user => user.Role == UserRoles.Admin);
    public int StaffCount => _users.Count(user => user.Role == UserRoles.Staff);
    public ICommand AddEmployeeCommand { get; }
    public ICommand EditEmployeeCommand { get; }
    public ICommand DeleteEmployeeCommand { get; }
    public ICommand ReloadCommand { get; }
    public event Action<UserModel?>? EditEmployeeRequested;
    public event Func<UserModel, bool>? DeleteEmployeeConfirmationRequested;

    public string SearchText {
        get => _searchText;
        set {
            _searchText = value;
            OnPropertyChanged();
            Refresh();
        }
    }

    public string SelectedRole {
        get => _selectedRole;
        set {
            _selectedRole = value;
            OnPropertyChanged();
            Refresh();
        }
    }

    public string ErrorMessage {
        get => _errorMessage;
        private set {
            _errorMessage = value;
            OnPropertyChanged();
        }
    }

    public bool Reload() {
        _users.Clear();
        ErrorMessage = string.Empty;
        try {
            foreach (var user in Repository.GetAll(_currentUser.Id))
                _users.Add(user);
            _hasAccess = _currentUser.Role == UserRoles.Admin;
            return true;
        }
        catch (UnauthorizedAccessException ex) {
            _hasAccess = false;
            ErrorMessage = ex.Message;
        }
        catch (SqlException) {
            _hasAccess = false;
            ErrorMessage = "Không thể tải danh sách nhân viên. Vui lòng kiểm tra kết nối cơ sở dữ liệu và tải lại.";
        }
        finally {
            OnPropertyChanged(nameof(CanManage));
            OnPropertyChanged(nameof(TotalCount));
            OnPropertyChanged(nameof(AdminCount));
            OnPropertyChanged(nameof(StaffCount));
            Refresh();
            CommandManager.InvalidateRequerySuggested();
        }
        return false;
    }

    private bool MatchesFilter(object item) {
        if (item is not UserModel user)
            return false;
        string search = SearchText.Trim();
        return (search.Length == 0 || user.Id.Contains(search, StringComparison.OrdinalIgnoreCase)
                || user.Username.Contains(search, StringComparison.OrdinalIgnoreCase))
            && (SelectedRole == "Tất cả quyền" || user.RoleDisplayName == SelectedRole);
    }

    private void Refresh() {
        FilteredUsers.Refresh();
        OnPropertyChanged(nameof(ResultCount));
    }

    private void OpenEditor(UserModel? user) {
        if (!CanManage || !Reload())
            return;
        if (user is not null && !_users.Any(current => current.Id == user.Id)) {
            ErrorMessage = "Tài khoản không còn tồn tại. Danh sách đã được tải lại.";
            return;
        }
        EditEmployeeRequested?.Invoke(user is null ? null : _users.First(current => current.Id == user.Id));
    }

    private void DeleteEmployee(object parameter) {
        if (!CanManage || parameter is not UserModel user)
            return;
        if (user.Id == _currentUser.Id) {
            ErrorMessage = "Bạn không thể xóa tài khoản đang đăng nhập.";
            return;
        }
        if (DeleteEmployeeConfirmationRequested?.Invoke(user) != true)
            return;
        try {
            Repository.Delete(_currentUser.Id, user.Id);
            Reload();
        }
        catch (UnauthorizedAccessException ex) {
            Reload();
            ErrorMessage = ex.Message;
        }
        catch (InvalidOperationException ex) {
            Reload();
            ErrorMessage = ex.Message;
        }
        catch (SqlException) {
            ErrorMessage = "Không thể xóa tài khoản. Vui lòng kiểm tra kết nối cơ sở dữ liệu và thử lại.";
        }
    }
}
