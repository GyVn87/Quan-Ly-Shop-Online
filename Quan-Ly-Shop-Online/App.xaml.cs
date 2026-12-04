using Microsoft.Extensions.Configuration;
using Quan_Ly_Shop_Online.Data;
using System.Windows;

namespace Quan_Ly_Shop_Online {
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application {
        protected override void OnStartup(StartupEventArgs e) {
            base.OnStartup(e);

            var configuration = new ConfigurationBuilder()
                .AddJsonFile("appsettings.json")
                .Build();

            string? connectionString = configuration.GetConnectionString("DefaultConnection");
            DatabaseHelper.Initialize(connectionString);
        }
    }

}
