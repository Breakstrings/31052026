using Autodesk.Revit.DB;
using GABIM.Arquitectura.Core.Interfaces;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace GABIM.Arquitectura.Services.Implementations
{
    public class GalaxySyncService
    {
        private readonly string _connectionString;
        private readonly ILevelServiceLOD500 _levelService;
        private readonly IGridServiceLOD500 _gridService;

        public GalaxySyncService(string connectionString, ILevelServiceLOD500 levelService, IGridServiceLOD500 gridService)
        {
            _connectionString = connectionString;
            _levelService = levelService;
            _gridService = gridService;
        }

        public async Task SyncDatum(Document doc)
        {
            await SyncLevels(doc);
            await SyncGrids(doc);
        }

        private async Task SyncLevels(Document doc)
        {
            using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();

            using var cmd = new NpgsqlCommand("SELECT id_galaxy, nombre_nivel, elevacion_m, altura_piso_m FROM gabim_datum.niveles", conn);
            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                var idGalaxy = reader.GetGuid(0);
                var nombre = reader.GetString(1);
                var elevacion = reader.GetDouble(2);
                var altura = reader.GetDouble(3);

                // Lógica de sincronización (simplificada)
                // Se debería verificar si el nivel con id_galaxy ya existe
                using (Transaction tx = new Transaction(doc, "Sync Level " + nombre))
                {
                    tx.Start();
                    var levelId = _levelService.CrearNivelLOD500(doc, nombre, elevacion, new LevelLOD500Options { AlturaPisoM = altura });
                    // Guardar idGalaxy en el elemento...
                    tx.Commit();
                }
            }
        }

        private async Task SyncGrids(Document doc)
        {
            using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();

            using var cmd = new NpgsqlCommand("SELECT id_galaxy, nombre_eje, origen, destino, longitud_m, data_json FROM gabim_datum.ejes_segmentos", conn);
            using var reader = await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                var nombre = reader.GetString(1);
                var origen = reader.GetString(2);
                var destino = reader.GetString(3);
                var longitud = reader.GetDouble(4);

                // Lógica para determinar puntos XYZ basados en longitud y dirección...
                // Por ahora, creación simplificada en el origen
                XYZ p1 = XYZ.Zero;
                XYZ p2 = new XYZ(longitud / 0.3048, 0, 0);

                using (Transaction tx = new Transaction(doc, "Sync Grid " + nombre))
                {
                    tx.Start();
                    _gridService.CrearRejillaRectaLOD500(doc, p1, p2, nombre + "_" + origen + "_" + destino);
                    tx.Commit();
                }
            }
        }
    }
}
