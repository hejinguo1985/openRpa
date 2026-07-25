using System;
using System.Windows;
using System.Windows.Media;
using OpenRPA.Resources;

namespace OpenRPA.Views
{
    public partial class LicenseWindow : Window
    {
        public LicenseWindow(bool canGenerate)
        {
            InitializeComponent();
            GeneratorPanel.Visibility = canGenerate ? Visibility.Visible : Visibility.Collapsed;
            MacAddressText.Text = LicenseService.GetCurrentMacAddress();
            ExpiryDatePicker.SelectedDate = DateTime.Today.AddYears(1);
            LicenseText.Text = Config.local.license ?? string.Empty;
            ShowValidation();
        }

        private void GenerateLicense_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (ExpiryDatePicker.SelectedDate == null)
                    throw new InvalidOperationException(strings.licence_select_expiry);
                LicenseText.Text = LicenseService.Generate(MacAddressText.Text, ExpiryDatePicker.SelectedDate.Value);
                ValidationMessage.Text = strings.licence_generated;
                ValidationMessage.Foreground = Brushes.ForestGreen;
            }
            catch (Exception ex)
            {
                ValidationMessage.Text = ex.Message;
                ValidationMessage.Foreground = Brushes.Firebrick;
            }
        }

        private void ApplyLicense_Click(object sender, RoutedEventArgs e)
        {
            var license = LicenseText.Text.Trim();
            Config.local.license = license;
            var result = LicenseService.Check(license, out var expiresOn);
            if (result != LicenseCheckResult.Valid)
            {
                ValidationMessage.Text = LicenseService.Describe(result, expiresOn);
                ValidationMessage.Foreground = Brushes.Firebrick;
                return;
            }

            Config.Save();
            ValidationMessage.Text = LicenseService.Describe(result, expiresOn);
            ValidationMessage.Foreground = Brushes.ForestGreen;
            DialogResult = true;
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void ShowValidation()
        {
            var result = LicenseService.Check(Config.local.license, out var expiresOn);
            ValidationMessage.Text = LicenseService.Describe(result, expiresOn);
            ValidationMessage.Foreground = result == LicenseCheckResult.Valid ? Brushes.ForestGreen : Brushes.Firebrick;
        }
    }
}
