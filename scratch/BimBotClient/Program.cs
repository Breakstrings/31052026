using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Grpc.Net.Client;
using Gabim.Datum.V1;

namespace BimBotClient
{
    class Program
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("🚀 Iniciando cliente gRPC BIM-BOT...");
            
            string jsonPath = @"X:\ARQUITECTURA\Raiz\proyecto\grillas-niveles-v5.json";
            if (!File.Exists(jsonPath))
            {
                Console.WriteLine($"❌ Error: No se encuentra el archivo {jsonPath}");
                return;
            }

            string jsonContent = File.ReadAllText(jsonPath);
            using JsonDocument doc = JsonDocument.Parse(jsonContent);
            JsonElement root = doc.RootElement;

            var batchRequest = new BatchDatumRequest
            {
                EnforceParametricBinding = true,
                ChunkSize = 100,
                TimeoutSeconds = 30
            };

            // Procesar Niveles
            if (root.TryGetProperty("levels", out JsonElement levelsElement))
            {
                foreach (var l in levelsElement.EnumerateArray())
                {
                    string name = l.GetProperty("nombre_nivel").GetString() ?? "Unnamed Level";
                    double elev = l.GetProperty("elevacion_base_m").GetDouble();
                    
                    var datum = new DatumPayload
                    {
                        IdempotencyKey = Guid.NewGuid().ToString(),
                        ElementName = name,
                        Geometry = new CurveDefinition
                        {
                            // Para niveles en Revit, usualmente enviamos un punto o simplemente la elevación.
                            // Según el contrato 'SubmitDatumBatch', usaremos un campo metadata para la elevación
                            // ya que es un Datum vertical.
                        },
                        Lod500Metadata = 
                        {
                            { "datum_type", "Level" },
                            { "base_elevation_m", elev.ToString() },
                            { "tipo_nivel", l.GetProperty("tipo_nivel").GetString() ?? "" },
                            { "crear_planta", l.GetProperty("crear_planta").GetBoolean().ToString() }
                        }
                    };
                    batchRequest.Datums.Add(datum);
                }
            }

            // Procesar Grillas
            if (root.TryGetProperty("grids", out JsonElement gridsElement))
            {
                foreach (var g in gridsElement.EnumerateArray())
                {
                    string name = g.GetProperty("name").GetString() ?? "Unnamed Grid";
                    
                    var datum = new DatumPayload
                    {
                        IdempotencyKey = Guid.NewGuid().ToString(),
                        ElementName = name,
                        Geometry = new CurveDefinition
                        {
                            Line = new LineCurve
                            {
                                Start = new Point3D { X = g.GetProperty("start_x_m").GetDouble(), Y = g.GetProperty("start_y_m").GetDouble(), Z = 0 },
                                End = new Point3D { X = g.GetProperty("end_x_m").GetDouble(), Y = g.GetProperty("end_y_m").GetDouble(), Z = 0 }
                            }
                        },
                        Lod500Metadata = 
                        {
                            { "datum_type", "Grid" },
                            { "host_level_ref", g.TryGetProperty("nombre_nivel", out var nl) ? nl.GetString() ?? "" : "" },
                            { "origen", g.TryGetProperty("origen", out var org) ? org.GetString() ?? "" : "" },
                            { "destino", g.TryGetProperty("destino", out var dest) ? dest.GetString() ?? "" : "" },
                            { "base_level_ref", g.TryGetProperty("base_level_ref", out var br) ? br.GetString() ?? "" : "" },
                            { "top_level_ref", g.TryGetProperty("top_level_ref", out var tr) ? tr.GetString() ?? "" : "" }
                        }
                    };
                    batchRequest.Datums.Add(datum);
                }
            }

            Console.WriteLine($"📦 Preparado lote de {batchRequest.Datums.Count} datums.");

            // Configurar canal gRPC para h2c (sin TLS)
            // En .NET 8, para h2c a veces es necesario forzar la versión HTTP
            AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);
            using var channel = GrpcChannel.ForAddress("http://localhost:5000", new GrpcChannelOptions
            {
                HttpHandler = new HttpClientHandler
                {
                    ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
                }
            });
            var client = new DatumService.DatumServiceClient(channel);

            try
            {
                Console.WriteLine("📡 Enviando batch a Revit (localhost:5000)...");
                var response = await client.SubmitDatumBatchAsync(batchRequest);

                Console.WriteLine("✅ Respuesta recibida:");
                Console.WriteLine($"- Correlation ID: {response.CorrelationId}");
                Console.WriteLine($"- Total Procesado: {response.TotalProcessed}");
                Console.WriteLine($"- Encolados para STA: {response.TotalProcessed}");
                
                if (response.FatalErrors.Any())
                {
                    Console.WriteLine("⚠️ Errores fatales:");
                    foreach (var err in response.FatalErrors) Console.WriteLine($"  - {err}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error en la comunicación gRPC: {ex.Message}");
                if (ex.InnerException != null) Console.WriteLine($"   Inner: {ex.InnerException.Message}");
            }
        }
    }
}
