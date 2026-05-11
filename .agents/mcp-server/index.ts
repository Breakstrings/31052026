/**
 * index.ts — Servidor MCP GABIM v4.0
 *
 * Arquitectura modular: cada tool se define en src/tools/ y se registra aquí.
 * El cliente gRPC en src/clients/GabimGrpcClient.ts envia las escrituras Datum
 * contra DatumService.SubmitDatumBatch. GabimOrchestrator.ts se conserva para
 * diagnostico/consulta HTTP del orquestador Rust.
 *
 * Flujo de datos:
 *   Agente IA -> MCP Tool -> GabimGrpcClient (gRPC) -> Revit STA
 *   Diagnostico/ETL -> GabimOrchestrator (HTTP) -> Rust
 */

import { McpServer } from "@modelcontextprotocol/sdk/server/mcp.js";
import { StdioServerTransport } from "@modelcontextprotocol/sdk/server/stdio.js";

// Bypass SSL para certificados auto-firmados en desarrollo local
process.env.NODE_TLS_REJECT_UNAUTHORIZED = "0";

// Importar y registrar todos los tools modulares
import { register as registerCreateGrid }      from "./src/tools/createGrid.js";
import { register as registerCreateLevel }     from "./src/tools/createLevel.js";
import { register as registerCreateGridBatch } from "./src/tools/createGridBatch.js";
import { register as registerCreateLevelBatch } from "./src/tools/createLevelBatch.js";
import { register as registerOrchestrateDatums } from "./src/tools/orchestrateDatums.js";

// Importar herramientas de diagnóstico/consulta del cliente
import { getFullBimDatum, checkOrchestratorHealth } from "./src/clients/GabimOrchestrator.js";

// ---------------------------------------------------------------------------
// Inicialización del Servidor MCP
// ---------------------------------------------------------------------------

const server = new McpServer({
  name: "gabim-mcp-orchestrator",
  version: "4.0.0",
});

// ---------------------------------------------------------------------------
// Registro de Tools Modulares (Datum Infrastructure)
// ---------------------------------------------------------------------------
registerCreateGrid(server);
registerCreateLevel(server);
registerCreateGridBatch(server);
registerCreateLevelBatch(server);
registerOrchestrateDatums(server);

// ---------------------------------------------------------------------------
// Tools de Consulta / Diagnóstico (definidas inline por su simplicidad)
// ---------------------------------------------------------------------------

server.tool(
  "bim_getFullDatum",
  "Consulta el dataset completo de Niveles y Grillas persistido en PQS (PostgreSQL). " +
  "Devuelve los datos tal como están almacenados en BIM-BOT DB.",
  {},
  async () => {
    try {
      const data = await getFullBimDatum();
      return {
        content: [{
          type: "text",
          text: JSON.stringify(data, null, 2),
        }],
      };
    } catch (error) {
      return {
        content: [{
          type: "text",
          text: `❌ Error consultando BIM Datum: ${
            error instanceof Error ? error.message : String(error)
          }`,
        }],
        isError: true,
      };
    }
  }
);

server.tool(
  "bim_healthCheck",
  "Verifica el estado del Orquestador GABIM (MiServidorBimRust en https://localhost:8665). " +
  "Devuelve el mensaje de salud del sistema y confirma que Rust está activo.",
  {},
  async () => {
    try {
      const health = await checkOrchestratorHealth();
      return {
        content: [{
          type: "text",
          text: `🟢 Orquestador GABIM activo.\n📡 Respuesta: ${health}`,
        }],
      };
    } catch (error) {
      return {
        content: [{
          type: "text",
          text: `🔴 Orquestador GABIM inaccesible: ${
            error instanceof Error ? error.message : String(error)
          }\n\nVerifica que MiServidorBimRust está corriendo en https://localhost:8665`,
        }],
        isError: true,
      };
    }
  }
);

// ---------------------------------------------------------------------------
// Arranque
// ---------------------------------------------------------------------------

async function main() {
  const transport = new StdioServerTransport();
  await server.connect(transport);
  console.error("🚀 GABIM MCP Orchestrator Bridge v4.0 running on stdio");
  console.error("   Tools: bim_createGrid | bim_createLevel | bim_createGridsBatch | bim_createLevelsBatch | bim_orchestrateDatums | bim_getFullDatum | bim_healthCheck");
}

main().catch((error) => {
  console.error("Fatal Server error:", error);
  process.exit(1);
});
