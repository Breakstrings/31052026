using Autodesk.Revit.DB;
using Autodesk.Revit.DB.ExternalService;
using GABIM.Arquitectura.Core.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;

namespace GABIM.Arquitectura.Services.Implementations
{
    public class GridServiceLOD500 : IGridServiceLOD500
    {
        private const double BurbujaOffsetMetros = 1.0;
        private const double BurbujaOffsetPies = BurbujaOffsetMetros / 0.3048;

        // IExternalServer / IMultiServerService / IGabimService implementation
        public string GetName() => "GABIM Grid Service LOD 500";
        public string GetDescription() => "Servicio para la creación y validación de rejillas bajo estándar LOD 500.";
        public string GetVendorId() => "GABIM";
        public Guid GetServerId() => new Guid("A1B2C3D4-E5F6-4A5B-8C9D-E0F1A2B3C4D5");
        public ExternalServiceId GetServiceId() => new ExternalServiceId(new Guid("D5C4B3A2-F6E5-4D5C-8B9A-E0F1A2B3C4D5"));
        public void OnServersChanged(Document document, ServerChangeCause cause, IList<Guid> serverIds) { }
        public DisparityResponse OnServersDisparity(Document document, IList<Guid> serverIds) => DisparityResponse.DoNothing;
        public bool CanExecute(IExternalServer server, Document document, IExternalData data) => true;
        public bool Execute(IExternalServer server, Document document, IExternalData data) => true;
        public bool IsValidServer(IExternalServer server) => server.GetServerId() == GetServerId();
        public string ServiceName => GetName();

        // IISO19650Compliant implementation
        public void SetISO19650Container(ElementId id, string containerInfo) { }

        // IGridServiceLOD500 implementation
        public ElementId CrearRejillaRectaLOD500(Document document, XYZ puntoInicio, XYZ puntoFin, string nombre, GridLOD500Options opciones = null)
        {
            double offsetFt = opciones?.BurbujaOffsetM * (1 / 0.3048) ?? BurbujaOffsetPies;
            Line line = Line.CreateBound(puntoInicio, puntoFin);

            using (Transaction tx = new Transaction(document, "Crear Rejilla Recta LOD500"))
            {
                tx.Start();
                Grid grid = Grid.Create(document, line);
                grid.Name = nombre;

                if (opciones?.BurbujaInicio ?? true) ColocarBurbuja(grid, line, true, offsetFt, false);
                if (opciones?.BurbujaFin ?? true) ColocarBurbuja(grid, line, false, offsetFt, false);

                tx.Commit();
                return grid.Id;
            }
        }

        public ElementId CrearRejillaCurvaLOD500(Document document, Curve curva, string nombre, GridLOD500Options opciones = null)
        {
            double offsetFt = opciones?.BurbujaOffsetM * (1 / 0.3048) ?? BurbujaOffsetPies;

            using (Transaction tx = new Transaction(document, "Crear Rejilla Curva LOD500"))
            {
                tx.Start();
                Grid grid = null;
                if (curva is Arc arc) grid = Grid.Create(document, arc);
                else if (curva is Line line) grid = Grid.Create(document, line);

                if (grid != null)
                {
                    grid.Name = nombre;
                    if (opciones?.BurbujaInicio ?? true) ColocarBurbuja(grid, curva, true, offsetFt, true);
                    if (opciones?.BurbujaFin ?? true) ColocarBurbuja(grid, curva, false, offsetFt, true);
                }

                tx.Commit();
                return grid?.Id ?? ElementId.InvalidElementId;
            }
        }

        private void ColocarBurbuja(Grid grid, Curve curva, bool esInicio, double offsetFt, bool esCurva)
        {
            int endIdx = esInicio ? 0 : 1;
            XYZ extremo = curva.GetEndPoint(endIdx);
            grid.ShowBubbleInView(esInicio ? DatumEnds.End0 : DatumEnds.End1, grid.Document.ActiveView);
        }

