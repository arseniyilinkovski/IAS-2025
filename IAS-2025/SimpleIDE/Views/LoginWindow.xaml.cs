using System.Windows;
using SimpleIDE.ViewModels;

namespace SimpleIDE.Views
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();

            var vm = DataContext as LoginViewModel;
            if (vm != null)
            {
                PasswordBox.PasswordChanged += (s, e) =>
                {
                    vm.Password = PasswordBox.Password;
                };
            }
        }
    }
}