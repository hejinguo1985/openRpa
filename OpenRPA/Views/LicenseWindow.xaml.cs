using System;
using System.Windows;
using System.Windows.Media;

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
            LicenseText.Text = Config.local.license;
            ShowValidation();
        }

        private void GenerateLicense_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (ExpiryDatePicker.SelectedDate == null) throw new InvalidOperationException("Select an expiry date.");
                LicenseText.Text = LicenseService.Generate(MacAddressText.Text, ExpiryDatePicker.SelectedDate.Value);
                ValidationMessage.Text = "Licence generated. Copy it to the target machine or apply it here.";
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
            Config.local.license = LicenseText.Text.Trim();
            if (!LicenseService.TryGetLicenseExpiry(out var expiresOn))
            {
                ValidationMessage.Text = "The licence is invalid for this device or has expired.";
                ValidationMessage.Foreground = Brushes.Firebrick;
                return;
            }

            Config.Save();
            ValidationMessage.Text = "Licence valid until " + expiresOn.ToString("yyyy-MM-dd") + ".";
            ValidationMessage.Foreground = Brushes.ForestGreen;
            DialogResult = true;
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void ShowValidation()
        {
            if (LicenseService.TryGetLicenseExpiry(out var expiresOn))
            {
                ValidationMessage.Text = "Licence valid until " + expiresOn.ToString("yyyy-MM-dd") + ".";
                ValidationMessage.Foreground = Brushes.ForestGreen;
            }
            else
            {
                ValidationMessage.Text = "No valid licence is installed for this device.";
                ValidationMessage.Foreground = Brushes.Firebrick;
            }
        }
    }
}
