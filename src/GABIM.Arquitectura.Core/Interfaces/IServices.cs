using Autodesk.Revit.DB;
using Autodesk.Revit.DB.ExternalService;

namespace GABIM.Arquitectura.Core.Interfaces
{
    public interface IGabimService : IMultiServerService
    {
        string ServiceName { get; }
    }

    public interface IGridService : IGabimService
    {
        ElementId CreateGrid(XYZ start, XYZ end);
        ICollection<ElementId> GetAllGrids(Document doc);
        XYZ GetGridIntersection(ElementId gridId1, ElementId gridId2);
    }

    public interface ILevelService : IGabimService
    {
        ElementId CreateLevel(double elevation, string name);
        ICollection<ElementId> GetAllLevels(Document doc);
        Level GetLevelByName(Document doc, string name);
    }
}
