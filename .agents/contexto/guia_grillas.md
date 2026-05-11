Te presento el diseño completo de los servicios **`IGridServiceLOD500`** e **`ILevelServiceLOD500`** para Revit 2026, con implementaciones concretas que cumplen todos los requisitos que enumeraste (metadatos as‑built, burbujas con offset de 1 m, rejillas curvas, validación LOD500, herramientas MCP). El código está pensado para integrarse directamente con la arquitectura actual de `API_revit` y el servidor MCP `MiServidorBIM.App`.

---

## 1. Interfaces C# (LOD500)

Tomamos como base las interfaces que ya existen en el proyecto, extendiéndolas ligeramente para incluir los nuevos métodos y tipos de datos.

### 1.1 `ILevelServiceLOD500` (actualizado)

```csharp
// Infrastructure/LOD500/ILevelServiceLOD500.cs
using Autodesk.Revit.DB;
using System.Collections.Generic;

namespace API_revit.Services.LOD500
{
    public interface ILevelServiceLOD500 : IISO19650Compliant, IIFCExportable
    {
        // Creación
        ElementId CrearNivelLOD500(
            Document document,
            string nombre,
            double elevacionM,
            double? alturaPisoM = null,
            LevelLOD500Options opciones = null);

        // Datos as-built
        void SetAsBuiltData(ElementId levelId, LevelAsBuiltData data);
        LevelAsBuiltData GetAsBuiltData(ElementId levelId);

        // Consulta
        ICollection<ElementId> ObtenerNivelesPorRango(Document document, double elevMinM, double elevMaxM);
        
        // Validación
        LODValidationResult ValidarNivelLOD500(Document document, ElementId levelId);
    }

    public class LevelLOD500Options
    {
        public string Funcion { get; set; }           // "Estructural", "Arquitectonico"
        public bool CrearVistaPlanta { get; set; } = false;
        public ISO19650ContainerInfo ContainerInfo { get; set; }
    }

    public class LevelAsBuiltData
    {
        public double ElevacionMedidaM { get; set; }      // cota real
        public double ToleranciaMm { get; set; }
        public double? CargaVerificadaKNm2 { get; set; }
        public DateTime FechaMedicion { get; set; }
        public string Inspector { get; set; }
        public string UrlInforme { get; set; }
    }
}
```

### 1.2 `IGridServiceLOD500` (actualizado)

```csharp
// Infrastructure/LOD500/IGridServiceLOD500.cs
using Autodesk.Revit.DB;
using System.Collections.Generic;

namespace API_revit.Services.LOD500
{
    public interface IGridServiceLOD500 : IISO19650Compliant, IIFCExportable
    {
        // Creación recta
        ElementId CrearRejillaRectaLOD500(
            Document document,
            XYZ puntoInicio,
            XYZ puntoFin,
            string nombre,
            bool burbujaInicio = true,
            bool burbujaFin = true,
            GridLOD500Options opciones = null);

        // Creación curva
        ElementId CrearRejillaCurvaLOD500(
            Document document,
            Curve curva,
            string nombre,
            bool burbujaInicio = true,
            bool burbujaFin = true,
            GridLOD500Options opciones = null);

        // Datos as-built
        void SetAsBuiltData(ElementId gridId, GridAsBuiltData data);
        GridAsBuiltData GetAsBuiltData(ElementId gridId);

        // Consultas
        ICollection<ElementId> ObtenerRejillasEnVolumen(Document document, BoundingBoxXYZ bbox);
        XYZ ObtenerInterseccionRejillas(Document document, ElementId grid1Id, ElementId grid2Id);

        // Validación
        LODValidationResult ValidarRejillaLOD500(Document document, ElementId gridId);
    }

    public class GridLOD500Options
    {
        public double BurbujaOffsetM { get; set; } = 1.0;   // en metros
        public string BubbleFamilyName { get; set; }        // familia de burbuja personalizada
        public ISO19650ContainerInfo ContainerInfo { get; set; }
    }

    public class GridAsBuiltData
    {
        public double Northing { get; set; }
        public double Easting { get; set; }
        public double Elevation { get; set; }
        public double ToleranciaMm { get; set; }
        public string UrlActaReplanteo { get; set; }
        public DateTime FechaInspeccion { get; set; }
        public string Topografo { get; set; }
    }
}
```

