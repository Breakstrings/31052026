using Autodesk.Revit.DB;
using Autodesk.Revit.DB.ExternalService;
using GABIM.Arquitectura.Core.Interfaces;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Linq;

namespace GABIM.Arquitectura.Services.Implementations
{
    public class DatumStandardService : IDatumStandardService
    {
        private readonly ILevelServiceLOD500 _levelService;
        private readonly IGridServiceLOD500 _gridService;

        public DatumStandardService(ILevelServiceLOD500 levelService, IGridServiceLOD500 gridService)
        {
            _levelService = levelService;
            _gridService = gridService;
        }

        public string GetName() => "GABIM Datum Standard Service";
        public string GetDescription() => "Sincroniza niveles y grillas del proyecto con un JSON maestro.";
        public string GetVendorId() => "GABIM";
        public Guid GetServerId() => new Guid("C3D4E5F6-A1B2-4C5D-8E9F-0A1B2C3D4E5F");
        public ExternalServiceId GetServiceId() => new ExternalServiceId(new Guid("F6E5D4C3-B2A1-4D5C-8F9E-0F1E2D3C4B5A"));
        public void OnServersChanged(Document document, ServerChangeCause cause, IList<Guid> serverIds) { }
        public DisparityResponse OnServersDisparity(Document document, IList<Guid> serverIds) => DisparityResponse.DoNothing;
        public bool CanExecute(IExternalServer server, Document document, IExternalData data) => true;
        public bool Execute(IExternalServer server, Document document, IExternalData data) => true;
        public bool IsValidServer(IExternalServer server) => server.GetServerId() == GetServerId();
        public string ServiceName => GetName();

        public void SyncProjectDatums(Document document, string jsonFilePath)
        {
            if (!File.Exists(jsonFilePath))
                throw new FileNotFoundException($"El archivo JSON maestro no existe: {jsonFilePath}");

            string jsonContent = File.ReadAllText(jsonFilePath);
            var standardData = JsonSerializer.Deserialize<DatumStandardSchema>(jsonContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (standardData == null) return;

            // Sincronizar Niveles
            var existingLevels = new FilteredElementCollector(document).OfClass(typeof(Level)).Cast<Level>().ToList();
            
            foreach (var standardLevel in standardData.Levels)
            {
                var match = existingLevels.FirstOrDefault(l => l.Name.Equals(standardLevel.Nombre_Nivel, StringComparison.OrdinalIgnoreCase));
                if (match == null)
                {
                    var options = new LevelLOD500Options
                    {
                        AlturaPisoM = standardLevel.Altura_Entrepiso_M,
                        TipoNivel = standardLevel.Tipo_Nivel,
                        CrearVistaPlanta = standardLevel.Crear_Planta
                    };
                    _levelService.CrearNivelLOD500(document, standardLevel.Nombre_Nivel, standardLevel.Elevacion_Base_M, options);
                }
            }

            // Eliminar niveles no estandarizados (opcional o según reglas)
            var validLevelNames = standardData.Levels.Select(l => l.Nombre_Nivel).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var existingLvl in existingLevels)
            {
                if (!validLevelNames.Contains(existingLvl.Name))
                {
                    _levelService.EliminarNivel(document, existingLvl.Name);
                }
            }

            // Sincronizar Grillas
            var existingGrids = new FilteredElementCollector(document).OfClass(typeof(Grid)).Cast<Grid>().ToList();
            foreach (var standardGrid in standardData.Grids)
            {
                var match = existingGrids.FirstOrDefault(g => g.Name.Equals(standardGrid.Name, StringComparison.OrdinalIgnoreCase));
                if (match == null)
                {
                    var start = new XYZ(standardGrid.Start_X_M, standardGrid.Start_Y_M, 0);
                    var end = new XYZ(standardGrid.End_X_M, standardGrid.End_Y_M, 0);
                    var options = new GridLOD500Options
                    {
                        BurbujaInicio = standardGrid.Bubble_Start ?? true,
                        BurbujaFin = standardGrid.Bubble_End ?? true,
                        BurbujaOffsetM = standardGrid.Bubble_Offset_M ?? 1.0,
                        NombreNivel = standardGrid.Nombre_Nivel,
                        Origen = standardGrid.Origen,
                        Destino = standardGrid.Destino
                    };

                    if (standardGrid.Is_Curve.HasValue && standardGrid.Is_Curve.Value)
                    {
                        var mid = new XYZ(standardGrid.Mid_X_M ?? 0, standardGrid.Mid_Y_M ?? 0, 0);
                        Arc arc = Arc.Create(start, end, mid);
                        _gridService.CrearRejillaCurvaLOD500(document, arc, standardGrid.Name, options);
                    }
                    else
                    {
                        _gridService.CrearRejillaRectaLOD500(document, start, end, standardGrid.Name, options);
                    }
                }
            }
        }

        private class DatumStandardSchema
        {
            public List<LevelSchema> Levels { get; set; } = new List<LevelSchema>();
            public List<GridSchema> Grids { get; set; } = new List<GridSchema>();
        }

        private class LevelSchema
        {
            public string Nombre_Nivel { get; set; }
            public double Elevacion_Base_M { get; set; }
            public double Altura_Entrepiso_M { get; set; }
            public string Tipo_Nivel { get; set; }
            public bool Crear_Planta { get; set; }
        }

        private class GridSchema
        {
            public string Name { get; set; }
            public double Start_X_M { get; set; }
            public double Start_Y_M { get; set; }
            public double End_X_M { get; set; }
            public double End_Y_M { get; set; }
            public string Nombre_Nivel { get; set; }
            public string Origen { get; set; }
            public string Destino { get; set; }
            
            // Opcionales para curvas
            public bool? Is_Curve { get; set; }
            public double? Mid_X_M { get; set; }
            public double? Mid_Y_M { get; set; }

            // Opcionales para burbujas
            public bool? Bubble_Start { get; set; }
            public bool? Bubble_End { get; set; }
            public double? Bubble_Offset_M { get; set; }
        }
    }
}
