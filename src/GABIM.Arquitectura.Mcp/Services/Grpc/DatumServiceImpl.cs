using System;
using System.Linq;
using System.Threading.Tasks;
using Autodesk.Revit.UI;
using Gabim.Datum.V1;
using Grpc.Core;

namespace GABIM.Arquitectura.Mcp.Services.Grpc
{
    public class DatumServiceImpl : DatumService.DatumServiceBase
    {
        private readonly ExternalEvent? _externalEvent;
        private readonly IDatumBatchHandler? _handler;

        public DatumServiceImpl(ExternalEvent? externalEvent = null, IDatumBatchHandler? handler = null)
        {
            _externalEvent = externalEvent;
            _handler = handler;
        }

        public override Task<BatchDatumResponse> SubmitDatumBatch(BatchDatumRequest request, ServerCallContext context)
        {
            var response = new BatchDatumResponse
            {
                CorrelationId = ResolveCorrelationId(context),
                TotalProcessed = 0,
                ToleranceClamped = 0,
                ParametricBindingsApplied = request.EnforceParametricBinding ? request.Datums.Count : 0
            };

            if (_externalEvent == null || _handler == null)
            {
                response.FatalErrors.Add("DatumService no tiene ExternalEvent/handler STA registrado. Inicie el servidor desde Revit.");
                return Task.FromResult(response);
            }

            var validDatums = request.Datums
                .Where(datum => !string.IsNullOrWhiteSpace(datum.ElementName))
                .ToList();

            if (validDatums.Count == 0)
            {
                response.FatalErrors.Add("BatchDatumRequest no contiene datums validos con element_name.");
                return Task.FromResult(response);
            }

            response.TotalProcessed = _handler.EnqueueDatums(validDatums);
            _externalEvent.Raise();

            return Task.FromResult(response);
        }

        private static string ResolveCorrelationId(ServerCallContext context)
        {
            Metadata.Entry? header = context.RequestHeaders
                .FirstOrDefault(entry => entry.Key.Equals("x-correlation-id", StringComparison.OrdinalIgnoreCase));

            return string.IsNullOrWhiteSpace(header?.Value)
                ? Guid.NewGuid().ToString("D")
                : header.Value;
        }
    }
}
