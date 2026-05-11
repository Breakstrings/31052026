using System.Collections.Generic;
using Gabim.Datum.V1;

namespace GABIM.Arquitectura.Mcp.Services.Grpc
{
    public interface IDatumBatchHandler
    {
        int EnqueueDatums(IReadOnlyCollection<DatumPayload> datums);
    }
}
