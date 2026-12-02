using Microsoft.Data.SqlClient;
using System.Windows.Input;
using Quan_Ly_Shop_Online.Models;
using Quan_Ly_Shop_Online.Repositories;

namespace Quan_Ly_Shop_Online.ViewModels;

public class LoginViewModel : ViewModelBase {
    private readonly UserRepository _userRepository = new();
    private string _username = string.Empty;
    private string _password = string.Empty;
    private string _errorMessage = string.Empty;

    public LoginViewModel() {
        LoginCommand = new RelayCommand(ExecuteLogin, CanExecuteLogin);
        try {
            _userRepository.EnsureInitialAdmin();
        }
        catch (SqlException) {
            ErrorMessage = "Không thể kết nối cơ sở dữ liệu. Vui lòng kiểm tra và thử lại.";
        }
    }

    public event EventHandler? LoginSuccess;
    public UserModel? AuthenticatedUser { get; private set; }
    public ICommand LoginCommand { get; }

    public string Username {
        get => _username;
        set {
            _username = value;
            OnPropertyChanged();
        }
    }

    public string Password {
        get => _password;
        set {
            _password = value;
            OnPropertyChanged();
        }
    }

    public string ErrorMessage {
        get => _errorMessage;
        private set {
            _errorMessage = value;
            OnPropertyChanged();
        }
    }

    private bool CanExecuteLogin(object parameter) => Username.Trim().Length >= 3 && Password.Length >= 3;

    private void ExecuteLogin(object parameter) {
        AuthenticatedUser = null;
        ErrorMessage = string.Empty;
        try {
            AuthenticatedUser = _userRepository.Authenticate(Username.Trim(), Password);
            if (AuthenticatedUser is null) {
                ErrorMessage = "Tên đăng nhập hoặc mật khẩu có thể đã sai, xin vui lòng đăng nhập lại!";
                return;
            }
            Password = string.Empty;
            LoginSuccess?.Invoke(this, EventArgs.Empty);
        }
        catch (SqlException) {
            ErrorMessage = "Không thể đăng nhập. Vui lòng kiểm tra kết nối cơ sở dữ liệu và thử lại.";
        }
    }
}
