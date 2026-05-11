import type { CurveDefinition, DatumPayload, Point3D } from "../clients/GabimGrpcClient.js";

const LEVEL_REFERENCE_LENGTH_M = 1;
const ARC_EPSILON = 1e-9;

export interface GridDatumInput {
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
}

export interface LevelDatumInput {
  nombre_nivel: string;
  elevacion_base_m: number;
  altura_entrepiso_m: number;
  tipo_nivel: string;
  crear_planta?: boolean;
  host_grid_ref?: string;
}

interface MapperOptions {
  idempotencyKey?: string;
  idGalaxy?: string;
}

export function gridItemToDatumPayload(
  item: GridDatumInput,
  options: MapperOptions = {}
): DatumPayload {
  return {
    idempotency_key: options.idempotencyKey,
    element_name: item.name,
    host_level_ref: item.nombre_nivel,
    host_grid_ref: "",
    offset_mm: 0,
    geometry: gridGeometry(item),
    lod500_metadata: stringifyMetadata({
      datum_type: "Grid",
      idGalaxy: options.idGalaxy,
      origen: item.origen,
      destino: item.destino,
      bubble_start: item.bubble_start ?? true,
      bubble_end: item.bubble_end ?? true,
      bubble_offset_m: item.bubble_offset_m ?? 1,
      arc_mid_x_m: item.is_curve ? item.mid_x_m : undefined,
      arc_mid_y_m: item.is_curve ? item.mid_y_m : undefined,
    }),
  };
}

export function levelItemToDatumPayload(
  item: LevelDatumInput,
  options: MapperOptions = {}
): DatumPayload {
  const elevation = item.elevacion_base_m;

  return {
    idempotency_key: options.idempotencyKey,
    element_name: item.nombre_nivel,
    host_level_ref: item.nombre_nivel,
    host_grid_ref: item.host_grid_ref ?? "",
    offset_mm: 0,
    geometry: {
      line: {
        start: { x: 0, y: 0, z: elevation },
        end: { x: LEVEL_REFERENCE_LENGTH_M, y: 0, z: elevation },
      },
    },
    lod500_metadata: stringifyMetadata({
      datum_type: "Level",
      base_elevation_m: elevation,
      altura_entrepiso_m: item.altura_entrepiso_m,
      tipo_nivel: item.tipo_nivel,
      crear_planta: item.crear_planta ?? true,
      idGalaxy: options.idGalaxy,
    }),
  };
}

function gridGeometry(item: GridDatumInput): CurveDefinition {
  const start = point(item.start_x_m, item.start_y_m, 0);
  const end = point(item.end_x_m, item.end_y_m, 0);

  if (!item.is_curve) {
    return { line: { start, end } };
  }

  if (item.mid_x_m === undefined || item.mid_y_m === undefined) {
    throw new Error(`La grilla curva '${item.name}' requiere mid_x_m y mid_y_m.`);
  }

  const mid = point(item.mid_x_m, item.mid_y_m, 0);
  const { center, radius_m } = circleFromThreePoints(start, mid, end);

  return {
    arc: {
      center,
      start,
      end,
      radius_m,
      normal: { x: 0, y: 0, z: 1 },
    },
  };
}

function circleFromThreePoints(
  start: Point3D,
  mid: Point3D,
  end: Point3D
): { center: Point3D; radius_m: number } {
  const determinant =
    2 *
    (start.x * (mid.y - end.y) +
      mid.x * (end.y - start.y) +
      end.x * (start.y - mid.y));

  if (Math.abs(determinant) < ARC_EPSILON) {
    throw new Error("Los tres puntos del arco son colineales o demasiado cercanos.");
  }

  const startSq = start.x * start.x + start.y * start.y;
  const midSq = mid.x * mid.x + mid.y * mid.y;
  const endSq = end.x * end.x + end.y * end.y;

  const centerX =
    (startSq * (mid.y - end.y) +
      midSq * (end.y - start.y) +
      endSq * (start.y - mid.y)) /
    determinant;
  const centerY =
    (startSq * (end.x - mid.x) +
      midSq * (start.x - end.x) +
      endSq * (mid.x - start.x)) /
    determinant;

  const radius_m = Math.hypot(centerX - start.x, centerY - start.y);
  return {
    center: point(centerX, centerY, 0),
    radius_m,
  };
}

function point(x: number, y: number, z: number): Point3D {
  return { x, y, z };
}

function stringifyMetadata(
  metadata: Record<string, string | number | boolean | undefined>
): Record<string, string> {
  return Object.fromEntries(
    Object.entries(metadata)
      .filter(([, value]) => value !== undefined)
      .map(([key, value]) => [key, String(value)])
  );
}
