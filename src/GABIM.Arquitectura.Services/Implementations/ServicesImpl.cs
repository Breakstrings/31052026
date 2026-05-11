using Autodesk.Revit.DB;
using Autodesk.Revit.DB.ExternalService;
using GABIM.Arquitectura.Core.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;

namespace GABIM.Arquitectura.Services.Implementations
{
    public class GridService : IGridService
    {
        public string ServiceName => "GABIM Grid Service";

        public ElementId CreateGrid(XYZ start, XYZ end)
        {
            // Nota: La creación real requiere un documento y una transacción activa.
            // Esta es una implementación simplificada para el registro.
            return ElementId.InvalidElementId;
        }

        public ICollection<ElementId> GetAllGrids(Document doc)
        {
            return new FilteredElementCollector(doc)
                .OfClass(typeof(Grid))
                .ToElementIds();
        }

        public XYZ GetGridIntersection(ElementId gridId1, ElementId gridId2)
        {
            // Lógica de intersección...
            return null;
        }

        public bool Execute(IExternalServer server, Document document, IExternalData data) => true;
        public bool CanExecute(IExternalServer server, Document document, IExternalData data) => true;
        public bool IsValidServer(IExternalServer server) => true;
        public DisparityResponse OnServersDisparity(Document document, IList<Guid> serverIds) => DisparityResponse.DoNothing;
        public void OnServersChanged(Document document, ServerChangeCause cause, IList<Guid> serverIds) { }

        public string GetDescription() => "Servicio para gestión de rejillas GABIM";
        public string GetName() => ServiceName;
        public Guid GetServerId() => new Guid("A1B2C3D4-E5F6-4321-8765-0987654321AB");
        public ExternalServiceId GetServiceId() => new ExternalServiceId(new Guid("D5E6F7A8-B9C0-4123-8456-0123456789AB")); 
        public string GetVendorId() => "GABIM";
    }

    public class LevelService : ILevelService
    {
        public string ServiceName => "GABIM Level Service";

        public ElementId CreateLevel(double elevation, string name) => ElementId.InvalidElementId;

        public ICollection<ElementId> GetAllLevels(Document doc)
        {
            return new FilteredElementCollector(doc)
                .OfClass(typeof(Level))
                .ToElementIds();
        }

        public Level GetLevelByName(Document doc, string name)
        {
            return new FilteredElementCollector(doc)
                .OfClass(typeof(Level))
                .Cast<Level>()
                .FirstOrDefault(l => l.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        }

        public bool Execute(IExternalServer server, Document document, IExternalData data) => true;
        public bool CanExecute(IExternalServer server, Document document, IExternalData data) => true;
        public bool IsValidServer(IExternalServer server) => true;
        public DisparityResponse OnServersDisparity(Document document, IList<Guid> serverIds) => DisparityResponse.DoNothing;
        public void OnServersChanged(Document document, ServerChangeCause cause, IList<Guid> serverIds) { }

        public string GetDescription() => "Servicio para gestión de niveles GABIM";
        public string GetName() => ServiceName;
        public Guid GetServerId() => new Guid("B2C3D4E5-F6A1-4321-8765-0987654321BC");
        public ExternalServiceId GetServiceId() => new ExternalServiceId(new Guid("E6F7A8B9-C0D1-4123-8456-0123456789BC"));
        public string GetVendorId() => "GABIM";
    }
}
