use std::sync::Arc;
use tokio_stream::wrappers::ReceiverStream;
use tonic::transport::Channel;

use crate::domain::modelos::zapatas::ZapataBIM;
use crate::domain::puertos::outbound::ZapatasRepositoryPort;

// Importar el cliente gRPC autogenerado
use crate::infrastructure::revit_client::gabim_proto::gabim_datum::ComandoZapataRequest;
use crate::infrastructure::revit_client::gabim_proto::gabim_datum::orquestador_bim_service_client::OrquestadorBimServiceClient;

pub struct OrquestarZapatasUseCase {
    pub repo: Arc<dyn ZapatasRepositoryPort>,
    pub revit_channel: Channel,
}

impl OrquestarZapatasUseCase {
    pub async fn ejecutar(
        &self,
        zapatas: Vec<ZapataBIM>,
    ) -> Result<(), Box<dyn std::error::Error>> {
        // 1. Persistencia Inmediata (Ingesta ETL Masiva)
        self.repo.sincronizacion_masiva(zapatas.clone()).await?;

        // 2. Transmisión Chunking hacia Revit
        let mut client = OrquestadorBimServiceClient::new(self.revit_channel.clone());

        let (tx, rx) = tokio::sync::mpsc::channel(100);

        // Productor: Convertir modelos de dominio a DTOs gRPC y enviarlos en flujo continuo
        tokio::spawn(async move {
            for zapata in zapatas {
                let request = ComandoZapataRequest {
                    command_id: uuid::Uuid::new_v4().to_string(), // Usamos v4 por compatibilidad inmediata, ideal v7
                    id_revit: zapata.id_revit.to_string(),
                    parametro_estructural: zapata.parametro_estructural.clone(),
                    metadata_lod500_json: zapata.metadata_lod500.to_string(),
                };

                // Si el receptor se desconecta, abortamos la inyección
                if tx.send(request).await.is_err() {
                    println!(
                        "Error: El canal gRPC se cerró antes de terminar de enviar todas las zapatas."
                    );
                    break;
                }
            }
        });

        // Consumidor: ReceiverStream convierte el mpsc::Receiver en un Stream compatible con Tonic
        let request_stream = ReceiverStream::new(rx);

        // Ejecución Bidirectional Streaming
        let response = client.orquestar_zapatas(request_stream).await?;
        let mut response_stream = response.into_inner();

        // Procesar confirmaciones asíncronas desde Revit
        while let Some(confirmacion) = response_stream.message().await? {
            if confirmacion.exito {
                println!(
                    "✅ Éxito en Revit [Command {}]: {}",
                    confirmacion.command_id, confirmacion.mensaje
                );
            } else {
                println!(
                    "❌ Fallo en Revit [Command {}]: {}",
                    confirmacion.command_id, confirmacion.mensaje
                );
            }
        }

        Ok(())
    }
}