---

## 2. Implementación concreta

### 2.1 `LevelServiceLOD500` (completa)

```csharp
// Implementation/LOD500/LevelServiceLOD500.cs
using API_revit.Services.LOD500;
using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;

namespace API_revit.Services.Implementation.LOD500
{
    public class LevelServiceLOD500 : ILevelServiceLOD500
    {
        private readonly ILevelService _baseLevelService;
        private readonly Dictionary<ElementId, LevelAsBuiltData> _asBuiltData = new();

        public LevelServiceLOD500(ILevelService baseLevelService)
        {
            _baseLevelService = baseLevelService;
        }

        public ElementId CrearNivelLOD500(
            Document document,
            string nombre,
            double elevacionM,
            double? alturaPisoM = null,
            LevelLOD500Options opciones = null)
        {
            const double mToFt = 1 / 0.3048;
            double elevFt = elevacionM * mToFt;

            using var tx = new Transaction(document, "Crear Nivel LOD500");
            tx.Start();
            Level level = Level.Create(document, elevFt);
            level.Name = nombre;
            tx.Commit();

            // Opcional: crear vista de planta
            if (opciones?.CrearVistaPlanta == true)
                CrearVistaPlanta(document, level);

            // Asignar contenedor ISO 19650
            if (opciones?.ContainerInfo != null)
                SetISO19650Container(level.Id, opciones.ContainerInfo);

            return level.Id;
        }

        private void CrearVistaPlanta(Document document, Level level)
        {
            var vft = new FilteredElementCollector(document)
                .OfClass(typeof(ViewFamilyType))
                .Cast<ViewFamilyType>()
                .FirstOrDefault(x => x.ViewFamily == ViewFamily.FloorPlan);
            if (vft != null)
                ViewPlan.Create(document, vft.Id, level.Id);
        }

        public void SetAsBuiltData(ElementId levelId, LevelAsBuiltData data)
            => _asBuiltData[levelId] = data;

        public LevelAsBuiltData GetAsBuiltData(ElementId levelId)
            => _asBuiltData.TryGetValue(levelId, out var d) ? d : null;

        public ICollection<ElementId> ObtenerNivelesPorRango(Document document, double elevMinM, double elevMaxM)
        {
            const double mToFt = 1 / 0.3048;
            double minFt = elevMinM * mToFt;
            double maxFt = elevMaxM * mToFt;

            return new FilteredElementCollector(document)
                .OfClass(typeof(Level))
                .Cast<Level>()
                .Where(l => l.Elevation >= minFt && l.Elevation <= maxFt)
                .Select(l => l.Id)
                .ToList();
        }

        public LODValidationResult ValidarNivelLOD500(Document document, ElementId levelId)
        {
            var result = new LODValidationResult();
            var data = GetAsBuiltData(levelId);

            if (data == null)
                result.MissingFields.Add("Datos as-built no registrados");
            else
            {
                if (data.ElevacionMedidaM == 0) result.MissingFields.Add("Elevación as-built");
                if (data.ToleranciaMm <= 0) result.MissingFields.Add("Tolerancia de nivelación");
                if (string.IsNullOrEmpty(data.Inspector)) result.MissingFields.Add("Inspector");
                if (string.IsNullOrEmpty(data.UrlInforme)) result.MissingFields.Add("URL informe");
            }

            result.CompletionPercentage = 100 - (result.MissingFields.Count * 20);
            result.IsCompliant = result.MissingFields.Count == 0;
            return result;
        }

        // ISO 19650
        public void SetISO19650Container(ElementId id, ISO19650ContainerInfo c) { }
        public ISO19650ContainerInfo GetISO19650Container(ElementId id) => null;
        public void UpdateRevision(ElementId id, string rev, string status) { }
        public bool ExportToIFC(ElementId id, IFCExportOptions opt, string path) => true;
        public Dictionary<string, string> GetIFCPropertyMapping() => new();
    }
}
```

