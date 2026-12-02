# Kiểm tra quản lý nhân viên

Yêu cầu .NET 10 SDK và Windows (WPF). Không dùng thêm thư viện test.

Kiểm tra command, validation, binding mật khẩu và tìm kiếm/lọc, không kết nối DB:

```powershell
dotnet run --project tests/EmployeeManagement.SmokeTests
```

Kiểm tra tích hợp với SQL Server cục bộ `ShopLocalDb`, dùng Windows Authentication như ứng dụng:

```powershell
dotnet run --project tests/EmployeeManagement.SmokeTests -- --database
```

Chỉ chạy tùy chọn `--database` trên DB phát triển đã tạo bằng `Database/CreateDatabase.sql`. Bộ kiểm tra tạo tài khoản có tiền tố ngẫu nhiên `test_`, chỉ cập nhật/xóa các tài khoản vừa tạo và dọn chúng trong `finally`. Identity của bảng Users vẫn tăng sau khi xóa tài khoản thử. Bộ kiểm tra không xóa hoặc sửa tài khoản có sẵn.

Xuất ảnh kiểm tra bố cục ở kích thước tối thiểu, không mở cửa sổ ứng dụng:

```powershell
dotnet run --project tests/EmployeeManagement.SmokeTests -- --render artifacts/employee-preview
```

Có thể kết hợp `--database` và `--render`. Chương trình trả mã thoát khác 0 nếu có kiểm tra thất bại.
