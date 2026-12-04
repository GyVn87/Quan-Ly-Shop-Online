using System;
using System.Collections.Generic;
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

namespace Quan_Ly_Shop_Online.CustomControls {
    /// <summary>
    /// Interaction logic for BindablePasswordBox.xaml
    /// </summary>
    public partial class BindablePasswordBox : UserControl {
        // Fields
        public static readonly DependencyProperty PasswordProperty =
            DependencyProperty.Register(
                nameof(Password),
                typeof(string),
                typeof(BindablePasswordBox),
                new PropertyMetadata(string.Empty, OnPasswordChanged)
            );

        // Properties
        public string Password {
            get => (string)GetValue(PasswordProperty);
            set => SetValue(PasswordProperty, value);
        }

        // Constructors
        public BindablePasswordBox() {
            InitializeComponent();
        }

        private void OnPasswordChange(object sender, RoutedEventArgs e) {
            SetCurrentValue(PasswordProperty, BindablePasswordBoxControl.Password);
        }

        private static void OnPasswordChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e) {
            var control = (BindablePasswordBox)sender;
            if (control.BindablePasswordBoxControl is not null
                && control.BindablePasswordBoxControl.Password != (string)e.NewValue) {
                control.BindablePasswordBoxControl.Password = (string)e.NewValue;
            }
        }
    }
}