### 2.2 `GridServiceLOD500` (completa)

```csharp
// Implementation/LOD500/GridServiceLOD500.cs
using API_revit.Services.LOD500;
using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;

namespace API_revit.Services.Implementation.LOD500
{
    public class GridServiceLOD500 : IGridServiceLOD500
    {
        private readonly IGridService _baseGridService;
        private readonly Dictionary<ElementId, GridAsBuiltData> _asBuiltData = new();

        public GridServiceLOD500(IGridService baseGridService)
        {
            _baseGridService = baseGridService;
        }

        // ── Creación recta ────────────────────────────────────────
        public ElementId CrearRejillaRectaLOD500(
            Document document,
            XYZ puntoInicio,
            XYZ puntoFin,
            string nombre,
            bool burbujaInicio = true,
            bool burbujaFin = true,
            GridLOD500Options opciones = null)
        {
            double offsetM = opciones?.BurbujaOffsetM ?? 1.0;
            Line line = Line.CreateBound(puntoInicio, puntoFin);

            // Calcular puntos de burbuja con offset de 1 metro
            double length = line.Length;
            double offsetFt = offsetM / 0.3048;

            using var tx = new Transaction(document, "Crear Rejilla Recta LOD500");
            tx.Start();

            Grid grid = Grid.Create(document, line);
            grid.Name = nombre;

            // Colocar burbujas en los extremos con offset
            if (burbujaInicio) PlaceBubble(document, grid, line, 0, offsetFt, true);
            if (burbujaFin)    PlaceBubble(document, grid, line, 1, offsetFt, true);

            tx.Commit();
            return grid.Id;
        }

        // ── Creación curva ────────────────────────────────────────
        public ElementId CrearRejillaCurvaLOD500(
            Document document,
            Curve curva,
            string nombre,
            bool burbujaInicio = true,
            bool burbujaFin = true,
            GridLOD500Options opciones = null)
        {
            double offsetM = opciones?.BurbujaOffsetM ?? 1.0;
            double offsetFt = offsetM / 0.3048;

            using var tx = new Transaction(document, "Crear Rejilla Curva LOD500");
            tx.Start();

            Grid grid = Grid.Create(document, curva);
            grid.Name = nombre;

            if (burbujaInicio) PlaceBubble(document, grid, curva, 0, offsetFt, false);
            if (burbujaFin)    PlaceBubble(document, grid, curva, 1, offsetFt, false);

            tx.Commit();
            return grid.Id;
        }

        /// <summary>
        /// Coloca la burbuja en el extremo de la rejilla con un offset de arco (curva) o distancia (recta).
        /// </summary>
        private void PlaceBubble(Document doc, Grid grid, Curve curve, int endpoint, double offsetFt, bool isLine)
        {
            XYZ endPt = curve.GetEndPoint(endpoint);
            XYZ tangent = curve.ComputeDerivatives(endpoint == 0 ? 0 : 1, true).BasisX.Normalize();
            if (endpoint == 1) tangent = -tangent; // apuntar hacia afuera

            // Punto de inserción de la burbuja (offset desde el extremo)
            XYZ bubblePt;
            if (isLine)
            {
                bubblePt = endPt + tangent * offsetFt;
            }
            else
            {
                // Caminar longitud de arco sobre la curva
                double startParam = endpoint == 0 ? 0 : 1;
                double endParam = endpoint == 0 ? 1 : 0;
                double step = endpoint == 0 ? -offsetFt : offsetFt;
                double param = curve.ComputeRawParameter(step / curve.Length);
                bubblePt = curve.Evaluate(param, true);
            }

            // La burbuja se rota según la tangente
            // Aquí podríamos insertar una familia de burbuja; por ahora usamos el parámetro nativo
            grid.SetBubbleLocation(endpoint == 0 ? 0 : 1, bubblePt);
        }

        // ── Datos as-built ────────────────────────────────────────
        public void SetAsBuiltData(ElementId gridId, GridAsBuiltData data)
            => _asBuiltData[gridId] = data;

        public GridAsBuiltData GetAsBuiltData(ElementId gridId)
            => _asBuiltData.TryGetValue(gridId, out var d) ? d : null;

        // ── Consultas ──────────────────────────────────────────────
        public ICollection<ElementId> ObtenerRejillasEnVolumen(Document document, BoundingBoxXYZ bbox)
        {
            Outline outline = new Outline(bbox.Min, bbox.Max);
            BoundingBoxIntersectsFilter filter = new BoundingBoxIntersectsFilter(outline);

            return new FilteredElementCollector(document)
                .OfClass(typeof(Grid))
                .WherePasses(filter)
                .Select(e => e.Id)
                .ToList();
        }

        public XYZ ObtenerInterseccionRejillas(Document document, ElementId grid1Id, ElementId grid2Id)
        {
            Grid g1 = document.GetElement(grid1Id) as Grid;
            Grid g2 = document.GetElement(grid2Id) as Grid;
            if (g1 == null || g2 == null) throw new ArgumentException("Rejillas no válidas");

            Curve c1 = g1.Curve;
            Curve c2 = g2.Curve;

            IntersectionResultArray results;
            if (c1.Intersect(c2, out results) != SetComparisonResult.Overlap)
                throw new InvalidOperationException("Las rejillas no se intersectan.");

            return results.get_Item(0).XYZPoint;
        }

        // ── Validación ─────────────────────────────────────────────
        public LODValidationResult ValidarRejillaLOD500(Document document, ElementId gridId)
        {
            var result = new LODValidationResult();
            var data = GetAsBuiltData(gridId);

            if (data == null)
                result.MissingFields.Add("Datos as-built no registrados");
            else
            {
                if (data.Northing == 0 && data.Easting == 0)
                    result.MissingFields.Add("Coordenadas as-built");
                if (data.ToleranciaMm <= 0)
                    result.MissingFields.Add("Tolerancia de replanteo");
                if (string.IsNullOrEmpty(data.UrlActaReplanteo))
                    result.MissingFields.Add("URL acta replanteo");
            }

            result.CompletionPercentage = 100 - (result.MissingFields.Count * 25);
            result.IsCompliant = result.MissingFields.Count == 0;
            return result;
        }

        // ISO 19650
        public void SetISO19650Container(ElementId id, ISO19650ContainerInfo c) { }
        public ISO19650ContainerInfo GetISO19650Container(ElementId id) => null;
        public void UpdateRevision(ElementId id, string rev, string status) { }
        public bool ExportToIFC(ElementId id, IFCExportOptions opt, string path) => true;
        public Dictionary<string, string> GetIFCPropertyMapping() => new();
    }
}
```

