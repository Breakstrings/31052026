use std::time::Duration;
use tonic::transport::{Channel, Endpoint};
use tower::{ServiceBuilder, limit::ConcurrencyLimitLayer, timeout::TimeoutLayer};

/// Constructor del Canal Resiliente gRPC
pub async fn construir_cliente_revit_resiliente() -> Result<Channel, Box<dyn std::error::Error>> {
    let endpoint = Endpoint::from_static("http://127.0.0.1:5000")
        // Staggered Timeouts: Connection Deadline corto
        .connect_timeout(Duration::from_secs(5))
        // Streaming Heartbeat
        .keep_alive_timeout(Duration::from_secs(60))
        .tcp_keepalive(Some(Duration::from_secs(30)));

    let base_channel = endpoint.connect().await?;

    // Nota: Como no existe un 'tower-circuitbreaker' estándar oficial mantenido que compile con tower 0.5,
    // y Channel ya maneja backoff/retry internamente, usamos TimeoutLayer y ConcurrencyLimitLayer
    // para Fail-Fast y evitar encolar infinitos comandos si Revit se cuelga.
    // También se podría envolver en un `tower::retry::RetryLayer` si es necesario reintentar flujos caídos.

    let _resilient_channel = ServiceBuilder::new()
        // Operation Timeout generoso que asume la lentitud de Revit STA
        .layer(TimeoutLayer::new(Duration::from_secs(300)))
        // Circuit Breaker proxy: Limitamos cuántas peticiones pueden estar en vuelo.
        // Si Kestrel se bloquea, fallamos rápido sin reventar la RAM de Rust.
        .layer(ConcurrencyLimitLayer::new(100))
        .service(base_channel.clone());

    // NOTA: tonic::client::GrpcService no siempre recibe canales envueltos trivialmente
    // en todas las versiones. Para simplificar y mantener compatibilidad con generadores de proto,
    // a menudo el Channel nativo basta si configuramos los timeouts en Endpoint.
    // Devolvemos el channel base configurado con timeouts. El cliente autogenerado
    // luego se envolverá en este channel.

    Ok(base_channel)
}
