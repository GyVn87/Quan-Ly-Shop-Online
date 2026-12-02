using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Data.SqlClient;
using Quan_Ly_Shop_Online;
using Quan_Ly_Shop_Online.CustomControls;
using Quan_Ly_Shop_Online.Helpers;
using Quan_Ly_Shop_Online.Models;
using Quan_Ly_Shop_Online.Repositories;
using Quan_Ly_Shop_Online.ViewModels;
using Quan_Ly_Shop_Online.Views;

internal static class Program {
    private const string ConnectionString = "Data Source=localhost;Initial Catalog=ShopLocalDb;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Connect Timeout=5;";
    private static int _passed;

    [STAThread]
    private static int Main(string[] args) {
        try {
            var app = new App();
            app.InitializeComponent();
            CheckLocalBehavior();
            if (args.Contains("--database"))
                CheckDatabase();
            int renderIndex = Array.IndexOf(args, "--render");
            if (renderIndex >= 0)
                RenderPreviews(args[renderIndex + 1]);
            Console.WriteLine($"PASS: {_passed} checks.");
            return 0;
        }
        catch (Exception ex) {
            Console.Error.WriteLine(ex);
            return 1;
        }
    }

    private static void CheckLocalBehavior() {
        var repository = new UserRepository();
        var admin = new UserModel { Id = "TK001", Username = "owner", Role = UserRoles.Admin };
        var staff = new UserModel { Id = "TK002", Username = "staff", Role = UserRoles.Staff };
        var list = new EmployeesViewModel(repository, staff);
        bool editorOpened = false;
        list.EditEmployeeRequested += _ => editorOpened = true;
        list.AddEmployeeCommand.Execute(null);
        list.EditEmployeeCommand.Execute(admin);
        Check(!editorOpened && !list.AddEmployeeCommand.CanExecute(null), "Staff commands reject direct calls");
        var selfList = new EmployeesViewModel(repository, admin);
        Check(!selfList.DeleteEmployeeCommand.CanExecute(admin), "Self-delete command disabled");
        selfList.DeleteEmployeeCommand.Execute(admin);
        Check(selfList.ErrorMessage.Contains("đang đăng nhập"), "Direct self-delete rejected");

        var edit = new EmployeeEditorViewModel(repository, admin, admin);
        Check(!edit.IsRoleEditable, "Own role cannot be edited");
        var create = new EmployeeEditorViewModel(repository, admin);
        Check(create.Role == UserRoles.Staff && create.IsRoleEditable, "New account defaults to Staff");
        create.Password = "abc";
        create.ConfirmPassword = "abd";
        create.SubmitCommand.Execute(null);
        Check(create.ErrorMessage.Contains("trùng khớp"), "Password confirmation validated");
        var staffEditor = new EmployeeEditorViewModel(repository, staff);
        staffEditor.SubmitCommand.Execute(null);
        Check(staffEditor.ErrorMessage.Contains("chủ cửa hàng"), "Staff cannot directly submit editor");

        Throws<ArgumentException>(() => repository.Add(admin.Id, "ab", "abc", UserRoles.Staff), "Short username rejected");
        Throws<ArgumentException>(() => repository.Add(admin.Id, new string('a', 51), "abc", UserRoles.Staff), "Long username rejected");
        Throws<ArgumentException>(() => repository.Add(admin.Id, "valid", "ab", UserRoles.Staff), "Short password rejected");
        Throws<ArgumentException>(() => repository.Add(admin.Id, "valid", new string('a', 73), UserRoles.Staff), "BCrypt byte limit validated");
        Throws<ArgumentException>(() => repository.Add(admin.Id, "valid", "abc", "Other"), "Unknown role rejected");
        Throws<ArgumentException>(() => repository.Update(admin.Id, staff.Id, "valid", "ab", UserRoles.Staff), "Short replacement password rejected");

        var passwordBox = new BindablePasswordBox();
        passwordBox.SetBinding(BindablePasswordBox.PasswordProperty, new Binding(nameof(create.Password)) {
            Source = create, Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
        });
        var inner = (PasswordBox)passwordBox.FindName("BindablePasswordBoxControl");
        inner.Password = "a";
        inner.Password = "abcdef";
        Check(create.Password == "abcdef" && BindingOperations.IsDataBound(passwordBox, BindablePasswordBox.PasswordProperty),
            "Password binding survives repeated typing");
        create.Password = string.Empty;
        Check(inner.Password.Length == 0, "ViewModel clears masked password control");

        var filtered = DemoList(repository, admin);
        filtered.SearchText = "cashier";
        Check(filtered.ResultCount == 1, "Username search");
        filtered.SearchText = "tk003";
        Check(filtered.ResultCount == 1, "Case-insensitive ID search");
        filtered.SearchText = "";
        filtered.SelectedRole = "Chủ";
        Check(filtered.ResultCount == 1, "Admin role filter");
        filtered.SelectedRole = "Nhân viên";
        Check(filtered.ResultCount == 2, "Staff role filter");
        filtered.SearchText = "missing";
        Check(filtered.ResultCount == 0, "Empty search results");

        bool? dialogResult = null;
        create.CloseRequested += result => dialogResult = result;
        create.CancelCommand.Execute(null);
        Check(dialogResult == false, "Cancel closes editor without database access");
        dialogResult = null;
        create.Username = "ab";
        create.Password = "abc";
        create.ConfirmPassword = "abc";
        create.SubmitCommand.Execute(null);
        Check(dialogResult is null && create.Username == "ab" && create.ErrorMessage.Contains("3 đến 50"),
            "Invalid input stays open and preserves input");
        var canceledDelete = DemoList(repository, admin);
        bool confirmationRequested = false;
        canceledDelete.DeleteEmployeeConfirmationRequested += _ => { confirmationRequested = true; return false; };
        canceledDelete.DeleteEmployeeCommand.Execute(staff);
        Check(confirmationRequested && canceledDelete.TotalCount == 3, "Cancel deletion retains list without database access");
    }