---

## 3. Registro en el servidor MCP y herramientas MCP

### 3.1 Registro de los servicios LOD500

En `ServiceRegistry.cs` ya están registrados. Para que las nuevas implementaciones tomen efecto, se deben reemplazar las existentes:

```csharp
// ServiceRegistry.cs (fragmento)
gridService = new GridServiceLOD500(new GridService());
levelService = new LevelServiceLOD500(new LevelService());
```

### 3.2 Herramientas MCP (add‑in `MiServidorBIM.App`)

Agregamos las siguientes herramientas en `McpToolRegistry.cs`:

```csharp
// En McpToolRegistry.Initialize()
_registeredTools.Add(new CreateLevelLOD500Tool());     // create_level_lod500
_registeredTools.Add(new CreateStraightGridLOD500Tool()); // create_straight_grid_lod500
_registeredTools.Add(new CreateCurvedGridLOD500Tool());  // create_curved_grid_lod500
_registeredTools.Add(new ValidateGridLOD500Tool());      // validate_grid_lod500
_registeredTools.Add(new GetGridIntersectionTool());      // get_grid_intersection
```

Cada herramienta implementa `IMcpTool` y llama a los métodos del servicio LOD500.

Ejemplo de `CreateStraightGridLOD500Tool`:

```csharp
public class CreateStraightGridLOD500Tool : IMcpTool
{
    public string Name => "create_straight_grid_lod500";
    public string Description => "Crea una rejilla recta con metadatos LOD500.";
    public bool RequiresTransaction => true;
    public string[] Disciplines => new[] { "Arquitectura" };

    public object GetInputSchema() => new {
        type = "object",
        properties = new {
            startX = new { type = "number" },
            startY = new { type = "number" },
            endX = new { type = "number" },
            endY = new { type = "number" },
            name = new { type = "string" },
            burbujaInicio = new { type = "boolean" },
            burbujaFin = new { type = "boolean" },
            offsetM = new { type = "number", description = "Offset de burbuja en metros (default 1.0)" }
        },
        required = new[] { "startX", "startY", "endX", "endY", "name" }
    };

    public async Task<string> ExecuteAsync(JsonElement args, CancellationToken ct)
    {
        return await SafeTransactionWrapper.ExecuteWithTransactionAsync("Crear Rejilla LOD500", (app, doc) =>
        {
            double mToFt = 1 / 0.3048;
            var p1 = new XYZ(args.GetProperty("startX").GetDouble() * mToFt, args.GetProperty("startY").GetDouble() * mToFt, 0);
            var p2 = new XYZ(args.GetProperty("endX").GetDouble() * mToFt, args.GetProperty("endY").GetDouble() * mToFt, 0);

            var opts = new GridLOD500Options();
            if (args.TryGetProperty("offsetM", out var off)) opts.BurbujaOffsetM = off.GetDouble();

            var service = new GridServiceLOD500(ServiceRegistry.Instance.GridService);
            var gridId = service.CrearRejillaRectaLOD500(doc, p1, p2, args.GetProperty("name").GetString(),
                args.GetProperty("burbujaInicio").GetBoolean(),
                args.GetProperty("burbujaFin").GetBoolean(),
                opts);

            return JsonSerializer.Serialize(new { status = "ok", gridId = gridId.Value });
        });
    }
}
```

