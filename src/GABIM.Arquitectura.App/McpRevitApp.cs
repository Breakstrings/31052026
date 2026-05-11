using Autodesk.Revit.UI;
using Autodesk.Revit.DB;
using System;
using System.Reflection;
using GABIM.Arquitectura.UI;
using GABIM.Arquitectura.Mcp;
using Revit.Async;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using System.Windows.Media;

namespace GABIM.Arquitectura.App
{
    public class BimBotOrchestratorApp : IExternalApplication
    {
        public Result OnStartup(UIControlledApplication application)
        {
            RevitTask.Initialize(application);

            string tabName = "BIM-BOT";
            try { application.CreateRibbonTab(tabName); } catch { }

            RibbonPanel panel = application.CreateRibbonPanel(tabName, "Control MCP");

            string assemblyPath = Assembly.GetExecutingAssembly().Location;

            // Botón Iniciar/Detener
            PushButtonData startStopData = new PushButtonData(
                "StartStopMCP",
                "Iniciar MCP",
                assemblyPath,
                "GABIM.Arquitectura.App.CommandStartStopMCP"
            );
            PushButton btnStartStop = panel.AddItem(startStopData) as PushButton;
            btnStartStop.ToolTip = "Arranca o detiene el servidor MCP (Kestrel, puerto 5000)\nCreador: Sebastian Ch.";
            btnStartStop.LargeImage = GetSolidColorImage(Colors.LimeGreen);

            // Botón Monitor
            PushButtonData monitorData = new PushButtonData(
                "OpenMCPScreen",
                "Monitor MCP",
                assemblyPath,
                "GABIM.Arquitectura.App.CommandOpenBimBotUI"
            );
            PushButton btnMonitor = panel.AddItem(monitorData) as PushButton;
            btnMonitor.ToolTip = "Abre la ventana de supervisión del MCP\nBachue Ingeniería";
            btnMonitor.LargeImage = GetSolidColorImage(Colors.DodgerBlue);

            return Result.Succeeded;
        }

        private BitmapSource GetSolidColorImage(System.Windows.Media.Color color)
        {
            int width = 32;
            int height = 32;
            int dpiX = 96;
            int dpiY = 96;
            var pixelFormat = PixelFormats.Bgra32;
            int bytesPerPixel = (pixelFormat.BitsPerPixel + 7) / 8;
            int stride = width * bytesPerPixel;
            byte[] pixels = new byte[height * stride];

            for (int i = 0; i < pixels.Length; i += 4)
            {
                pixels[i] = color.B;
                pixels[i + 1] = color.G;
                pixels[i + 2] = color.R;
                pixels[i + 3] = color.A;
            }

            return BitmapSource.Create(width, height, dpiX, dpiY, pixelFormat, null, pixels, stride);
        }

        public Result OnShutdown(UIControlledApplication application)
        {
            return Result.Succeeded;
        }
    }

    [Autodesk.Revit.Attributes.Transaction(Autodesk.Revit.Attributes.TransactionMode.Manual)]
    public class CommandOpenBimBotUI : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            MainWindow window = new MainWindow();
            window.Title = "BIM-BOT Monitor - Sebastian Ch.";
            window.Show();
            return Result.Succeeded;
        }
    }
}
