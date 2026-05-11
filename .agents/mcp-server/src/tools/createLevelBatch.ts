/**
 * createLevelBatch.ts — Tool MCP: bim_createLevelsBatch
 *
 * Ingesta masiva de niveles — Estrategia de alto rendimiento:
 * Envía N niveles en una sola llamada HTTP al orquestador Rust,
 * que los serializa en streaming gRPC hacia el hilo STA de Revit.
 * Evita N transacciones individuales → 1 transacción atómica masiva.
 */

import { McpServer } from "@modelcontextprotocol/sdk/server/mcp.js";
import { z } from "zod";
import { gabimGrpcClient } from "../clients/GabimGrpcClient.js";
import { levelItemToDatumPayload } from "./datumPayloadFactory.js";

const LevelItemSchema = z.object({
  nombre_nivel:       z.string().min(1),
  elevacion_base_m:   z.number(),
  altura_entrepiso_m: z.number().default(3.0),
  tipo_nivel: z
    .enum(["Cimentacion", "Estructural", "Arquitectonico", "Cubierta", "Mecanico"])
    .default("Arquitectonico"),
  crear_planta: z.boolean().default(true),
  host_grid_ref: z.string().optional(),
});

export function register(server: McpServer): void {
  server.tool(
    "bim_createLevelsBatch",
    "Crea un lote masivo de niveles en Revit 2026 vía GABIM. Elevaciones en METROS. " +
    "Una sola transacción atómica para máximo rendimiento (>10,000 elem/min en hardware limitado). " +
    "Idempotente: niveles ya existentes se actualizan (UPSERT).",
    {
      levels: z
        .array(LevelItemSchema)
        .min(1)
        .describe("Array de niveles a crear/actualizar"),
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
          datums: args.levels.map((level) => levelItemToDatumPayload(level)),
          chunk_size: args.chunkSize,
          enforce_parametric_binding: false,
          timeout_seconds: args.timeoutSeconds,
        });

        const errorsSection = response.fatal_errors.length > 0
          ? `\n\n⚠️ Errores (${response.fatal_errors.length}):\n${response.fatal_errors.map(e => `  • ${e}`).join("\n")}`
          : "\n✔ Sin errores.";

        return {
          content: [{
            type: "text",
            text:
              `✅ Lote de Niveles procesado.\n` +
              `📊 Procesados: ${response.total_processed}/${args.levels.length}\n` +
              `🔗 Correlación: ${response.correlation_id}` +
              errorsSection,
          }],
        };
      } catch (error) {
        return {
          content: [{
            type: "text",
            text: `❌ Error GABIM en lote de niveles: ${
              error instanceof Error ? error.message : String(error)
            }`,
          }],
          isError: true,
        };
      }
    }
  );
}