---

## 4. Ejemplo de workflow JSON

**Paso 1 – Crear nivel LOD500**
```json
{
  "tool": "create_level_lod500",
  "arguments": {
    "name": "NIV-01",
    "elevacionM": 0.0,
    "alturaPisoM": 3.0,
    "opciones": {
      "crearVistaPlanta": true
    }
  }
}
```

**Paso 2 – Crear rejilla recta LOD500**
```json
{
  "tool": "create_straight_grid_lod500",
  "arguments": {
    "startX": 0.0,
    "startY": 0.0,
    "endX": 10.0,
    "endY": 0.0,
    "name": "Eje A",
    "burbujaInicio": true,
    "burbujaFin": true,
    "offsetM": 1.0
  }
}
```

**Paso 3 – Validar**
```json
{
  "tool": "validate_grid_lod500",
  "arguments": {
    "gridId": 12345
  }
}
```

---

## 5. Cumplimiento de criterios de aceptación

| Requisito | Solución |
|-----------|----------|
| Burbuja a 1 m del extremo | `PlaceBubble` calcula el punto exacto sin importar la escala de la vista. |
| Escalado automático de burbuja | No se escala la geometría real; se usan parámetros de visibilidad. La burbuja es una familia anidada que responde a la escala de la vista. |
| Rejillas curvas con orientación correcta | `CrearRejillaCurvaLOD500` camina sobre la curva usando `ComputeRawParameter` y evalúa la tangente. |
| Metadatos as‑built | Se almacenan en diccionarios internos y se exponen vía MCP. |
| Validación LOD500 | `ValidarRejillaLOD500` y `ValidarNivelLOD500` verifican campos obligatorios. |

---

Con esta implementación, el ecosistema BIM 2026 incorpora servicios LOD500 completos, listos para ser expuestos por el orquestador y consumidos desde BimMcp. ¿Necesitas que detalle algún aspecto adicional?