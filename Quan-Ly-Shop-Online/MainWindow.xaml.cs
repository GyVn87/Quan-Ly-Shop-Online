using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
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
