using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;

namespace GABIM.Arquitectura.Core.Interfaces
{
    public interface IISO19650Compliant
    {
        void SetISO19650Container(ElementId id, string containerInfo);
    }

    public interface ILevelServiceLOD500 : IGabimService, IISO19650Compliant
    {
        ElementId CrearNivelLOD500(Document document, string nombre, double elevacionM, LevelLOD500Options opciones = null);
        bool EliminarNivel(Document document, string nombre);
        void SetAsBuiltData(ElementId levelId, string jsonAsBuilt);
        LODValidationResult ValidarNivelLOD500(Document document, ElementId levelId);
    }

    public interface IGridServiceLOD500 : IGabimService, IISO19650Compliant
    {
        ElementId CrearRejillaRectaLOD500(Document document, XYZ puntoInicio, XYZ puntoFin, string nombre, GridLOD500Options opciones = null);
        ElementId CrearRejillaCurvaLOD500(Document document, Curve curva, string nombre, GridLOD500Options opciones = null);
        bool EliminarRejilla(Document document, string nombre);
        void SetAsBuiltData(ElementId gridId, string jsonAsBuilt);
        LODValidationResult ValidarRejillaLOD500(Document document, ElementId gridId);
    }

    public class LevelLOD500Options
    {
        public bool CrearVistaPlanta { get; set; } = true;
        public double AlturaPisoM { get; set; }
        public string TipoNivel { get; set; } // "Cimentacion", "Estructural", "Cubierta"
    }

    public class GridLOD500Options
    {
        public double BurbujaOffsetM { get; set; } = 1.0;
        public bool BurbujaInicio { get; set; } = true;
        public bool BurbujaFin { get; set; } = true;
        public string NombreNivel { get; set; }
        public string Origen { get; set; }
        public string Destino { get; set; }
    }

    public class LODValidationResult
    {
        public bool IsCompliant { get; set; }
        public List<string> MissingFields { get; set; } = new List<string>();
        public double CompletionPercentage { get; set; }
    }
}
