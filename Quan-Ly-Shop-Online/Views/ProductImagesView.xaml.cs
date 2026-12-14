using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using Quan_Ly_Shop_Online.ViewModels;

namespace Quan_Ly_Shop_Online.Views;

public partial class ProductImagesView : UserControl {
    public ProductImagesView() {
        InitializeComponent();
        Loaded += (_, _) => Subscribe(true);
        Unloaded += (_, _) => Subscribe(false);
        DataContextChanged += (_, e) => {
            if (e.OldValue is ProductImagesViewModel previous)
                previous.SelectImagesRequested -= SelectImages;
            if (IsLoaded)
                Subscribe(true);
        };
    }

    private void Subscribe(bool subscribe) {
        if (DataContext is not ProductImagesViewModel viewModel)
            return;
        viewModel.SelectImagesRequested -= SelectImages;
        if (subscribe)
            viewModel.SelectImagesRequested += SelectImages;
    }

    private void SelectImages(object? sender, EventArgs e) {
        var dialog = new OpenFileDialog {
            Title = "Chọn ảnh sản phẩm", Filter = "Hình ảnh JPG, PNG|*.jpg;*.jpeg;*.png", Multiselect = true
        };
        if (dialog.ShowDialog(Window.GetWindow(this)) == true && sender is ProductImagesViewModel viewModel)
            viewModel.AddImages(dialog.FileNames);
    }
}
