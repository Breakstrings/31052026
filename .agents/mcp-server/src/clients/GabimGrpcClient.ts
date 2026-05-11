import * as grpc from "@grpc/grpc-js";
import * as protoLoader from "@grpc/proto-loader";
import { existsSync } from "node:fs";
import path from "node:path";
import { randomUUID } from "node:crypto";
import { fileURLToPath } from "node:url";
import type { ServiceError } from "@grpc/grpc-js";

export interface Point3D {
  x: number;
  y: number;
  z: number;
}

export interface LineCurve {
  start: Point3D;
  end: Point3D;
}

export interface ArcCurve {
  center: Point3D;
  start: Point3D;
  end: Point3D;
  radius_m: number;
  normal?: Point3D;
}

export interface NurbSplineCurve {
  control_points: Point3D[];
  knots: number[];
  degree: number;
}

export interface CurveDefinition {
  line?: LineCurve;
  arc?: ArcCurve;
  spline?: NurbSplineCurve;
  geometry_type?: {
    line?: LineCurve;
    arc?: ArcCurve;
    spline?: NurbSplineCurve;
  };
}

export interface DatumPayload {
  idempotency_key?: string;
  element_name: string;
  host_level_ref?: string;
  host_grid_ref?: string;
  offset_mm?: number;
  geometry: CurveDefinition;
  lod500_metadata?: Record<string, string>;
}

export interface BatchDatumRequest {
  datums: DatumPayload[];
  chunk_size?: number;
  enforce_parametric_binding?: boolean;
  timeout_seconds?: number;
}

export interface BatchDatumResponse {
  correlation_id: string;
  total_processed: number;
  tolerance_clamped: number;
  parametric_bindings_applied: number;
  fatal_errors: string[];
}

type UnaryDatumMethod = (
  request: BatchDatumRequest,
  metadata: grpc.Metadata,
  options: grpc.CallOptions,
  callback: (err: ServiceError | null, response: BatchDatumResponse) => void
) => grpc.ClientUnaryCall;

function resolveProtoPath(): string {
  const dirname = path.dirname(fileURLToPath(import.meta.url));
  const candidates = [
    path.resolve(process.cwd(), "protos/gabim_datum.proto"),
    path.resolve(dirname, "../protos/gabim_datum.proto"),
    path.resolve(dirname, "../../protos/gabim_datum.proto"),
    path.resolve(dirname, "../../../protos/gabim_datum.proto"),
  ];

  const protoPath = candidates.find((candidate) => existsSync(candidate));
  if (!protoPath) {
    throw new Error(`No se encontro gabim_datum.proto en: ${candidates.join(", ")}`);
  }

  return protoPath;
}

function getDatumServiceClientConstructor(): new (
  address: string,
  credentials: grpc.ChannelCredentials
) => grpc.Client {
  const packageDefinition = protoLoader.loadSync(resolveProtoPath(), {
    keepCase: true,
    longs: String,
    enums: String,
    defaults: true,
    oneofs: true,
  });

  const loadedPackage = grpc.loadPackageDefinition(packageDefinition) as any;
  const constructor = loadedPackage.gabim?.datum?.v1?.DatumService;
  if (!constructor) {
    throw new Error("No se encontro gabim.datum.v1.DatumService en el contrato protobuf.");
  }

  return constructor;
}

export class GabimGrpcClient {
  private readonly client: grpc.Client;

  constructor(
    host = process.env.GABIM_GRPC_HOST ?? "127.0.0.1",
    port = Number(process.env.GABIM_GRPC_PORT ?? 5000)
  ) {
    const DatumServiceClient = getDatumServiceClientConstructor();
    this.client = new DatumServiceClient(
      `${host}:${port}`,
      grpc.credentials.createInsecure()
    );
  }

  async submitDatumBatch(request: BatchDatumRequest): Promise<BatchDatumResponse> {
    const timeoutSeconds = request.timeout_seconds ?? 15;
    const correlationId = randomUUID();
    const metadata = new grpc.Metadata();
    metadata.set("x-correlation-id", correlationId);

    const fullRequest: BatchDatumRequest = {
      datums: request.datums.map((datum) => ({
        ...datum,
        idempotency_key: datum.idempotency_key ?? randomUUID(),
        geometry: this.normalizeGeometry(datum.geometry),
      })),
      chunk_size: request.chunk_size ?? 1000,
      enforce_parametric_binding: request.enforce_parametric_binding ?? false,
      timeout_seconds: timeoutSeconds,
    };

    const deadline = new Date(Date.now() + timeoutSeconds * 1000);
    const submitDatumBatch =
      ((this.client as any).SubmitDatumBatch ?? (this.client as any).submitDatumBatch) as
        | UnaryDatumMethod
        | undefined;

    if (!submitDatumBatch) {
      throw new Error("El cliente gRPC no expone SubmitDatumBatch/submitDatumBatch.");
    }

    return new Promise((resolve, reject) => {
      submitDatumBatch.call(
        this.client,
        fullRequest,
        metadata,
        { deadline },
        (err: ServiceError | null, response: BatchDatumResponse) => {
          if (err) {
            reject(new Error(`GABIM gRPC Error: ${err.message} (code: ${err.code})`));
            return;
          }

          resolve({
            correlation_id: response.correlation_id || correlationId,
            total_processed: response.total_processed ?? 0,
            tolerance_clamped: response.tolerance_clamped ?? 0,
            parametric_bindings_applied: response.parametric_bindings_applied ?? 0,
            fatal_errors: response.fatal_errors ?? [],
          });
        }
      );
    });
  }

  close(): void {
    this.client.close();
  }

  private normalizeGeometry(geometry: CurveDefinition): CurveDefinition {
    const nested = geometry.geometry_type;
    if (nested?.line) {
      return { line: nested.line };
    }

    if (nested?.arc) {
      return { arc: this.withDefaultArcNormal(nested.arc) };
    }

    if (nested?.spline) {
      return { spline: nested.spline };
    }

    if (geometry.line) {
      return { line: geometry.line };
    }

    if (geometry.arc) {
      return { arc: this.withDefaultArcNormal(geometry.arc) };
    }

    if (geometry.spline) {
      return { spline: geometry.spline };
    }

    throw new Error("DatumPayload.geometry debe definir line, arc o spline.");
  }

  private withDefaultArcNormal(arc: ArcCurve): ArcCurve {
    return {
      ...arc,
      normal: arc.normal ?? { x: 0, y: 0, z: 1 },
    };
  }
}

export const gabimGrpcClient = new GabimGrpcClient();
