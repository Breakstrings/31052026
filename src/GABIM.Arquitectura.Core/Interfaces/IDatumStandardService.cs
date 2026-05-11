using Autodesk.Revit.DB;

namespace GABIM.Arquitectura.Core.Interfaces
{
    public interface IDatumStandardService : IGabimService
    {
        void SyncProjectDatums(Document document, string jsonFilePath);
    }
}
