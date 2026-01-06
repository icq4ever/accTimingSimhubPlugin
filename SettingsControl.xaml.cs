using AccTimingPlugin.Models;
using AccTimingPlugin.Services;
using Newtonsoft.Json;
using System;
using System.Windows;
using System.Windows.Controls;

namespace AccTimingPlugin
{
    public partial class SettingsControl : UserControl
    {
        public AccTimingPlugin Plugin { get; }

        public SettingsControl()
        {
            InitializeComponent();
        }

        public SettingsControl(AccTimingPlugin plugin) : this()
        {
            this.Plugin = plugin;
            this.DataContext = plugin.Settings;

            // Initialize controls
            ServerUrlTextBox.Text = plugin.Settings.ServerUrl;
            ApiKeyPasswordBox.Password = plugin.Settings.ApiKey;
            ApiKeyTextBox.Text = plugin.Settings.ApiKey;
            EnableAutoUploadCheckBox.IsChecked = plugin.Settings.EnableAutoUpload;
            UploadInvalidLapsCheckBox.IsChecked = plugin.Settings.UploadInvalidLaps;

            UpdateJsonPreview();
        }

        private bool _isApiKeyVisible = false;

        private void ShowApiKey_Click(object sender, RoutedEventArgs e)
        {
            _isApiKeyVisible = !_isApiKeyVisible;

            if (_isApiKeyVisible)
            {
                ApiKeyTextBox.Text = ApiKeyPasswordBox.Password;
                ApiKeyPasswordBox.Visibility = Visibility.Collapsed;
                ApiKeyTextBox.Visibility = Visibility.Visible;
                ShowApiKeyButton.Content = "Hide";
            }
            else
            {
                ApiKeyPasswordBox.Password = ApiKeyTextBox.Text;
                ApiKeyPasswordBox.Visibility = Visibility.Visible;
                ApiKeyTextBox.Visibility = Visibility.Collapsed;
                ShowApiKeyButton.Content = "Show";
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            var apiKey = _isApiKeyVisible ? ApiKeyTextBox.Text : ApiKeyPasswordBox.Password;

            Plugin.Settings.ServerUrl = ServerUrlTextBox.Text?.Trim() ?? "";
            Plugin.Settings.ApiKey = apiKey?.Trim() ?? "";
            Plugin.Settings.EnableAutoUpload = EnableAutoUploadCheckBox.IsChecked ?? true;
            Plugin.Settings.UploadInvalidLaps = UploadInvalidLapsCheckBox.IsChecked ?? false;

            Plugin.UpdateSettings();

            StatusText.Text = "Settings saved successfully!";
            StatusText.Foreground = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(16, 124, 16));
        }

        private async void TestConnection_Click(object sender, RoutedEventArgs e)
        {
            var apiKey = _isApiKeyVisible ? ApiKeyTextBox.Text : ApiKeyPasswordBox.Password;
            var serverUrl = ServerUrlTextBox.Text?.Trim();

            if (string.IsNullOrWhiteSpace(serverUrl))
            {
                StatusText.Text = "Please enter a server URL";
                StatusText.Foreground = new System.Windows.Media.SolidColorBrush(
                    System.Windows.Media.Color.FromRgb(200, 60, 60));
                return;
            }

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                StatusText.Text = "Please enter an API key";
                StatusText.Foreground = new System.Windows.Media.SolidColorBrush(
                    System.Windows.Media.Color.FromRgb(200, 60, 60));
                return;
            }

            TestConnectionButton.IsEnabled = false;
            TestConnectionButton.Content = "Testing...";
            StatusText.Text = "Testing connection...";
            StatusText.Foreground = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(150, 150, 150));

            try
            {
                var testService = new LapDataService();
                testService.Configure(serverUrl, apiKey);

                var success = await testService.TestConnectionAsync();
                testService.Dispose();

                if (success)
                {
                    StatusText.Text = "Connection successful!";
                    StatusText.Foreground = new System.Windows.Media.SolidColorBrush(
                        System.Windows.Media.Color.FromRgb(16, 124, 16));
                }
                else
                {
                    StatusText.Text = "Connection failed. Check URL and API key.";
                    StatusText.Foreground = new System.Windows.Media.SolidColorBrush(
                        System.Windows.Media.Color.FromRgb(200, 60, 60));
                }
            }
            catch (Exception ex)
            {
                StatusText.Text = $"Error: {ex.Message}";
                StatusText.Foreground = new System.Windows.Media.SolidColorBrush(
                    System.Windows.Media.Color.FromRgb(200, 60, 60));
            }
            finally
            {
                TestConnectionButton.IsEnabled = true;
                TestConnectionButton.Content = "Test Connection";
            }
        }

        private void UpdateJsonPreview()
        {
            var sampleData = new LapData
            {
                TrackName = "monza",
                CarModel = "porsche_991ii_gt3_r",
                SessionType = "Practice",
                DriverName = "Driver Name",
                Lap = new LapInfo
                {
                    LapNumber = 5,
                    LaptimeMs = 108234,
                    Sector1Ms = 28456,
                    Sector2Ms = 37891,
                    Sector3Ms = 41887,
                    IsValid = true
                },
                Conditions = new ConditionsData
                {
                    AirTemp = 24.5,
                    TrackTemp = 32.1,
                    IsWet = false
                },
                Timestamp = DateTime.UtcNow.ToString("o")
            };

            var json = JsonConvert.SerializeObject(sampleData, Formatting.Indented);
            JsonPreviewText.Text = json;
        }
    }
}
