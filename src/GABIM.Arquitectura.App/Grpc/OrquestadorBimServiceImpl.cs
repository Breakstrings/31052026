using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Gabim.Datum.V1;
using GABIM.Arquitectura.Mcp.Services.Grpc;

namespace GABIM.Arquitectura.App.Grpc
{
    public class SincronizadorDatumHandler : IExternalEventHandler, IDatumBatchHandler
    {
        private readonly object _bufferLock = new object();
        private readonly List<DatumPayload> _bufferDatums = new List<DatumPayload>();

        private double ToInternal(double meters) => UnitUtils.ConvertToInternalUnits(meters, UnitTypeId.Meters);

        public int EnqueueDatums(IReadOnlyCollection<DatumPayload> datums)
        {
            if (datums == null || datums.Count == 0)
            {
                return 0;
            }

            lock (_bufferLock)
            {
                _bufferDatums.AddRange(datums);
            }

            return datums.Count;
        }

        public void Execute(UIApplication app)
        {
            var doc = app.ActiveUIDocument?.Document;
            if (doc == null)
            {
                return;
            }

            List<DatumPayload> datums;
            lock (_bufferLock)
            {
                datums = _bufferDatums.ToList();
                _bufferDatums.Clear();
            }

            if (datums.Count == 0)
            {
                return;
            }

            using (Transaction transaction = new Transaction(doc, "Orquestacion masiva de datums"))
            {
                transaction.Start();

                foreach (var payload in datums)
                {
                    try
                    {
                        if (IsLevelDatum(payload))
                        {
                            CrearOActualizarLevel(doc, payload);
                        }
                        else
                        {
                            CrearOActualizarGrid(doc, payload);
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error E2E Datum '{payload.ElementName}': {ex.Message}");
                    }
                }

                transaction.Commit();
            }
        }

        private void CrearOActualizarGrid(Document doc, DatumPayload payload)
        {
            Curve? baseCurve = BuildCurve(payload);
            if (baseCurve == null)
            {
                return;
            }

            if (baseCurve.Length < doc.Application.ShortCurveTolerance * 0.9)
            {
                return;
            }

            Grid? existing = FindGridByName(doc, payload.ElementName);
            if (existing != null)
            {
                doc.Delete(existing.Id);
            }

            Grid? grid = baseCurve switch
            {
                Line line => Grid.Create(doc, line),
                Arc arc => Grid.Create(doc, arc),
                _ => null
            };

            if (grid == null)
            {
                return;
            }

            grid.Name = payload.ElementName;
            
            // Forzar extensión vertical inteligente (Basada en data o Global)
            AjustarExtensionVerticalGrilla(doc, grid, payload);

            SetDatumMetadata(grid, payload);
        }
        private void AjustarExtensionVerticalGrilla(Document doc, Grid grid, DatumPayload payload)
        {
            var allLevels = new FilteredElementCollector(doc)
                .OfClass(typeof(Level))
                .Cast<Level>()
                .OrderBy(l => l.Elevation)
                .ToList();

            if (allLevels.Count == 0) return;

            double bottomElev = allLevels.First().Elevation - ToInternal(1.0);
            double topElev = allLevels.Last().Elevation + ToInternal(1.0);

            // Intentar obtener niveles específicos desde la metadata
            string baseRef = GetMetadata(payload, "base_level_ref");
            string topRef = GetMetadata(payload, "top_level_ref");

            if (!string.IsNullOrWhiteSpace(baseRef))
            {
                var lvl = allLevels.FirstOrDefault(l => l.Name.Equals(baseRef, StringComparison.OrdinalIgnoreCase));
                if (lvl != null) bottomElev = lvl.Elevation - ToInternal(0.5);
            }

            if (!string.IsNullOrWhiteSpace(topRef))
            {
                var lvl = allLevels.FirstOrDefault(l => l.Name.Equals(topRef, StringComparison.OrdinalIgnoreCase));
                if (lvl != null) topElev = lvl.Elevation + ToInternal(0.5);
            }

            grid.SetVerticalExtents(bottomElev, topElev);
        }

        private void CrearOActualizarLevel(Document doc, DatumPayload payload)
        {
            double elevationFt = ToInternal(GetLevelElevationM(payload));
            Level? level = FindLevelByName(doc, payload.ElementName);

            if (level == null)
            {
                level = Level.Create(doc, elevationFt);
                level.Name = payload.ElementName;
            }
            else
            {
                level.Elevation = elevationFt;
            }

            SetDatumMetadata(level, payload);
        }

        private Curve? BuildCurve(DatumPayload payload)
        {
            if (payload.Geometry == null)
            {
                return null;
            }

            switch (payload.Geometry.GeometryTypeCase)
            {
                case CurveDefinition.GeometryTypeOneofCase.Line:
                    return BuildLine(payload.Geometry.Line);
                case CurveDefinition.GeometryTypeOneofCase.Arc:
                    return BuildArc(payload.Geometry.Arc);
                case CurveDefinition.GeometryTypeOneofCase.Spline:
                    Console.WriteLine($"Spline datum '{payload.ElementName}' no soportado aun por el handler Revit.");
                    return null;
                default:
                    return null;
            }
        }

        private Curve BuildLine(LineCurve lineDef)
        {
            return Line.CreateBound(
                ToXyz(lineDef.Start, false),
                ToXyz(lineDef.End, false));
        }

        private Curve? BuildArc(ArcCurve arcDef)
        {
            XYZ center = ToXyz(arcDef.Center, true);
            XYZ start = ToXyz(arcDef.Start, true);
            XYZ end = ToXyz(arcDef.End, true);
            XYZ normal = ToUnitVector(arcDef.Normal, XYZ.BasisZ);
            XYZ startVector = start - center;
            XYZ endVector = end - center;

            if (startVector.GetLength() == 0 || endVector.GetLength() == 0)
            {
                return null;
            }

            XYZ xAxis = startVector.Normalize();
            XYZ yAxis = normal.CrossProduct(xAxis);
            if (yAxis.GetLength() == 0)
            {
                yAxis = XYZ.BasisZ.CrossProduct(xAxis);
            }

            yAxis = yAxis.Normalize();
            XYZ endUnit = endVector.Normalize();
            double endAngle = Math.Atan2(endUnit.DotProduct(yAxis), endUnit.DotProduct(xAxis));
            if (endAngle <= 0)
            {
                endAngle += 2 * Math.PI;
            }

            double radius = arcDef.RadiusM > 0 ? ToInternal(arcDef.RadiusM) : startVector.GetLength();
            return Arc.Create(center, radius, 0, endAngle, xAxis, yAxis);
        }

        private XYZ ToXyz(Point3D point, bool includeZ)
        {
            return new XYZ(
                ToInternal(point.X),
                ToInternal(point.Y),
                includeZ ? ToInternal(point.Z) : 0);
        }

        private static XYZ ToUnitVector(Point3D point, XYZ fallback)
        {
            if (point == null)
            {
                return fallback;
            }

            XYZ vector = new XYZ(point.X, point.Y, point.Z);
            return vector.GetLength() == 0 ? fallback : vector.Normalize();
        }

        private static Grid? FindGridByName(Document doc, string name)
        {
            return new FilteredElementCollector(doc)
                .OfClass(typeof(Grid))
                .Cast<Grid>()
                .FirstOrDefault(grid => grid.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        }

        private static Level? FindLevelByName(Document doc, string name)
        {
            return new FilteredElementCollector(doc)
                .OfClass(typeof(Level))
                .Cast<Level>()
                .FirstOrDefault(level => level.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        }

        private static bool IsLevelDatum(DatumPayload payload)
        {
            string datumType = GetMetadata(payload, "datum_type");
            return datumType.Equals("Level", StringComparison.OrdinalIgnoreCase)
                || HasMetadata(payload, "base_elevation_m");
        }

        private static double GetLevelElevationM(DatumPayload payload)
        {
            if (TryGetMetadataDouble(payload, "base_elevation_m", out double elevation))
            {
                return elevation;
            }

            if (payload.Geometry?.GeometryTypeCase == CurveDefinition.GeometryTypeOneofCase.Line)
            {
                return payload.Geometry.Line.Start.Z;
            }

            return 0;
        }

        private static void SetDatumMetadata(Element element, DatumPayload payload)
        {
            Parameter parameter = element.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS);
            if (parameter == null || parameter.IsReadOnly)
            {
                return;
            }

            var metadata = payload.Lod500Metadata
                .Select(item => $"{item.Key}={item.Value}")
                .ToList();

            if (!string.IsNullOrWhiteSpace(payload.IdempotencyKey))
            {
                metadata.Insert(0, $"idempotency_key={payload.IdempotencyKey}");
            }

            if (!string.IsNullOrWhiteSpace(payload.HostLevelRef))
            {
                metadata.Add($"host_level_ref={payload.HostLevelRef}");
            }

            if (!string.IsNullOrWhiteSpace(payload.HostGridRef))
            {
                metadata.Add($"host_grid_ref={payload.HostGridRef}");
            }

            parameter.Set(string.Join("; ", metadata));
        }

        private static bool HasMetadata(DatumPayload payload, string key)
        {
            return payload.Lod500Metadata.Keys.Any(item => item.Equals(key, StringComparison.OrdinalIgnoreCase));
        }

        private static string GetMetadata(DatumPayload payload, string key)
        {
            return payload.Lod500Metadata
                .FirstOrDefault(item => item.Key.Equals(key, StringComparison.OrdinalIgnoreCase))
                .Value ?? string.Empty;
        }

        private static bool TryGetMetadataDouble(DatumPayload payload, string key, out double value)
        {
            string rawValue = GetMetadata(payload, key);
            return double.TryParse(rawValue, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                || double.TryParse(rawValue, NumberStyles.Float, CultureInfo.CurrentCulture, out value);
        }

        public string GetName() => "SincronizadorDatumHandler";
    }
}
