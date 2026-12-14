using System.IO;
using System.Text.Json;
using System.Windows.Media.Imaging;

namespace Quan_Ly_Shop_Online.Services;

public static class ProductImageStorage {
    public const int MaximumImageCount = 3;
    public const long MaximumTotalSize = 5 * 1024 * 1024;
    public static string RootDirectory { get; } = FindRootDirectory();

    private static string FindRootDirectory() {
        // Khi chạy từ bin, tìm thư mục project để Images nằm ngang cấp Assets.
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory); directory != null; directory = directory.Parent) {
            if (File.Exists(Path.Combine(directory.FullName, "Quan-Ly-Shop-Online.csproj")))
                return directory.FullName;
        }

        // Bản publish không có source: lưu Images bên cạnh tệp chạy.
        return AppContext.BaseDirectory;
    }

    public static void Validate(IReadOnlyCollection<string> paths) {
        if (paths.Count > MaximumImageCount)
            throw new InvalidOperationException("Mỗi sản phẩm chỉ được có tối đa 3 ảnh.");

        long totalSize = 0;
        foreach (string path in paths) {
            string extension = Path.GetExtension(path).ToLowerInvariant();
            if (extension is not (".jpg" or ".jpeg" or ".png"))
                throw new InvalidOperationException("Vui lòng chọn ảnh JPG hoặc PNG.");
            totalSize += new FileInfo(path).Length;
            if (totalSize > MaximumTotalSize)
                throw new InvalidOperationException("Tổng dung lượng ảnh của một sản phẩm không được vượt quá 5 MB.");
            _ = LoadPreview(path) ?? throw new InvalidOperationException("Tệp ảnh không hợp lệ hoặc không đọc được.");
        }
    }

    public static BitmapSource? LoadPreview(string path) {
        try {
            using var stream = File.OpenRead(path);
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.DecodePixelWidth = 400;
            bitmap.StreamSource = stream;
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException or System.IO.FileFormatException) {
            return null;
        }
    }

    public static string ResolvePath(string relativePath) {
        string fullPath = Path.GetFullPath(Path.Combine(RootDirectory, relativePath));
        string productsDirectory = Path.Combine(RootDirectory, "Images", "Products") + Path.DirectorySeparatorChar;
        if (!fullPath.StartsWith(productsDirectory, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Đường dẫn ảnh sản phẩm không hợp lệ.");
        return fullPath;
    }

    public static List<string> ReadPaths(string? value) => string.IsNullOrWhiteSpace(value)
        ? [] : JsonSerializer.Deserialize<List<string>>(value) ?? [];

    public static List<string> CopyImages(string productId, IReadOnlyCollection<string> sources, List<string> createdPaths) {
        Validate(sources);
        if (productId.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || productId.Contains('.') || string.IsNullOrWhiteSpace(productId))
            throw new InvalidOperationException("Mã sản phẩm không hợp lệ.");
        List<string> result = [];
        foreach (string source in sources) {
            string relative = $"Images/Products/{productId}/{Guid.NewGuid():N}{Path.GetExtension(source).ToLowerInvariant()}";
            string destination = ResolvePath(relative);
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            createdPaths.Add(relative);
            File.Copy(source, destination);
            result.Add(relative);
        }
        // Kiểm tra lại bản sao để phát hiện tệp nguồn thay đổi trong lúc lưu.
        Validate(result.Select(ResolvePath).ToList());
        return result;
    }

    public static void DeleteImages(IEnumerable<string> paths) {
        foreach (string path in paths) {
            try {
                string fullPath = ResolvePath(path);
                File.Delete(fullPath);
                string directory = Path.GetDirectoryName(fullPath)!;
                if (Directory.Exists(directory) && !Directory.EnumerateFileSystemEntries(directory).Any())
                    Directory.Delete(directory);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException) {
                System.Diagnostics.Debug.WriteLine($"Không thể dọn ảnh {path}: {ex.Message}");
            }
        }
    }
}
