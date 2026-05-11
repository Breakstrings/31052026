/**
 * createGrid.ts — Tool MCP: bim_createGrid
 *
 * Crea un único eje/grilla en Revit 2026 vía el Orquestador GABIM.
 * - Coordenadas en METROS (C# aplica UnitUtils.ConvertToInternalUnits internamente).
 * - Hosteo Híbrido: colocación absoluta + metadatos paramétricos como SharedParameters.
 * - Idempotencia: UUID v4 generado por cliente para UPSERT determinista.
 * - Tolerancia: offsetMm < 1.6mm es ignorado por Revit (documentado en schema).
 */

import { McpServer } from "@modelcontextprotocol/sdk/server/mcp.js";
import { z } from "zod";
import { randomUUID } from "crypto";
import { gabimGrpcClient } from "../clients/GabimGrpcClient.js";
import { gridItemToDatumPayload } from "./datumPayloadFactory.js";

/** Schema Zod alineado con GridItem del contrato gabim_datum.proto */
const CreateGridSchema = {
  name: z
    .string()
    .min(1)
    .describe("Nombre del eje (ej: E-1, 1-A-B, A)"),

  type: z
    .enum(["line", "arc"])
    .default("line")
    .describe("Tipo de geometría base"),

  // Coordenadas en METROS. C# convierte con UnitUtils.ConvertToInternalUnits()
  startX: z.number().describe("Coordenada X del punto inicio en metros"),
  startY: z.number().describe("Coordenada Y del punto inicio en metros"),
  endX:   z.number().describe("Coordenada X del punto final en metros"),
  endY:   z.number().describe("Coordenada Y del punto final en metros"),

  // Punto medio para arcos (Arc de 3 puntos: simple pero suficiente para ejes de grilla)
  midX: z
    .number()
    .optional()
    .describe("Coordenada X del punto medio en metros (solo si type=arc)"),
  midY: z
    .number()
    .optional()
    .describe("Coordenada Y del punto medio en metros (solo si type=arc)"),

  // Configuración de burbujas de anotación
  bubbleStart:  z.boolean().default(true).describe("Mostrar burbuja en el extremo inicial"),
  bubbleEnd:    z.boolean().default(true).describe("Mostrar burbuja en el extremo final"),
  bubbleOffsetM: z.number().default(1.0).describe("Desfase de burbuja en metros"),

  // Hosteo Híbrido — Metadatos paramétricos diferidos (NO activan el constraint solver)
  nombreNivel: z
    .string()
    .describe("Nombre del nivel anfitrión para trazabilidad BIM (SharedParameter: GABIM_HostLevelRef)"),
  origen:  z.string().describe("Etiqueta del punto de inicio (ej: A)"),
  destino: z.string().describe("Etiqueta del punto de fin (ej: B)"),

  // Observabilidad / trazabilidad GalaxyDB
  idGalaxy: z
    .string()
    .optional()
    .describe("ID de trazabilidad en GalaxyDB para auditoría LOD 500"),
};

export function register(server: McpServer): void {
  server.tool(
    "bim_createGrid",
    "Crea un eje de grilla en Revit 2026 vía GABIM. Coordenadas en METROS. " +
    "Estrategia híbrida: colocación absoluta + metadatos paramétricos como SharedParameters. " +
    "El Orquestador Rust aplica sanitización de tolerancia (>2mm) antes de enviar al hilo STA de Revit.",
    CreateGridSchema,
    async (args) => {
      try {
        const idempotencyKey = randomUUID();

        const gridItem = {
          name:           args.name,
          start_x_m:     args.startX,
          start_y_m:     args.startY,
          end_x_m:       args.endX,
          end_y_m:       args.endY,
          bubble_start:  args.bubbleStart,
          bubble_end:    args.bubbleEnd,
          bubble_offset_m: args.bubbleOffsetM,
          nombre_nivel:  args.nombreNivel,
          origen:        args.origen,
          destino:       args.destino,
          is_curve:      args.type === "arc",
          mid_x_m:       args.midX,
          mid_y_m:       args.midY,
        };

        const response = await gabimGrpcClient.submitDatumBatch({
          datums: [gridItemToDatumPayload(gridItem, {
            idempotencyKey,
            idGalaxy: args.idGalaxy,
          })],
          chunk_size: 1,
          enforce_parametric_binding: false,
          timeout_seconds: 12,
        });

        const galaxyMeta = args.idGalaxy ? `\n🌌 GalaxyDB ID: ${args.idGalaxy}` : "";
        const errorsInfo = response.fatal_errors.length > 0
          ? `\n⚠️ Errores: ${response.fatal_errors.join(", ")}`
          : "";

        return {
          content: [{
            type: "text",
            text:
              `✅ Eje '${args.name}' encolado en GABIM.\n` +
              `🔑 Idempotencia: ${idempotencyKey}\n` +
              `🔗 Correlación: ${response.correlation_id}\n` +
              `📊 Procesados: ${response.total_processed}` +
              errorsInfo +
              galaxyMeta,
          }],
        };
      } catch (error) {
        return {
          content: [{
            type: "text",
            text: `❌ Error GABIM creando eje '${args.name}': ${
              error instanceof Error ? error.message : String(error)
            }`,
          }],
          isError: true,
        };
      }
    }
  );
}
