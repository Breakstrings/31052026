use async_trait::async_trait;
use pgvector::HalfVector;
use sqlx::{PgPool, postgres::PgPoolOptions};
use std::time::Duration;

use crate::domain::modelos::zapatas::ZapataBIM;
use crate::domain::puertos::outbound::ZapatasRepositoryPort;

pub struct PqsDatumsRepo {
    pool: PgPool,
}

impl PqsDatumsRepo {
    pub async fn new(database_url: &str) -> Result<Self, sqlx::Error> {
        // Dimensionamiento heurístico del Pool: max_connections = 40
        // Timeouts para evitar "Connection Churn" y fugas fantasmas
        let pool = PgPoolOptions::new()
            .max_connections(40)
            .idle_timeout(Duration::from_secs(600)) // 10 min
            .max_lifetime(Duration::from_secs(1800)) // 30 min
            .connect(database_url)
            .await?;

        Ok(Self { pool })
    }
}

#[async_trait]
impl ZapatasRepositoryPort for PqsDatumsRepo {
    async fn sincronizacion_masiva(&self, zapatas: Vec<ZapataBIM>) -> Result<(), sqlx::Error> {
        // 1. Transposición del vector de entidades a arreglos columnares paralelos
        let mut ids = Vec::with_capacity(zapatas.len());
        let mut parametros = Vec::with_capacity(zapatas.len());
        let mut metadatos = Vec::with_capacity(zapatas.len());
        let mut vectores = Vec::with_capacity(zapatas.len());

        for zapata in zapatas {
            ids.push(zapata.id_revit);
            parametros.push(zapata.parametro_estructural);
            metadatos.push(zapata.metadata_lod500);
            let f16_vec: Vec<half::f16> = zapata
                .embedding_semantico
                .iter()
                .map(|&f| half::f16::from_f32(f))
                .collect();
            vectores.push(HalfVector::from(f16_vec));
        }

        // 2. Query UNNEST para ingesta masiva y UPSERT determinista
        let query = r#"
            INSERT INTO pqs_datums.zapatas (id_revit, parametro_estructural, metadata_lod500, vector_semantico)
            SELECT * FROM UNNEST($1::uuid[], $2::text[], $3::jsonb[], $4::halfvec[])
            ON CONFLICT (id_revit) DO UPDATE SET 
                metadata_lod500 = EXCLUDED.metadata_lod500,
                vector_semantico = EXCLUDED.vector_semantico,
                fecha_modificacion = NOW()
        "#;

        // 3. Ejecución segura sobre el connection pool
        sqlx::query(query)
            .bind(&ids)
            .bind(&parametros)
            .bind(&metadatos)
            .bind(&vectores)
            .execute(&self.pool)
            .await?;

        Ok(())
    }
}
