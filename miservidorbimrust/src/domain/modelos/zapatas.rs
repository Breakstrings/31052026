use serde_json::Value;
use uuid::Uuid;

#[derive(Clone)]
pub struct ZapataBIM {
    pub id_revit: Uuid,
    pub parametro_estructural: String,
    pub metadata_lod500: Value,
    pub embedding_semantico: Vec<f32>,
}