    private static void CheckDatabase() {
        // Only fixture rows created by this run are updated/deleted. Never run against production.
        using var connection = new SqlConnection(ConnectionString);
        connection.Open();
        var repository = new UserRepository();
        string prefix = "test_" + Guid.NewGuid().ToString("N")[..12];
        List<string> fixtureIds = [];
        try {
            string ownerId = InsertFixture(connection, prefix + "_owner", UserRoles.Admin);
            fixtureIds.Add(ownerId);
            var owner = repository.Authenticate(prefix + "_owner", "abc")!;
            Check(owner.Id == ownerId && owner.Role == UserRoles.Admin && owner.PasswordHash.Length == 0,
                "Authentication returns identity and role without hash");
            Check(repository.Authenticate(prefix + "_owner", "wrong") is null, "Incorrect password rejected");
            string staffId = repository.Add(ownerId, "  " + prefix + "_staff  ", "abc", UserRoles.Staff);
            fixtureIds.Add(staffId);
            Check(repository.Authenticate(prefix + "_staff", "abc")?.Role == UserRoles.Staff, "Create Staff and trim username");
            string secondOwnerId = repository.Add(ownerId, prefix + "_second", "abc", UserRoles.Admin);
            fixtureIds.Add(secondOwnerId);
            Check(repository.Authenticate(prefix + "_second", "abc")?.Role == UserRoles.Admin, "Create Admin");
            Check(repository.GetAll(ownerId).All(user => user.PasswordHash.Length == 0), "List excludes hashes");

            Throws<SqlException>(() => repository.Add(ownerId, prefix + "_staff", "abc", UserRoles.Staff), "Duplicate username rejected by DB");
            var duplicateEditor = new EmployeeEditorViewModel(repository, owner) {
                Username = prefix + "_staff", Password = "abc", ConfirmPassword = "abc"
            };
            bool duplicateClosed = false;
            duplicateEditor.CloseRequested += _ => duplicateClosed = true;
            duplicateEditor.SubmitCommand.Execute(null);
            Check(!duplicateClosed && duplicateEditor.ErrorMessage.Contains("đã tồn tại")
                && duplicateEditor.Password == "abc", "Duplicate name keeps dialog open with Vietnamese error and input");
            Throws<UnauthorizedAccessException>(() => repository.GetAll(staffId), "Staff list denied");
            Throws<UnauthorizedAccessException>(() => repository.Add(staffId, prefix + "_denied", "abc", UserRoles.Staff), "Staff insert denied");
            Throws<UnauthorizedAccessException>(() => repository.Update(staffId, ownerId, prefix + "_owner", "", UserRoles.Staff), "Staff update denied");
            Throws<UnauthorizedAccessException>(() => repository.Delete(staffId, secondOwnerId), "Staff delete denied");
            Throws<InvalidOperationException>(() => repository.Delete(ownerId, ownerId), "Repository prevents self-delete");
            Throws<InvalidOperationException>(() => repository.Update(ownerId, ownerId, prefix + "_owner", "", UserRoles.Staff), "Repository prevents self-demotion");
            Throws<InvalidOperationException>(() => repository.Delete(ownerId, ownerId.ToLowerInvariant()), "Self-delete check ignores ID casing");
            Throws<InvalidOperationException>(() => repository.Update(ownerId, ownerId.ToLowerInvariant(), prefix + "_owner", "", UserRoles.Staff), "Self-demotion check ignores ID casing");

            repository.Update(ownerId, staffId, prefix + "_renamed", "", UserRoles.Admin);
            Check(repository.Authenticate(prefix + "_renamed", "abc")?.Role == UserRoles.Admin, "Rename, promote, retain password");
            repository.Update(ownerId, staffId, prefix + "_renamed", "new password", UserRoles.Staff);
            Check(repository.Authenticate(prefix + "_renamed", "abc") is null
                && repository.Authenticate(prefix + "_renamed", "new password")?.Role == UserRoles.Staff,
                "Demote and replace password");
            repository.Update(ownerId, secondOwnerId, prefix + "_second", "", UserRoles.Staff);
            Throws<UnauthorizedAccessException>(() => repository.GetAll(secondOwnerId), "Revoked role is read from DB");
            Throws<UnauthorizedAccessException>(() => repository.Add(secondOwnerId, prefix + "_denied", "abc", UserRoles.Staff), "Revoked Admin cannot write");
            var staleUser = new UserModel { Id = secondOwnerId, Role = UserRoles.Admin };
            var staleList = new EmployeesViewModel(repository, staleUser);
            Check(!staleList.Reload() && !staleList.CanManage && staleList.TotalCount == 0, "Revoked access clears UI and disables commands");

            repository.Update(ownerId, ownerId, prefix + "_owner_changed", "changed", UserRoles.Admin);
            repository.EnsureInitialAdmin();
            Check(repository.Authenticate(prefix + "_owner_changed", "changed")?.Id == ownerId,
                "Login bootstrap preserves existing accounts");
            repository.Delete(ownerId, staffId);
            Check(repository.Authenticate(prefix + "_renamed", "new password") is null, "Delete persisted");
            Throws<InvalidOperationException>(() => repository.Update(ownerId, staffId, prefix + "_gone", "", UserRoles.Staff), "Missing update target reported");
            Throws<InvalidOperationException>(() => repository.Delete(ownerId, staffId), "Missing delete target reported");

            var main = new MainViewModel(new UserModel { Id = secondOwnerId, Role = UserRoles.Staff });
            Check(main.NavigationItems.All(item => item.Target != NavigationTarget.Employees), "Staff navigation hides employees");
            var forged = new NavigationItemViewModel("Nhân viên", "", NavigationTarget.Employees);
            main.NavigateCommand.Execute(forged);
            Check(main.CurrentViewModel == main.Dashboard, "Forged navigation cannot open employees");
            var adminMain = new MainViewModel(new UserModel { Id = ownerId, Role = UserRoles.Admin });
            var employeeItem = adminMain.NavigationItems.Single(item => item.Target == NavigationTarget.Employees);
            adminMain.NavigateCommand.Execute(employeeItem);
            Check(adminMain.CurrentViewModel == adminMain.Employees && adminMain.Employees.CanManage, "Admin navigation loads employees");
        }
        finally {
            foreach (string id in fixtureIds) {
                using var cleanup = new SqlCommand("DELETE FROM Users WHERE Id = @id AND Username LIKE @prefix", connection);
                cleanup.Parameters.AddWithValue("@id", id);
                cleanup.Parameters.AddWithValue("@prefix", prefix + "%");
                cleanup.ExecuteNonQuery();
            }
            Console.WriteLine("Fixture accounts cleaned up.");
        }
    }

