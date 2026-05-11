/**
 * GabimOrchestrator.ts
 * Cliente HTTP tipado para el Orquestador GABIM (MiServidorBimRust en puerto 8665).
 * Actúa como adaptador entre los MCP Tools y el contrato DatumPayload.proto.
 *
 * DECISIÓN ARQUITECTÓNICA: Se usa HTTP sobre el orquestador Rust en lugar de gRPC directo
 * desde Node.js, ya que Rust actúa como intermediario que aplica la sanitización y
 * convierte el lote en streaming gRPC hacia el hilo STA de Revit.
 */

// ---------------------------------------------------------------------------
// Contratos alineados con gabim_datum.proto (todas las coordenadas en METROS)
// ---------------------------------------------------------------------------

export interface Point3D {
  x: number;  // metros
  y: number;  // metros
  z: number;  // metros
}

export interface LineCurve {
  start: Point3D;
  end: Point3D;
}

/** ArcCurve robusto: usa centro/radio/ejes en lugar de 3 puntos (más estable con Arc.Create en Revit) */
export interface ArcCurve {
  center: Point3D;
  radius: number;     // metros
  start_angle: number;  // radianes
  end_angle: number;    // radianes
  x_axis: Point3D;    // vector unitario
  y_axis: Point3D;    // vector unitario
}

export type CurveDefinition =
  | { line: LineCurve; arc?: never }
  | { arc: ArcCurve; line?: never };

/** DatumPayload alineado con gabim_datum.proto — Coordenadas en METROS */
export interface DatumPayload {
  idempotency_key: string;             // UUID v4 para UPSERT determinista
  element_name: string;                // Ej: "E-1", "NIV-01"
  datum_type: "Grid" | "Level";
  geometry?: CurveDefinition;          // Obligatorio para Grid
  base_elevation_m?: number;           // Obligatorio para Level
  metadata: Record<string, string>;    // SharedParameters diferidos (hosteo híbrido)
}

/** Payload de lote hacia el endpoint REST del orquestador Rust */
export interface BatchDatumRequest {
  datums: DatumPayload[];
}

/** Respuesta del orquestador (equivalente a ConfirmacionDatumResponse.proto) */
export interface BatchDatumResponse {
  status: string;
  processed: number;
  errors: string[];
  tolerance_clamped?: boolean;
}

// ---------------------------------------------------------------------------
// Cliente HTTP
// ---------------------------------------------------------------------------

const ORCHESTRATOR_BASE = "https://localhost:8665";

// Bypass SSL para certificados auto-firmados en desarrollo
process.env.NODE_TLS_REJECT_UNAUTHORIZED = "0";

async function postJson<T>(path: string, body: unknown): Promise<T> {
  const response = await fetch(`${ORCHESTRATOR_BASE}${path}`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body),
  });

  if (!response.ok) {
    const errText = await response.text().catch(() => "Sin respuesta");
    throw new Error(`Orquestador GABIM respondió HTTP ${response.status}: ${errText}`);
  }

  return response.json() as Promise<T>;
}

async function getJson<T>(path: string): Promise<T> {
  const response = await fetch(`${ORCHESTRATOR_BASE}${path}`);
  if (!response.ok) throw new Error(`GET ${path} → HTTP ${response.status}`);
  return response.json() as Promise<T>;
}

/**
 * Envía un lote de Grillas al orquestador Rust.
 * El orquestador aplica sanitización de tolerancia (>2mm) y luego
 * reenvía vía gRPC streaming bidireccional al hilo STA de Revit.
 */
export async function submitGridBatch(
  items: Array<{
    name: string;
    start_x_m: number;
    start_y_m: number;
    end_x_m: number;
    end_y_m: number;
    bubble_start?: boolean;
    bubble_end?: boolean;
    bubble_offset_m?: number;
    nombre_nivel: string;
    origen: string;
    destino: string;
    is_curve?: boolean;
    mid_x_m?: number;
    mid_y_m?: number;
  }>
): Promise<BatchDatumResponse> {
  return postJson<BatchDatumResponse>("/api/batch/grids", { grids: items });
}

/**
 * Envía un lote de Niveles al orquestador Rust.
 */
export async function submitLevelBatch(
  items: Array<{
    nombre_nivel: string;
    elevacion_base_m: number;
    altura_entrepiso_m: number;
    tipo_nivel: string;
    crear_planta?: boolean;
  }>
): Promise<BatchDatumResponse> {
  return postJson<BatchDatumResponse>("/api/batch/levels", { levels: items });
}

/**
 * Dispara el pipeline ETL completo: lee grillas-niveles.json desde disco
 * y los sincroniza en Revit + PQS DB en una sola operación atómica.
 */
export async function orchestrateDatumPipeline(): Promise<BatchDatumResponse> {
  return postJson<BatchDatumResponse>("/api/orchestrate/datums", {});
}

/**
 * Recupera el dataset completo de datums persistidos en PQS (PostgreSQL).
 */
export async function getFullBimDatum(): Promise<unknown> {
  return getJson<unknown>("/api/galaxy/datum");
}

/**
 * Verifica el estado de salud del orquestador Rust.
 */
export async function checkOrchestratorHealth(): Promise<string> {
  const response = await fetch(`${ORCHESTRATOR_BASE}/health`);
  return response.text();
}
