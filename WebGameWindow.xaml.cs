using Microsoft.Web.WebView2.Core;
using System;
using System.Diagnostics;
using System.Windows;

namespace LabaPYAT
{
    public partial class WebGameWindow : Window
    {
        private string gameUrl;
        private bool initialized = false;

        public WebGameWindow(string title, string url)
        {
            InitializeComponent();
            this.Title = title;
            this.gameUrl = url;

            Loaded += async (_, _) =>
            {
                if (initialized) return;
                try
                {
                    await Browser.EnsureCoreWebView2Async();
                    Browser.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
                    Browser.CoreWebView2.Settings.IsStatusBarEnabled = false;
                    Browser.CoreWebView2.Settings.AreDevToolsEnabled = false;

                    Browser.CoreWebView2.Navigate(gameUrl);
                    initialized = true;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("WebView2 не запустился: " + ex.Message);
                }
            };
        }

        private void Reload_Click(object sender, RoutedEventArgs e) => Browser.CoreWebView2?.Reload();

        private void OpenExternal_Click(object sender, RoutedEventArgs e)
            => Process.Start(new ProcessStartInfo(gameUrl) { UseShellExecute = true });

        private void Close_Click(object sender, RoutedEventArgs e) => Close();
    }
}