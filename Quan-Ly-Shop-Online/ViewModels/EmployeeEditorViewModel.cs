using System.Runtime.CompilerServices;
using System.Windows.Input;
using Microsoft.Data.SqlClient;
using Quan_Ly_Shop_Online.Models;
using Quan_Ly_Shop_Online.Repositories;

namespace Quan_Ly_Shop_Online.ViewModels;

public class EmployeeEditorViewModel : ViewModelBase {
    private readonly UserRepository _repository;
    private readonly UserModel _currentUser;
    private readonly string? _employeeId;
    private string _username;
    private string _password = string.Empty;
    private string _confirmPassword = string.Empty;
    private string _role;
    private string _errorMessage = string.Empty;

    public EmployeeEditorViewModel(UserRepository repository, UserModel currentUser, UserModel? employee = null) {
        _repository = repository;
        _currentUser = currentUser;
        _employeeId = employee?.Id;
        _username = employee?.Username ?? string.Empty;
        _role = employee?.Role ?? UserRoles.Staff;
        SubmitCommand = new RelayCommand(Submit, _ => _currentUser.Role == UserRoles.Admin);
        CancelCommand = new RelayCommand(_ => CloseRequested?.Invoke(false), _ => true);
    }

    public string Title => _employeeId is null ? "Thêm nhân viên" : "Sửa tài khoản";
    public string EmployeeId => _employeeId ?? "Tự động tạo khi lưu";
    public string PasswordHint => _employeeId is null
        ? "Nhập mật khẩu từ 3 ký tự."
        : "Để trống cả hai ô để giữ mật khẩu hiện tại.";
    public bool IsRoleEditable => _employeeId != _currentUser.Id;
    public KeyValuePair<string, string>[] Roles { get; } = [
        new(UserRoles.Staff, "Nhân viên"), new(UserRoles.Admin, "Chủ")
    ];
    public ICommand SubmitCommand { get; }
    public ICommand CancelCommand { get; }
    public event Action<bool>? CloseRequested;

    public string Username {
        get => _username;
        set => SetValue(ref _username, value);
    }
    public string Password {
        get => _password;
        set => SetValue(ref _password, value);
    }
    public string ConfirmPassword {
        get => _confirmPassword;
        set => SetValue(ref _confirmPassword, value);
    }
    public string Role {
        get => _role;
        set => SetValue(ref _role, value);
    }
    public string ErrorMessage {
        get => _errorMessage;
        private set {
            _errorMessage = value;
            OnPropertyChanged();
        }
    }

    private void SetValue(ref string field, string value, [CallerMemberName] string? name = null) {
        field = value;
        ErrorMessage = string.Empty;
        OnPropertyChanged(name);
    }

    private void Submit(object parameter) {
        if (_currentUser.Role != UserRoles.Admin) {
            ErrorMessage = "Chỉ chủ cửa hàng mới có quyền quản lý nhân viên.";
            return;
        }
        if (Password != ConfirmPassword) {
            ErrorMessage = "Xác nhận mật khẩu chưa trùng khớp.";
            return;
        }
        try {
            if (_employeeId is null)
                _repository.Add(_currentUser.Id, Username, Password, Role);
            else
                _repository.Update(_currentUser.Id, _employeeId, Username, Password, Role);
            if (_employeeId == _currentUser.Id)
                _currentUser.Username = Username.Trim();
            Password = string.Empty;
            ConfirmPassword = string.Empty;
            CloseRequested?.Invoke(true);
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627) {
            ErrorMessage = "Tên đăng nhập đã tồn tại. Vui lòng chọn tên khác.";
        }
        catch (SqlException) {
            ErrorMessage = "Không thể lưu tài khoản. Vui lòng kiểm tra kết nối cơ sở dữ liệu và thử lại.";
        }
        catch (UnauthorizedAccessException ex) {
            ErrorMessage = ex.Message;
        }
        catch (ArgumentException ex) {
            ErrorMessage = ex.Message;
        }
        catch (InvalidOperationException ex) {
            ErrorMessage = ex.Message;
        }
    }
}
