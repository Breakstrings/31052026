use axum::{
    extract::State,
    http::StatusCode,
    response::sse::{Event, Sse},
    routing::{get, post},
    Json, Router,
};
use axum_server::tls_rustls::RustlsConfig;
use futures::stream::{self, Stream};
use rcgen::generate_simple_self_signed;
use serde::{Deserialize, Serialize};
use sqlx::postgres::PgPoolOptions;
use sqlx::{Pool, Postgres};
use std::convert::Infallible;
use std::net::SocketAddr;
use std::path::PathBuf;
use tower_http::cors::CorsLayer;
use axum::http::{header, Method};
use tokio::sync::broadcast;

mod grpc_client;
use grpc_client::gabim_datum::{LevelItem, GridItem};

#[derive(Serialize, Deserialize, sqlx::FromRow, Clone)]
struct NivelGABIM {
    nombre_nivel: String,
    elevacion_base_m: f64,
    altura_entrepiso_m: f64,
    tipo_nivel: String,
    #[serde(default)]
    crear_planta: bool,
}

#[derive(Serialize, Deserialize, sqlx::FromRow, Clone)]
struct GridSegmentGABIM {
    name: String,
    start_x_m: f64,
    start_y_m: f64,
    end_x_m: f64,
    end_y_m: f64,
    #[serde(default)]
    bubble_start: bool,
    #[serde(default)]
    bubble_end: bool,
    #[serde(default)]
    bubble_offset_m: f64,
    nombre_nivel: String,
    origen: String,
    destino: String,
    #[serde(default)]
    is_curve: Option<bool>,
    #[serde(default)]
    mid_x_m: Option<f64>,
    #[serde(default)]
    mid_y_m: Option<f64>,
}

#[derive(Serialize, Deserialize)]
struct LevelBatchPayload {
    levels: Vec<NivelGABIM>,
}

#[derive(Serialize, Deserialize)]
struct GridBatchPayload {
    grids: Vec<GridSegmentGABIM>,
}

#[derive(Deserialize)]
struct GrillasNivelesJson {
    levels: Vec<NivelGABIM>,
    grids: Vec<GridSegmentGABIM>,
}

#[derive(Serialize, Deserialize)]
struct DeletePayload {
    names: Vec<String>,
}

#[derive(Serialize)]
struct BatchResult {
    status: String,
    processed: i32,
    errors: Vec<String>,
}

#[derive(Clone)]
struct AppState {
    pool: Pool<Postgres>,
    tx: broadcast::Sender<String>,
}

