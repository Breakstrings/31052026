use crate::domain::modelos::zapatas::ZapataBIM;
use async_trait::async_trait;

#[async_trait]
pub trait ZapatasRepositoryPort: Send + Sync {
    async fn sincronizacion_masiva(&self, zapatas: Vec<ZapataBIM>) -> Result<(), sqlx::Error>;
}
