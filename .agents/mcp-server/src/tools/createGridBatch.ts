/**
 * createGridBatch.ts — Tool MCP: bim_createGridsBatch
 *
 * Ingesta masiva de ejes de grilla — Estrategia de alto rendimiento:
 * Envía N grillas en una sola llamada al orquestador Rust,
 * que aplica sanitización de tolerancia (filtro >2mm) antes de
 * enviar el stream gRPC al hilo STA de Revit en una transacción atómica.
 */

import { McpServer } from "@modelcontextprotocol/sdk/server/mcp.js";
import { z } from "zod";
import { gabimGrpcClient } from "../clients/GabimGrpcClient.js";
import { gridItemToDatumPayload } from "./datumPayloadFactory.js";

const GridItemSchema = z.object({
  name:            z.string().min(1).describe("Nombre del segmento, ej: 1-A-B"),
  start_x_m:       z.number().describe("X inicio en metros"),
  start_y_m:       z.number().describe("Y inicio en metros"),
  end_x_m:         z.number().describe("X fin en metros"),
  end_y_m:         z.number().describe("Y fin en metros"),
  bubble_start:    z.boolean().default(true),
  bubble_end:      z.boolean().default(true),
  bubble_offset_m: z.number().default(1.0),
  nombre_nivel:    z.string().describe("Nombre del nivel anfitrión (metadato híbrido)"),
  origen:          z.string().describe("Etiqueta del punto inicial, ej: A"),
  destino:         z.string().describe("Etiqueta del punto final, ej: B"),
  is_curve:        z.boolean().default(false),
  mid_x_m:         z.number().default(0).describe("X punto medio en metros (solo si is_curve=true)"),
  mid_y_m:         z.number().default(0).describe("Y punto medio en metros (solo si is_curve=true)"),
});

export function register(server: McpServer): void {
  server.tool(
    "bim_createGridsBatch",
    "Crea un lote masivo de segmentos de grilla en Revit 2026 vía GABIM. Coordenadas en METROS. " +
    "El Orquestador Rust aplica sanitización de tolerancia (<2mm filtrado). " +
    "Una transacción atómica por lote para evitar saturación del constraint solver.",
    {
      grids: z
        .array(GridItemSchema)
        .min(1)
        .describe("Array de segmentos de grilla a crear"),
      chunkSize: z
        .number()
        .int()
        .positive()
        .default(1000)
        .describe("Tamano de chunk gRPC recomendado: 1000"),
      timeoutSeconds: z
        .number()
        .int()
        .positive()
        .default(15)
        .describe("Deadline dinamico del lote en segundos"),
    },
    async (args) => {
      try {
        const response = await gabimGrpcClient.submitDatumBatch({
          datums: args.grids.map((grid) => gridItemToDatumPayload(grid)),
          chunk_size: args.chunkSize,
          enforce_parametric_binding: false,
          timeout_seconds: args.timeoutSeconds,
        });

        const errorsSection = response.fatal_errors.length > 0
          ? `\n\n⚠️ Errores (${response.fatal_errors.length}):\n${response.fatal_errors.map(e => `  • ${e}`).join("\n")}`
          : "\n✔ Sin errores.";

        const clampedInfo = response.tolerance_clamped > 0
          ? `\n⚡ Tolerancia: ${response.tolerance_clamped} microsegmentos fueron ignorados (< 1.6mm).`
          : "";

        return {
          content: [{
            type: "text",
            text:
              `✅ Lote de Grillas procesado.\n` +
              `📊 Procesados: ${response.total_processed}/${args.grids.length}\n` +
              `🔗 Correlación: ${response.correlation_id}` +
              clampedInfo +
              errorsSection,
          }],
        };
      } catch (error) {
        return {
          content: [{
            type: "text",
            text: `❌ Error GABIM en lote de grillas: ${
              error instanceof Error ? error.message : String(error)
            }`,
          }],
          isError: true,
        };
      }
    }
  );
}