#[tokio::main]
async fn main() {
    dotenvy::dotenv().ok();
    
    let database_url = "postgres://agente_antigravity:7EXxerRQq2@localhost/BIM-BOT";
    let pool = PgPoolOptions::new()
        .max_connections(10)
        .connect(&database_url)
        .await
        .expect("No se pudo conectar a BIM-BOT");

    // MIGRACIÓN PQS: Asegurar esquema y tablas estandarizadas
    sqlx::query("CREATE SCHEMA IF NOT EXISTS pqs_datums;").execute(&pool).await.unwrap();
    sqlx::query("CREATE SCHEMA IF NOT EXISTS pqs_familias;").execute(&pool).await.unwrap();
    sqlx::query("CREATE EXTENSION IF NOT EXISTS vector;").execute(&pool).await.unwrap();
    
    sqlx::query(r#"
        CREATE TABLE IF NOT EXISTS pqs_datums.elementos (
            id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
            revit_guid TEXT UNIQUE NOT NULL,
            project_id UUID NOT NULL,
            category TEXT NOT NULL,
            parameters JSONB NOT NULL DEFAULT '{}'::jsonb,
            embedding_384d vector(384),
            embedding_1024d vector(1024),
            embedding_2056d halfvec(2056),
            created_at TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP
        );
    "#).execute(&pool).await.unwrap();

    sqlx::query("CREATE INDEX IF NOT EXISTS idx_pqs_datums_params_gin ON pqs_datums.elementos USING GIN (parameters jsonb_path_ops);")
        .execute(&pool).await.unwrap();

    let (tx, _rx) = broadcast::channel(100);
    let state = AppState { pool, tx };

    println!("✅ Orquestador GABIM (Prompt 3.1) Activo");

    // Certificados
    let cert_dir = PathBuf::from("../certs");
    let cert_path = cert_dir.join("cert.pem");
    let key_path = cert_dir.join("key.pem");

    if !cert_path.exists() || !key_path.exists() {
        let cert = generate_simple_self_signed(vec!["localhost".to_string()]).unwrap();
        std::fs::create_dir_all(&cert_dir).unwrap();
        std::fs::write(&cert_path, cert.cert.pem()).unwrap();
        std::fs::write(&key_path, cert.key_pair.serialize_pem()).unwrap();
    }

    let tls_config = RustlsConfig::from_pem_file(cert_path, key_path).await.unwrap();

    // Configuración estricta de CORS (Permitiendo ambos orígenes para evitar conflictos de DNS)
    let cors = CorsLayer::new()
        .allow_origin("http://localhost:5173".parse::<axum::http::HeaderValue>().unwrap())
        .allow_origin("http://127.0.0.1:5173".parse::<axum::http::HeaderValue>().unwrap())
        .allow_methods([Method::GET, Method::POST, Method::OPTIONS])
        .allow_headers([header::CONTENT_TYPE, header::AUTHORIZATION, header::ACCEPT])
        .allow_credentials(true)
        .max_age(std::time::Duration::from_secs(3600));

    let app = Router::new()
        .route("/health", get(|| async { "GABIM Orchestrator 3.1 Online" }))
        .route("/progress", get(progress_handler))
        .route("/api/batch/levels", post(batch_niveles).delete(delete_niveles).options(|| async { StatusCode::NO_CONTENT }))
        .route("/api/batch/grids", post(batch_ejes).delete(delete_ejes).options(|| async { StatusCode::NO_CONTENT }))
        .route("/api/orchestrate/datums", post(orchestrate_datums).options(|| async { StatusCode::NO_CONTENT }))
        .layer(cors)
        .with_state(state);

    let addr = SocketAddr::from(([127, 0, 0, 1], 8665));
    println!("🚀 GABIM Orchestrator activo en https://{}", addr);
    
    axum_server::bind_rustls(addr, tls_config)
        .serve(app.into_make_service())
        .await
        .unwrap();
}

async fn progress_handler(State(state): State<AppState>) -> Sse<impl Stream<Item = Result<Event, Infallible>>> {
    let rx = state.tx.subscribe();
    let stream = stream::unfold(rx, |mut rx| async move {
        match rx.recv().await {
            Ok(msg) => Some((Ok(Event::default().data(msg)), rx)),
            Err(_) => None,
        }
    });
    Sse::new(stream).keep_alive(axum::response::sse::KeepAlive::default())
}

async fn batch_niveles(State(state): State<AppState>, Json(payload): Json<LevelBatchPayload>) -> Json<BatchResult> {
    let mut errors = Vec::new();
    let mut processed = 0;
    let mut grpc_items = Vec::new();

    for n in payload.levels {
        let nombre = n.nombre_nivel.clone();
        let dummy_embedding_384 = pgvector::Vector::from(vec![0.0f32; 384]);
        let dummy_embedding_2056 = pgvector::Vector::from(vec![0.0f32; 2056]); // halfvec supports up to 4000
        let data_json = serde_json::to_value(&n).unwrap_or_default();

        let res = sqlx::query(
            "INSERT INTO pqs_datums.elementos (revit_guid, project_id, category, parameters, embedding_384d, embedding_2056d) 
             VALUES ($1, $2, $3, $4, $5, $6) ON CONFLICT (revit_guid) DO UPDATE SET parameters = $4, embedding_384d = $5, embedding_2056d = $6"
        )
        .bind(&n.nombre_nivel) // Usando nombre como guid temporal
        .bind(uuid::Uuid::nil()) 
        .bind("Levels")
        .bind(&data_json).bind(&dummy_embedding_384).bind(&dummy_embedding_2056)
        .execute(&state.pool).await;

        match res {
            Ok(_) => {
                processed += 1;
                grpc_items.push(LevelItem {
                    nombre_nivel: n.nombre_nivel,
                    elevacion_base_m: n.elevacion_base_m,
                    altura_entrepiso_m: n.altura_entrepiso_m,
                    tipo_nivel: n.tipo_nivel,
                    crear_planta: n.crear_planta,
                });
                let _ = state.tx.send(format!("Nivel {} guardado en DB", nombre));
            },
            Err(e) => errors.push(format!("Error en nivel {}: {}", nombre, e)),
        }
    }

    if !grpc_items.is_empty() {
        let _ = grpc_client::send_levels_to_revit(grpc_items).await;
    }

    Json(BatchResult { status: "completed".to_string(), processed, errors })
}

async fn batch_ejes(State(state): State<AppState>, Json(payload): Json<GridBatchPayload>) -> Json<BatchResult> {
    let mut errors = Vec::new();
    let mut processed = 0;
    let mut grpc_items = Vec::new();

    for g in payload.grids {
        let grid_name = g.name.clone();
        let nivel_name = g.nombre_nivel.clone();

        // VALIDACIÓN: ¿Existe el nivel?
        let nivel_exists: (i64,) = sqlx::query_as("SELECT COUNT(*) FROM gabim_datum.dim_niveles WHERE nombre_nivel = $1")
            .bind(&nivel_name).fetch_one(&state.pool).await.unwrap_or((0,));

        if nivel_exists.0 == 0 {
            errors.push(format!("Error en grilla {}: El nivel '{}' no existe.", grid_name, nivel_name));
            continue;
        }

        let eje_principal = grid_name.split('-').next().unwrap_or("?");
        let longitud = (g.end_x_m - g.start_x_m).abs() + (g.end_y_m - g.start_y_m).abs();

        let dummy_embedding_384 = pgvector::Vector::from(vec![0.0f32; 384]);
        let dummy_embedding_2056 = pgvector::Vector::from(vec![0.0f32; 2056]);

        let res = sqlx::query(
            "INSERT INTO pqs_datums.elementos (revit_guid, project_id, category, parameters, embedding_384d, embedding_2056d) 
             VALUES ($1, $2, $3, $4, $5, $6) ON CONFLICT (revit_guid) DO UPDATE SET parameters = $4, embedding_384d = $5, embedding_2056d = $6"
        )
        .bind(&grid_name)
        .bind(uuid::Uuid::nil())
        .bind("Grids")
        .bind(serde_json::to_value(&g).unwrap_or_default())
        .bind(&dummy_embedding_384)
        .bind(&dummy_embedding_2056)
        .execute(&state.pool).await;

        match res {
            Ok(_) => {
                processed += 1;
                grpc_items.push(GridItem {
                    name: g.name,
                    start_x_m: g.start_x_m, start_y_m: g.start_y_m,
                    end_x_m: g.end_x_m, end_y_m: g.end_y_m,
                    bubble_start: g.bubble_start, bubble_end: g.bubble_end,
                    bubble_offset_m: g.bubble_offset_m,
                    nombre_nivel: nivel_name.clone(),
                    origen: g.origen, destino: g.destino,
                    is_curve: g.is_curve.unwrap_or(false),
                    mid_x_m: g.mid_x_m.unwrap_or(0.0),
                    mid_y_m: g.mid_y_m.unwrap_or(0.0),
                });
                let _ = state.tx.send(format!("Grilla {} vinculada a {}", grid_name, nivel_name));
            },
            Err(e) => errors.push(format!("Error en grilla {}: {}", grid_name, e)),
        }
    }

    if !grpc_items.is_empty() {
        let _ = grpc_client::send_grids_to_revit(grpc_items).await;
    }

    Json(BatchResult { status: "completed".to_string(), processed, errors })
}

async fn delete_niveles(State(state): State<AppState>, Json(payload): Json<DeletePayload>) -> Json<BatchResult> {
    let mut errors = Vec::new();
    let mut processed = 0;

    for name in &payload.names {
        if let Err(e) = sqlx::query("DELETE FROM pqs_datums.elementos WHERE revit_guid = $1 AND category = 'Levels'")
            .bind(name).execute(&state.pool).await {
            errors.push(format!("Error deleting {} from DB: {}", name, e));
        } else {
            processed += 1;
        }
    }

    if !payload.names.is_empty() {
        if let Err(e) = grpc_client::send_delete_levels_to_revit(payload.names.clone()).await {
            errors.push(format!("Revit deletion error: {}", e));
        }
    }

    Json(BatchResult { status: "completed".to_string(), processed, errors })
}

async fn delete_ejes(State(state): State<AppState>, Json(payload): Json<DeletePayload>) -> Json<BatchResult> {
    let mut errors = Vec::new();
    let mut processed = 0;

    for name in &payload.names {
        if let Err(e) = sqlx::query("DELETE FROM pqs_datums.elementos WHERE revit_guid = $1 AND category = 'Grids'")
            .bind(name).execute(&state.pool).await {
            errors.push(format!("Error deleting {} from DB: {}", name, e));
        } else {
            processed += 1;
        }
    }

    if !payload.names.is_empty() {
        if let Err(e) = grpc_client::send_delete_grids_to_revit(payload.names.clone()).await {
            errors.push(format!("Revit deletion error: {}", e));
        }
    }

    Json(BatchResult { status: "completed".to_string(), processed, errors })
}

async fn orchestrate_datums(State(state): State<AppState>) -> Json<BatchResult> {
    let mut errors = Vec::new();
    let mut processed = 0;

    let path = PathBuf::from(r"X:\ARQUITECTURA\Raiz\proyecto\grillas-niveles.json");
    let content = match std::fs::read_to_string(&path) {
        Ok(c) => c,
        Err(e) => {
            errors.push(format!("Failed to read JSON file: {}", e));
            return Json(BatchResult { status: "error".to_string(), processed: 0, errors });
        }
    };

    let data: GrillasNivelesJson = match serde_json::from_str(&content) {
        Ok(d) => d,
        Err(e) => {
            errors.push(format!("Failed to parse JSON: {}", e));
            return Json(BatchResult { status: "error".to_string(), processed: 0, errors });
        }
    };

    let _ = state.tx.send("Iniciando ETL Pipeline para grillas y niveles...".to_string());

    let res_levels = batch_niveles(State(state.clone()), Json(LevelBatchPayload { levels: data.levels })).await;
    processed += res_levels.processed;
    errors.extend(res_levels.errors.clone());

    let res_grids = batch_ejes(State(state.clone()), Json(GridBatchPayload { grids: data.grids })).await;
    processed += res_grids.processed;
    errors.extend(res_grids.errors.clone());

    let _ = state.tx.send("ETL Pipeline y MCP Sync completados.".to_string());

    Json(BatchResult { status: "completed".to_string(), processed, errors })
}
