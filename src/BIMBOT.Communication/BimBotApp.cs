using Autodesk.Revit.UI;
using Autodesk.Revit.DB;
using System;
using System.Reflection;
using Revit.Async;
using GABIM.Arquitectura.Mcp;
using System.Threading.Tasks;

namespace BIMBOT.Communication
{
    public class BimBotApp : IExternalApplication
    {
        private static GabimMcpServer _mcpServer;
        private static bool _isStarted = false;

        public Result OnStartup(UIControlledApplication application)
        {
            // Inicialización de bajo nivel para máxima velocidad
            RevitTask.Initialize(application);

            // Crear Pestaña BIM-BOT (Nativa .NET 8)
            string tabName = "BIM-BOT";
            try { application.CreateRibbonTab(tabName); } catch { }

            RibbonPanel panel = application.CreateRibbonPanel(tabName, "BIM-BOT Engine");
            string assemblyPath = Assembly.GetExecutingAssembly().Location;

            // Botón de Inicio Ultrarrápido
            PushButtonData startBtn = new PushButtonData(
                "StartBimBotCore",
                "ACTIVAR\nBIM-BOT",
                assemblyPath,
                "BIMBOT.Communication.Commands.StartServerCommand"
            );
            
            PushButton btn = panel.AddItem(startBtn) as PushButton;
            btn.ToolTip = "Activa el puente de comunicación .NET 8 con el Orquestador Rust.\nCreador: Sebastian Ch.";

            return Result.Succeeded;
        }

        public Result OnShutdown(UIControlledApplication application)
        {
            _mcpServer?.StopAsync();
            return Result.Succeeded;
        }

        public static async Task ToggleServer()
        {
            if (!_isStarted)
            {
                _mcpServer = new GabimMcpServer(5000);
                await _mcpServer.StartAsync();
                _isStarted = true;
            }
            else
            {
                await _mcpServer.StopAsync();
                _isStarted = false;
            }
        }
    }
}

namespace BIMBOT.Communication.Commands
{
    [Autodesk.Revit.Attributes.Transaction(Autodesk.Revit.Attributes.TransactionMode.Manual)]
    public class StartServerCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            Task.Run(async () => await BimBotApp.ToggleServer());
            TaskDialog.Show("BIM-BOT", "Motor de comunicación .NET 8 activado.\n\nSincronizando con Rust en puerto 5000...");
            return Result.Succeeded;
        }
    }
}
