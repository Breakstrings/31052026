using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Threading.Tasks;
using GABIM.Arquitectura.Mcp.Services.Grpc;
using GABIM.Arquitectura.Mcp.Hubs;
using Autodesk.Revit.UI;
using Revit.Async;

namespace GABIM.Arquitectura.Mcp
{
    public class GabimMcpServer
    {
        private IHost? _host;
        private readonly int _port;
        private readonly ExternalEvent? _externalEvent;
        private readonly IDatumBatchHandler? _datumHandler;

        public GabimMcpServer(int port = 5000, 
                              ExternalEvent? externalEvent = null, 
                              IDatumBatchHandler? datumHandler = null)
        {
            _port = port;
            _externalEvent = externalEvent;
            _datumHandler = datumHandler;
        }

        public async Task StartAsync()
        {
            _host = Host.CreateDefaultBuilder()
                .ConfigureWebHostDefaults(webBuilder =>
                {
                    webBuilder.UseKestrel(options =>
                    {
                        options.ListenAnyIP(_port, listenOptions =>
                        {
                            listenOptions.Protocols = HttpProtocols.Http2;
                        });
                    });

                    webBuilder.ConfigureServices(services =>
                    {
                        services.AddSingleton<GABIM.Arquitectura.Core.Interfaces.ILevelServiceLOD500,
                            GABIM.Arquitectura.Services.Implementations.LevelServiceLOD500>();
                        services.AddSingleton<GABIM.Arquitectura.Core.Interfaces.IGridServiceLOD500,
                            GABIM.Arquitectura.Services.Implementations.GridServiceLOD500>();
                        services.AddSingleton<GABIM.Arquitectura.Core.Interfaces.IDatumStandardService,
                            GABIM.Arquitectura.Services.Implementations.DatumStandardService>();

                        if (_externalEvent != null && _datumHandler != null)
                        {
                            services.AddSingleton(_externalEvent);
                            services.AddSingleton(_datumHandler);
                        }

                        services.AddGrpc();
                        services.AddSignalR();
                        services.AddCors();
                    });

                    webBuilder.Configure(app =>
                    {
                        app.UseRouting();
                        app.UseCors(policy => policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());

                        app.UseEndpoints(endpoints =>
                        {
                            endpoints.MapGrpcService<DatumServiceImpl>();
                            endpoints.MapGet("/health", async context =>
                            {
                                await context.Response.WriteAsync("BIM-BOT v3.2 - HTTP2 ACTIVE - Sebastian Ch.");
                            });
                            endpoints.MapGet("/sync_datums", async context =>
                            {
                                var datumService = context.RequestServices.GetRequiredService<GABIM.Arquitectura.Core.Interfaces.IDatumStandardService>();
                                bool success = false;
                                string msg = "Sync completed";
                                try
                                {
                                    await RevitTask.RunAsync(rvtApp =>
                                    {
                                        var doc = rvtApp.ActiveUIDocument.Document;
                                        datumService.SyncProjectDatums(doc, @"X:\ARQUITECTURA\Raiz\proyecto\grillas-niveles.json");
                                    });
                                    success = true;
                                }
                                catch(Exception ex)
                                {
                                    msg = ex.Message;
                                }
                                await context.Response.WriteAsJsonAsync(new { Success = success, Message = msg });
                            });
                            endpoints.MapHub<ProgressHub>("/progress");
                        });
                    });
                })
                .Build();

            // IMPORTANTE: StartAsync inicia el servidor y devuelve el control inmediatamente
            await _host.StartAsync();
        }

        public async Task StopAsync()
        {
            if (_host != null)
            {
                await _host.StopAsync(TimeSpan.FromSeconds(2));
                _host.Dispose();
                _host = null;
            }
        }
    }
}