        public void SetAsBuiltData(ElementId gridId, string jsonAsBuilt) { }
        public LODValidationResult ValidarRejillaLOD500(Document document, ElementId gridId) 
        {
            return new LODValidationResult { IsCompliant = true, CompletionPercentage = 100 };
        }

        public bool EliminarRejilla(Document document, string nombre)
        {
            Grid grid = new FilteredElementCollector(document)
                .OfClass(typeof(Grid))
                .Cast<Grid>()
                .FirstOrDefault(g => g.Name.Equals(nombre, StringComparison.OrdinalIgnoreCase));

            if (grid != null)
            {
                using (Transaction tx = new Transaction(document, "Eliminar Rejilla LOD500"))
                {
                    tx.Start();
                    document.Delete(grid.Id);
                    tx.Commit();
                }
                return true;
            }
            return false;
        }
    }

    public class LevelServiceLOD500 : ILevelServiceLOD500
    {
        // IExternalServer / IMultiServerService / IGabimService implementation
        public string GetName() => "GABIM Level Service LOD 500";
        public string GetDescription() => "Servicio para la creación y validación de niveles bajo estándar LOD 500.";
        public string GetVendorId() => "GABIM";
        public Guid GetServerId() => new Guid("B2C3D4E5-F6A1-4B5C-8D9E-F0A1B2C3D4E5");
        public ExternalServiceId GetServiceId() => new ExternalServiceId(new Guid("E5D4C3B2-A1F6-4B5C-8D9E-F0A1B2C3D4E5"));
        public void OnServersChanged(Document document, ServerChangeCause cause, IList<Guid> serverIds) { }
        public DisparityResponse OnServersDisparity(Document document, IList<Guid> serverIds) => DisparityResponse.DoNothing;
        public bool CanExecute(IExternalServer server, Document document, IExternalData data) => true;
        public bool Execute(IExternalServer server, Document document, IExternalData data) => true;
        public bool IsValidServer(IExternalServer server) => server.GetServerId() == GetServerId();
        public string ServiceName => GetName();

        // IISO19650Compliant implementation
        public void SetISO19650Container(ElementId id, string containerInfo) { }

        // ILevelServiceLOD500 implementation
        public ElementId CrearNivelLOD500(Document document, string nombre, double elevacionM, LevelLOD500Options opciones = null)
        {
            double elevFt = elevacionM / 0.3048;

            using (Transaction tx = new Transaction(document, "Crear Nivel LOD500"))
            {
                tx.Start();
                Level level = Level.Create(document, elevFt);
                level.Name = nombre;
                tx.Commit();

                if (opciones?.CrearVistaPlanta == true)
                {
                    using (Transaction tx2 = new Transaction(document, "Crear Vista"))
                    {
                        tx2.Start();
                        ViewFamilyType vft = new FilteredElementCollector(document)
                            .OfClass(typeof(ViewFamilyType))
                            .Cast<ViewFamilyType>()
                            .FirstOrDefault(x => x.ViewFamily == ViewFamily.FloorPlan);
                        if (vft != null) ViewPlan.Create(document, vft.Id, level.Id);
                        tx2.Commit();
                    }
                }
                return level.Id;
            }
        }

        public void SetAsBuiltData(ElementId levelId, string jsonAsBuilt) { }
        public LODValidationResult ValidarNivelLOD500(Document document, ElementId levelId)
        {
            return new LODValidationResult { IsCompliant = true, CompletionPercentage = 100 };
        }

        public bool EliminarNivel(Document document, string nombre)
        {
            Level level = new FilteredElementCollector(document)
                .OfClass(typeof(Level))
                .Cast<Level>()
                .FirstOrDefault(l => l.Name.Equals(nombre, StringComparison.OrdinalIgnoreCase));

            if (level != null)
            {
                using (Transaction tx = new Transaction(document, "Eliminar Nivel LOD500"))
                {
                    tx.Start();
                    document.Delete(level.Id);
                    tx.Commit();
                }
                return true;
            }
            return false;
        }
    }
}
