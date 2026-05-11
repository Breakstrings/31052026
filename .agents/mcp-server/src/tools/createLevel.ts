/**
 * createLevel.ts — Tool MCP: bim_createLevel
 *
 * Crea un único nivel (plano Z=const) en Revit 2026 vía el Orquestador GABIM.
 * - Elevación en METROS (C# aplica UnitUtils.ConvertToInternalUnits internamente).
 * - Hosteo Híbrido: creación absoluta + metadatos de grilla de referencia como SharedParameters.
 * - Idempotencia: UUID v4 generado por cliente para UPSERT determinista.
 */

import { McpServer } from "@modelcontextprotocol/sdk/server/mcp.js";
import { z } from "zod";
import { randomUUID } from "crypto";
import { gabimGrpcClient } from "../clients/GabimGrpcClient.js";
import { levelItemToDatumPayload } from "./datumPayloadFactory.js";

/** Schema Zod alineado con LevelItem del contrato gabim_datum.proto */
const CreateLevelSchema = {
  name: z
    .string()
    .min(1)
    .describe("Nombre del nivel (ej: NIV-01, Cimentacion, Cubierta)"),

  // Elevación en METROS. C# convierte con UnitUtils.ConvertToInternalUnits()
  elevation: z
    .number()
    .describe("Elevación base en metros (positivo = sobre NPA, negativo = subterráneo)"),

  floorHeight: z
    .number()
    .default(3.0)
    .describe("Altura de entrepiso en metros (para cálculo de altura total del edificio)"),

  type: z
    .enum(["Cimentacion", "Estructural", "Arquitectonico", "Cubierta", "Mecanico"])
    .default("Arquitectonico")
    .describe("Categoría del nivel según clasificación BIM LOD 500"),

  crearPlanta: z
    .boolean()
    .default(true)
    .describe("Si true, Revit genera automáticamente una Vista de Planta asociada"),

  // Hosteo Híbrido — Metadatos paramétricos diferidos
  hostGridRef: z
    .string()
    .optional()
    .describe("Nombre de la grilla de referencia para metadatos paramétricos (SharedParameter: GABIM_HostGridRef)"),

  // Observabilidad / trazabilidad GalaxyDB
  idGalaxy: z
    .string()
    .optional()
    .describe("ID de trazabilidad en GalaxyDB para auditoría LOD 500"),
};

export function register(server: McpServer): void {
  server.tool(
    "bim_createLevel",
    "Crea un nivel en Revit 2026 vía GABIM. Elevación en METROS. " +
    "Inyecta SharedParameters para hosteo diferido sin activar el constraint solver. " +
    "Soporta creación automática de Vista de Planta asociada.",
    CreateLevelSchema,
    async (args) => {
      try {
        const idempotencyKey = randomUUID();

        const levelItem = {
          nombre_nivel:      args.name,
          elevacion_base_m:  args.elevation,
          altura_entrepiso_m: args.floorHeight,
          tipo_nivel:        args.type,
          crear_planta:      args.crearPlanta,
          host_grid_ref:     args.hostGridRef,
        };

        const response = await gabimGrpcClient.submitDatumBatch({
          datums: [levelItemToDatumPayload(levelItem, {
            idempotencyKey,
            idGalaxy: args.idGalaxy,
          })],
          chunk_size: 1,
          enforce_parametric_binding: false,
          timeout_seconds: 12,
        });

        const galaxyMeta = args.idGalaxy ? `\n🌌 GalaxyDB ID: ${args.idGalaxy}` : "";
        const gridRef    = args.hostGridRef ? `\n🔗 Grilla de Referencia: ${args.hostGridRef}` : "";
        const errorsInfo = response.fatal_errors.length > 0
          ? `\n⚠️ Errores: ${response.fatal_errors.join(", ")}`
          : "";
        const plantaInfo = args.crearPlanta ? " + Vista de Planta generada" : "";

        return {
          content: [{
            type: "text",
            text:
              `✅ Nivel '${args.name}' creado a ${args.elevation}m${plantaInfo}.\n` +
              `🔑 Idempotencia: ${idempotencyKey}\n` +
              `🔗 Correlación: ${response.correlation_id}\n` +
              `📊 Procesados: ${response.total_processed}` +
              errorsInfo +
              gridRef +
              galaxyMeta,
          }],
        };
      } catch (error) {
        return {
          content: [{
            type: "text",
            text: `❌ Error GABIM creando nivel '${args.name}': ${
              error instanceof Error ? error.message : String(error)
            }`,
          }],
          isError: true,
        };
      }
    }
  );
}
