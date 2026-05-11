using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System.Threading.Tasks;
using GABIM.Arquitectura.Mcp;
using System;

namespace GABIM.Arquitectura.App
{
    [Transaction(TransactionMode.Manual)]
    public class CommandStartStopMCP : IExternalCommand
    {
        private static GabimMcpServer _server;
        private static bool _isRunning = false;

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            try
            {
                if (_isRunning)
                {
                    // Detener de forma asíncrona sin bloquear
                    _isRunning = false;
                    Task.Run(async () => await _server?.StopAsync());
                    TaskDialog.Show("BIM-BOT", "Deteniendo servidor MCP...");
                }
                else
                {
                    // Iniciar de forma asíncrona y liberar Revit inmediatamente
                    // Veredicto Arquitectónico: Crear ExternalEvent DEBE hacerse en el hilo STA (aquí)
                    var handler = new GABIM.Arquitectura.App.Grpc.SincronizadorDatumHandler();
                    var externalEvent = ExternalEvent.Create(handler);

                    _server = new GabimMcpServer(5000, externalEvent, handler);
                    _isRunning = true;
                    
                    Task.Run(async () => 
                    {
                        try { await _server.StartAsync(); }
                        catch (Exception ex) { _isRunning = false; }
                    });

                    TaskDialog.Show("BIM-BOT", "Lanzando servidor BIM-BOT en puerto 5000.\n\nRevit permanecerá fluido.\nCreador: Sebastian Ch.");
                }
            }
            catch (Exception ex)
            {
                TaskDialog.Show("Error BIM-BOT", "Error al gestionar el servidor: " + ex.Message);
                return Result.Failed;
            }

            return Result.Succeeded;
        }
    }
}
