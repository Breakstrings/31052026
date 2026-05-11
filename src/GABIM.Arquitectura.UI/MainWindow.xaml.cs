using System;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Media.Animation;

namespace GABIM.Arquitectura.UI
{
    public partial class MainWindow : Window
    {
        private static readonly HttpClient _http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        private const string RevitMcpUrl  = "http://localhost:5000/health";
        private const string RustOrcUrl   = "https://localhost:8665/health";
        private const string SyncDatumsUrl = "http://localhost:5000/sync_datums";
        private const string PqsPipelineUrl = "https://localhost:8665/api/orchestrate/datums";

        public MainWindow()
        {
            InitializeComponent();
            // Bypass auto-SSL validation for self-signed cert on Rust server
            System.Net.ServicePointManager.ServerCertificateValidationCallback = (s, cert, chain, err) => true;
            Log("🟡 BIM-BOT iniciado. Verificando servicios...", "#AAAACC");
            _ = CheckAllAsync();
        }

        // ── Check both servers ─────────────────────────────────────────────
        private async System.Threading.Tasks.Task CheckAllAsync()
        {
            BtnConnect.IsEnabled = false;
            await CheckEndpoint(RevitMcpUrl,  DotRevit, StatusRevit,  "MCP Revit");
            await CheckEndpoint(RustOrcUrl,   DotRust,  StatusRust,   "Rust Orquestador");
            BtnConnect.IsEnabled = true;
        }

        private async System.Threading.Tasks.Task CheckEndpoint(
            string url, Ellipse dot, TextBlock label, string name)
        {
            try
            {
                var resp = await _http.GetAsync(url);
                if (resp.IsSuccessStatusCode)
                {
                    SetOnline(dot, label, "Online");
                    Log($"✅ {name} activo ({url})", "#4CFF99");
                }
                else
                {
                    SetOffline(dot, label, $"HTTP {(int)resp.StatusCode}");
                    Log($"⚠️ {name} respondió con error {(int)resp.StatusCode}", "#FFB74D");
                }
            }
            catch
            {
                SetOffline(dot, label, "Offline");
                Log($"❌ {name} no alcanzable ({url})", "#FF5252");
            }
        }

        // ── Verify button ─────────────────────────────────────────────────
        private async void BtnConnect_Click(object sender, RoutedEventArgs e)
        {
            Log("─────────────────────────────", "#333355");
            await CheckAllAsync();
        }

        // ── Sync Datums → Revit ───────────────────────────────────────────
        private async void BtnSync_Click(object sender, RoutedEventArgs e)
        {
            BtnSync.IsEnabled = false;
            Log("⬆ Iniciando sincronización Grillas/Niveles → Revit...", "#4F6EF7");
            try
            {
                var resp = await _http.GetAsync(SyncDatumsUrl);
                var body = await resp.Content.ReadAsStringAsync();
                if (resp.IsSuccessStatusCode)
                    Log($"✅ Sync completado: {body}", "#4CFF99");
                else
                    Log($"❌ Sync falló (HTTP {(int)resp.StatusCode}): {body}", "#FF5252");
            }
            catch (Exception ex)
            {
                Log($"❌ Error de conexión: {ex.Message}", "#FF5252");
            }
            BtnSync.IsEnabled = true;
        }

        // ── Run PQS ETL Pipeline ──────────────────────────────────────────
        private async void BtnPqs_Click(object sender, RoutedEventArgs e)
        {
            BtnPqs.IsEnabled = false;
            Log("⬡ Iniciando Pipeline ETL PQS (grillas-niveles.json)...", "#7B52F0");
            try
            {
                var resp = await _http.PostAsync(PqsPipelineUrl, null);
                var body = await resp.Content.ReadAsStringAsync();
                if (resp.IsSuccessStatusCode)
                {
                    Log($"✅ Pipeline PQS completado: {body}", "#4CFF99");
                    UpdatePqsDisplay(body);
                }
                else
                    Log($"❌ Pipeline PQS falló: {body}", "#FF5252");
            }
            catch (Exception ex)
            {
                Log($"❌ Error de conexión con Rust: {ex.Message}", "#FF5252");
            }
            BtnPqs.IsEnabled = true;
        }

        // ── Helpers ────────────────────────────────────────────────────────
        private void SetOnline(Ellipse dot, TextBlock label, string text)
        {
            Dispatcher.Invoke(() =>
            {
                dot.Fill = new SolidColorBrush(Color.FromRgb(39, 174, 96));
                label.Text = text;
                label.Foreground = new SolidColorBrush(Color.FromRgb(200, 255, 220));
            });
        }

        private void SetOffline(Ellipse dot, TextBlock label, string text)
        {
            Dispatcher.Invoke(() =>
            {
                dot.Fill = new SolidColorBrush(Color.FromRgb(180, 50, 50));
                label.Text = text;
                label.Foreground = new SolidColorBrush(Color.FromRgb(255, 130, 130));
            });
        }

        private void Log(string message, string hexColor = "#AAAACC")
        {
            Dispatcher.Invoke(() =>
            {
                var time = DateTime.Now.ToString("HH:mm:ss");
                var tb = new TextBlock
                {
                    Text = $"[{time}] {message}",
                    Foreground = new SolidColorBrush((Color)System.Windows.Media.ColorConverter.ConvertFromString(hexColor)),
                    FontSize = 11,
                    FontFamily = new FontFamily("Consolas"),
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 1, 0, 1)
                };
                LogPanel.Children.Add(tb);
                LogScroller.ScrollToEnd();

                // Keep only last 50 log entries
                while (LogPanel.Children.Count > 50)
                    LogPanel.Children.RemoveAt(0);
            });
        }

        private void UpdatePqsDisplay(string json)
        {
            try
            {
                // Quick parse for "processed" count without full JSON library
                var match = System.Text.RegularExpressions.Regex.Match(json, @"""processed"":(\d+)");
                if (match.Success)
                {
                    Dispatcher.Invoke(() =>
                    {
                        PqsCount.Text = match.Groups[1].Value;
                        PqsStatus.Text = $"pqs_datums · {match.Groups[1].Value} elementos";
                    });
                }
            }
            catch { /* silently ignore parse errors */ }
        }
    }
}