    private static string InsertFixture(SqlConnection connection, string username, string role) {
        using var command = new SqlCommand("INSERT INTO Users (Username, PasswordHash, Role) OUTPUT INSERTED.Id VALUES (@username, @hash, @role)", connection);
        command.Parameters.AddWithValue("@username", username);
        command.Parameters.AddWithValue("@hash", PasswordHashHelper.HashPassword("abc"));
        command.Parameters.AddWithValue("@role", role);
        return (string)command.ExecuteScalar()!;
    }

    private static EmployeesViewModel DemoList(UserRepository repository, UserModel admin) {
        var list = new EmployeesViewModel(repository, admin);
        var users = (ObservableCollection<UserModel>)list.FilteredUsers.SourceCollection;
        users.Add(admin);
        users.Add(new UserModel { Id = "TK002", Username = "cashier", Role = UserRoles.Staff });
        users.Add(new UserModel { Id = "TK003", Username = "warehouse", Role = UserRoles.Staff });
        return list;
    }

    private static void RenderPreviews(string directory) {
        Directory.CreateDirectory(directory);
        var repository = new UserRepository();
        var admin = new UserModel { Id = "TK001", Username = "owner", Role = UserRoles.Admin };
        var view = new EmployeesView { DataContext = DemoList(repository, admin) };
        SavePreview(view, 772, 680, Path.Combine(directory, "employees.png"));
        var editor = new EmployeeEditorView(new EmployeeEditorViewModel(repository, admin, admin));
        var content = (FrameworkElement)editor.Content;
        content.DataContext = editor.DataContext;
        editor.Content = null;
        SavePreview(content, 432, 454, Path.Combine(directory, "employee-editor.png"));
        SavePreview(content, 512, 634, Path.Combine(directory, "employee-editor-default.png"));
        Check(true, "WPF list and editor rendered at minimum window size");
    }

    private static void SavePreview(FrameworkElement element, int width, int height, string path) {
        element.Measure(new Size(width, height));
        element.Arrange(new Rect(0, 0, width, height));
        element.UpdateLayout();
        element.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Loaded);
        element.InvalidateMeasure();
        element.UpdateLayout();
        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        var background = new DrawingVisual();
        using (var drawing = background.RenderOpen())
            drawing.DrawRectangle((Brush)Application.Current.FindResource("PageBackgroundBrush"), null, new Rect(0, 0, width, height));
        bitmap.Render(background);
        bitmap.Render(element);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = File.Create(path);
        encoder.Save(stream);
    }

    private static void Check(bool condition, string name) {
        if (!condition)
            throw new Exception("FAIL: " + name);
        _passed++;
        Console.WriteLine("PASS: " + name);
    }

    private static void Throws<T>(Action action, string name) where T : Exception {
        try { action(); }
        catch (T) { Check(true, name); return; }
        throw new Exception("FAIL: " + name + " (expected " + typeof(T).Name + ")");
    }
}
