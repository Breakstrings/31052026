/**
 * orchestrateDatums.ts — Tool MCP: bim_orchestrateDatums
 *
 * Dispara el pipeline ETL completo de datos de Datums:
 * Lee grillas-niveles.json desde disco en el servidor Rust,
 * los persiste en PQS (PostgreSQL) y los sincroniza en Revit.
 * Es el equivalente al botón "▶ ETL Pipeline" del WPF BIM-BOT.
 */

import { McpServer } from "@modelcontextprotocol/sdk/server/mcp.js";
import { orchestrateDatumPipeline } from "../clients/GabimOrchestrator.js";

export function register(server: McpServer): void {
  server.tool(
    "bim_orchestrateDatums",
    "Dispara el pipeline ETL completo GABIM: lee grillas-niveles.json desde disco, " +
    "persiste en PostgreSQL (PQS) y sincroniza en Revit 2026 en una sola operación. " +
    "Equivalente al botón ETL del panel BIM-BOT WPF.",
    {},
    async () => {
      try {
        const response = await orchestrateDatumPipeline();

        const errorsSection = response.errors.length > 0
          ? `\n\n⚠️ Errores (${response.errors.length}):\n${response.errors.map(e => `  • ${e}`).join("\n")}`
          : "\n✔ Pipeline completado sin errores.";

        return {
          content: [{
            type: "text",
            text:
              `✅ Pipeline ETL GABIM completado.\n` +
              `📊 Elementos procesados: ${response.processed}\n` +
              `🏷️  Estado: ${response.status}` +
              errorsSection,
          }],
        };
      } catch (error) {
        return {
          content: [{
            type: "text",
            text: `❌ Error en Pipeline ETL GABIM: ${
              error instanceof Error ? error.message : String(error)
            }`,
          }],
          isError: true,
        };
      }
    }
  );
}
