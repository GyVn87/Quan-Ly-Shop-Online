using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Input;
using Quan_Ly_Shop_Online.Services;

namespace Quan_Ly_Shop_Online.ViewModels;

public class ProductImagesViewModel : ViewModelBase {
    private string _errorMessage = string.Empty;
    public ProductImagesViewModel(IEnumerable<string>? paths = null) {
        ImagePaths = new ObservableCollection<string>(paths ?? []);
        ImagePaths.CollectionChanged += (_, _) => {
            OnPropertyChanged(nameof(EmptyImageSlots));
            CommandManager.InvalidateRequerySuggested();
        };
        SelectImagesCommand = new RelayCommand(_ => SelectImagesRequested?.Invoke(this, EventArgs.Empty),
            _ => ImagePaths.Count < ProductImageStorage.MaximumImageCount);
        RemoveImageCommand = new RelayCommand(parameter => {
            if (parameter is string path) {
                ImagePaths.Remove(path);
                ErrorMessage = string.Empty;
                CommandManager.InvalidateRequerySuggested();
            }
        }, parameter => parameter is string);
    }

    public ObservableCollection<string> ImagePaths { get; }
    public IEnumerable<int> EmptyImageSlots => Enumerable.Range(ImagePaths.Count,
        Math.Max(0, ProductImageStorage.MaximumImageCount - ImagePaths.Count));
    public event EventHandler? SelectImagesRequested;
    public ICommand SelectImagesCommand { get; }
    public ICommand RemoveImageCommand { get; }
    public string ErrorMessage {
        get => _errorMessage;
        private set { _errorMessage = value; OnPropertyChanged(); }
    }

    public void AddImages(IEnumerable<string> paths) {
        var combined = ImagePaths.Concat(paths).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        try {
            ProductImageStorage.Validate(combined);
            ImagePaths.Clear();
            foreach (string path in combined)
                ImagePaths.Add(path);
            ErrorMessage = string.Empty;
            CommandManager.InvalidateRequerySuggested();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException) {
            ErrorMessage = ex.Message;
        }
    }
}
