use crate::application::usecases::orquestar_zapatas::OrquestarZapatasUseCase;
use crate::domain::modelos::zapatas::ZapataBIM;
use crate::domain::puertos::outbound::ZapatasRepositoryPort;
use axum::{
    Json, Router,
    extract::State,
    routing::{get, post},
};
use serde::Deserialize;
use std::sync::Arc;
use tonic::transport::Channel;

/// Estado compartido inyectado en Axum. Se utiliza Arc para evitar Mutex y lock contention.
#[derive(Clone)]
pub struct AppState {
    pub revit_grpc_client: Channel,
    pub repositorio_zapatas: Arc<dyn ZapatasRepositoryPort>,
}

pub fn configure_routes(state: AppState) -> Router {
    Router::new()
        .route("/health", get(health_check))
        .route("/api/v1/zapatas/orquestar", post(orquestar_zapatas_handler))
        .route("/api/v1/datums/orquestar", post(orquestar_datums_handler))
        .with_state(state) // Inyección nativa
}

async fn health_check() -> &'static str {
    "MiServidorBimRust está Operativo (Status: OK) - Hexagonal Architecture"
}

// DTO para la carga útil REST
#[derive(Deserialize)]
pub struct ZapataRestPayload {
    pub id_revit: String,
    pub parametro_estructural: String,
    pub metadata_lod500: serde_json::Value,
    pub embedding_semantico: Vec<f32>,
}

async fn orquestar_zapatas_handler(
    State(state): State<AppState>,
    Json(payload): Json<Vec<ZapataRestPayload>>,
) -> &'static str {
    // 1. Mapear DTOs a Entidades de Dominio
    let zapatas_dominio: Vec<ZapataBIM> = payload
        .into_iter()
        .filter_map(|dto| {
            let id = uuid::Uuid::parse_str(&dto.id_revit).ok()?;
            Some(ZapataBIM {
                id_revit: id,
                parametro_estructural: dto.parametro_estructural,
                metadata_lod500: dto.metadata_lod500,
                embedding_semantico: dto.embedding_semantico,
            })
        })
        .collect();

    // 2. Instanciar y ejecutar el Caso de Uso (Limpio y Desacoplado)
    let use_case = OrquestarZapatasUseCase {
        repo: state.repositorio_zapatas.clone(),
        revit_channel: state.revit_grpc_client.clone(),
    };

    // Despachamos en background para no bloquear el HTTP (o lo esperamos, depende del diseño)
    // Para simplificar, lo esperamos. En producción podríamos devolver un Job ID
    match use_case.ejecutar(zapatas_dominio).await {
        Ok(_) => "Orquestación despachada y completada con éxito.",
        Err(e) => {
            eprintln!("Error en orquestación: {:?}", e);
            "Error interno durante la orquestación."
        }
    }
}

// ---------------------------------------------
// NUEVO: Handler para Datums (Grillas y Niveles)
// ---------------------------------------------
use crate::application::usecases::orquestar_datums::{OrquestarDatumsUseCase, ProyectoDatumsDto};

async fn orquestar_datums_handler(
    State(state): State<AppState>,
    Json(payload): Json<ProyectoDatumsDto>,
) -> &'static str {
    let use_case = OrquestarDatumsUseCase {
        revit_channel: state.revit_grpc_client.clone(),
    };

    // Lanzamos en background para no bloquear a quien llama
    tokio::spawn(async move {
        if let Err(e) = use_case.ejecutar(payload).await {
            eprintln!("Error en orquestación de Datums: {:?}", e);
        }
    });

    "Ráfaga de Datums enviada a Revit vía gRPC."
}
