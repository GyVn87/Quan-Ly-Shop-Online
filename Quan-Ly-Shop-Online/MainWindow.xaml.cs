using System.Windows;
using Quan_Ly_Shop_Online.Models;
using Quan_Ly_Shop_Online.ViewModels;

namespace Quan_Ly_Shop_Online {
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window {
        public MainWindow(UserModel currentUser) {
            InitializeComponent();
            DataContext = new MainViewModel(currentUser);
        }
    }
}
