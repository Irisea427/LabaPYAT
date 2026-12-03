using Microsoft.Web.WebView2.Core;
using System;
using System.Diagnostics;
using System.Windows;

namespace LabaPYAT
{
    public partial class SubwayWindow : Window
    {
        private const string SubwayUrl = "https://poki.com/ru/g/subway-surfers";
        private bool initialized = false;

        public SubwayWindow()
        {
            InitializeComponent();
            Loaded += async (_, _) =>
            {
                if (initialized) return;
                try
                {
                    await Browser.EnsureCoreWebView2Async();
                    Browser.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
                    Browser.CoreWebView2.Settings.IsStatusBarEnabled = false;
                    Browser.CoreWebView2.Settings.AreDevToolsEnabled = false;

                    // === Обрезка интерфейса Poki (экспериментально) ===
                    string hideUiCss = @"
                        <style>
                            header, footer, nav,
                            [class*='header'], [class*='footer'], [class*='sidebar'],
                            [class*='navigation'], [class*='menu'], [class*='cookie'],
                            [id*='header'], [id*='footer'], [id*='sidebar'] {
                                display: none !important;
                            }
                            body { overflow: hidden !important; }
                        </style>";
                    await Browser.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(hideUiCss);

                    Browser.CoreWebView2.Navigate(SubwayUrl);
                    initialized = true;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("WebView2 не запустился: " + ex.Message);
                }
            };
        }

        private void Reload_Click(object sender, RoutedEventArgs e)
            => Browser.CoreWebView2?.Reload();

        private void OpenExternal_Click(object sender, RoutedEventArgs e)
            => Process.Start(new ProcessStartInfo(SubwayUrl) { UseShellExecute = true });

        private void Close_Click(object sender, RoutedEventArgs e)
            => Close();
    }
}