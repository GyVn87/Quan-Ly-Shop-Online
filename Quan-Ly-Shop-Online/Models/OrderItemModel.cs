using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Quan_Ly_Shop_Online.Models {
    public class OrderItemModel : INotifyPropertyChanged {
        private int _quantity;

        public OrderModel? Order { get; set; }
        public ProductModel? Product { get; set; }
        public int Quantity {
            get => _quantity;
            set {
                if (_quantity == value)
                    return;

                _quantity = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(LineTotal));
            }
        }
        public string OrderId => Order?.Id ?? string.Empty;
        public string ProductId => Product?.Id ?? string.Empty;
        public int LineTotal => Quantity * (Product?.Price ?? 0);

        public event PropertyChangedEventHandler? PropertyChanged;
        public void OnPropertyChanged([CallerMemberName] string? propertyName = null) {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
