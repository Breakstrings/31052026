pub mod application;
pub mod domain;
pub mod infrastructure;
pub mod presentation;

use crate::domain::puertos::outbound::ZapatasRepositoryPort;
use infrastructure::postgres::pqs_datums_repo::PqsDatumsRepo;
use infrastructure::revit_client::tonic_adapter::construir_cliente_revit_resiliente;
use presentation::api_rest::handlers::{AppState, configure_routes};
use std::net::SocketAddr;
use std::sync::Arc;
use tokio::net::TcpListener;

// --- MOCK REPO PARA PRUEBAS (Refactorizado a nivel de módulo para evitar E0405) ---
struct MockZapatasRepo;

#[async_trait::async_trait]
impl ZapatasRepositoryPort for MockZapatasRepo {
    async fn sincronizacion_masiva(
        &self,
        _zapatas: Vec<crate::domain::modelos::zapatas::ZapataBIM>,
    ) -> Result<(), sqlx::Error> {
        println!("   [MOCK] Sincronización masiva ignorada (Modo sin DB)");
        Ok(())
    }
}

#[tokio::main]
async fn main() -> Result<(), Box<dyn std::error::Error>> {
    println!("🟢 Inicializando Bootstrapper de MiServidorBimRust...");

    // 1. Inicializar Infraestructura Externa (Puertos Outbound)
    println!("   -> Conectando canal resiliente gRPC hacia Revit...");
    let revit_channel = construir_cliente_revit_resiliente().await.unwrap_or_else(|e| {
        println!("   ⚠️ Advertencia: Revit no detectado en puerto 5000 ({}). Se usará dummy channel.", e);
        tonic::transport::Channel::from_static("http://127.0.0.1:5000").connect_lazy()
    });

    println!("   -> Conectando a PostgreSQL (Repositorio PQS)...");
    let database_url = std::env::var("DATABASE_URL")
        .unwrap_or_else(|_| "postgres://gabim_admin:admin123@localhost:5432/BIM-BOT".to_string());

    // Iniciar el Pool de Conexiones o usar Mock si falla (Resiliencia para pruebas E2E)
    let repo_final: Arc<dyn ZapatasRepositoryPort> = match PqsDatumsRepo::new(&database_url).await {
        Ok(repo) => {
            println!("   ✅ Conexión exitosa a PostgreSQL.");
            Arc::new(repo)
        }
        Err(e) => {
            println!("   ⚠️ Advertencia: Error al conectar con Postgres: {}.", e);
            println!("   🛠️ Iniciando en modo MOCK_REPO para permitir pruebas de Datums.");
            Arc::new(MockZapatasRepo)
        }
    };

    // 2. Inyección de Dependencias (Contenedor de Estado)
    let app_state = AppState {
        revit_grpc_client: revit_channel,
        repositorio_zapatas: repo_final,
    };

    // 3. Montar la capa de Presentación (Puertos Inbound)
    let app = configure_routes(app_state);

    // 4. Iniciar Servidor
    let addr = SocketAddr::from(([0, 0, 0, 0], 8665));
    let listener = TcpListener::bind(addr).await?;

    println!(
        "🚀 MiServidorBimRust Operativo. Escuchando REST en http://{}",
        addr
    );

    axum::serve(listener, app).await?;

    Ok(())
}
