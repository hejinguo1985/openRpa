using System;
using System.Windows;
using OpenRPA.Resources;

namespace OpenRPA.Views
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
            ServerUrlText.Text = string.Format(strings.login_server, Config.local.wsurl);
            UsernameText.Text = Config.local.username ?? string.Empty;
            UsernameText.Focus();
        }

        private void Login_Click(object sender, RoutedEventArgs e)
        {
            var username = UsernameText.Text?.Trim();
            if (string.IsNullOrEmpty(username))
            {
                MessageBox.Show(strings.login_username_required, strings.login_title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (string.IsNullOrEmpty(PasswordText.Password))
            {
                MessageBox.Show(strings.login_password_required, strings.login_title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Config.local.username = username;
            Config.local.unsafepassword = PasswordText.Password;
            Config.local.password = Config.local.ProtectString(PasswordText.Password);
            Config.Save();
            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
