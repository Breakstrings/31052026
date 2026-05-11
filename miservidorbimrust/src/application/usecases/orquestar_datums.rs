use serde::Deserialize;
use std::collections::HashMap;
use tonic::transport::Channel;
use uuid::Uuid;

// Importar el cliente gRPC autogenerado
use crate::infrastructure::revit_client::gabim_proto::gabim_datum::datum_service_client::DatumServiceClient;
use crate::infrastructure::revit_client::gabim_proto::gabim_datum::{
    BatchDatumRequest, CurveDefinition, DatumPayload, LineCurve, Point3D,
    curve_definition::GeometryType,
};

// Importar la lógica de dominio
use crate::domain::servicios::sanitizador::{TOLERANCIA_SEGURA_METROS, Vector3D};

#[derive(Deserialize, Debug)]
pub struct LevelDto {
    pub nombre_nivel: String,
    pub elevacion_base_m: f64,
    pub altura_entrepiso_m: f64,
    pub tipo_nivel: String,
    pub crear_planta: bool,
}

#[derive(Deserialize, Debug)]
pub struct GridDto {
    pub name: String,
    pub start_x_m: f64,
    pub start_y_m: f64,
    pub end_x_m: f64,
    pub end_y_m: f64,
    pub nombre_nivel: String,
    pub origen: String,
    pub destino: String,
}

#[derive(Deserialize, Debug)]
pub struct ProyectoDatumsDto {
    pub levels: Vec<LevelDto>,
    pub grids: Vec<GridDto>,
}

pub struct OrquestarDatumsUseCase {
    pub revit_channel: Channel,
}

impl OrquestarDatumsUseCase {
    pub async fn ejecutar(
        &self,
        data: ProyectoDatumsDto,
    ) -> Result<(), Box<dyn std::error::Error>> {
        let mut client = DatumServiceClient::new(self.revit_channel.clone());
        let mut datums = Vec::with_capacity(data.levels.len() + data.grids.len());

        for lvl in data.levels {
            let mut meta = HashMap::new();
            meta.insert("datum_type".to_string(), "Level".to_string());
            meta.insert(
                "base_elevation_m".to_string(),
                lvl.elevacion_base_m.to_string(),
            );
            meta.insert("tipo_nivel".to_string(), lvl.tipo_nivel.clone());
            meta.insert(
                "altura_entrepiso_m".to_string(),
                lvl.altura_entrepiso_m.to_string(),
            );
            meta.insert("crear_planta".to_string(), lvl.crear_planta.to_string());

            let level_name = lvl.nombre_nivel;
            datums.push(DatumPayload {
                idempotency_key: Uuid::new_v4().to_string(),
                element_name: level_name.clone(),
                host_level_ref: level_name,
                host_grid_ref: String::new(),
                offset_mm: 0.0,
                geometry: Some(CurveDefinition {
                    geometry_type: Some(GeometryType::Line(LineCurve {
                        start: Some(Point3D {
                            x: 0.0,
                            y: 0.0,
                            z: lvl.elevacion_base_m,
                        }),
                        end: Some(Point3D {
                            x: 1.0,
                            y: 0.0,
                            z: lvl.elevacion_base_m,
                        }),
                    })),
                }),
                lod500_metadata: meta,
            });
        }

        for grid in data.grids {
            let start = Vector3D::new(grid.start_x_m, grid.start_y_m, 0.0);
            let end = Vector3D::new(grid.end_x_m, grid.end_y_m, 0.0);
            let d = end.restar(&start).magnitud();

            if d < TOLERANCIA_SEGURA_METROS {
                println!(
                    "[SANITIZADOR] Grilla {} es un microsegmento de {}m. Ignorando para evitar colapso topológico en Revit.",
                    grid.name, d
                );
                continue;
            }

            let mut meta = HashMap::new();
            meta.insert("datum_type".to_string(), "Grid".to_string());
            meta.insert("origen".to_string(), grid.origen);
            meta.insert("destino".to_string(), grid.destino);

            datums.push(DatumPayload {
                idempotency_key: Uuid::new_v4().to_string(),
                element_name: grid.name,
                host_level_ref: grid.nombre_nivel,
                host_grid_ref: String::new(),
                offset_mm: 0.0,
                geometry: Some(CurveDefinition {
                    geometry_type: Some(GeometryType::Line(LineCurve {
                        start: Some(Point3D {
                            x: start.x,
                            y: start.y,
                            z: start.z,
                        }),
                        end: Some(Point3D {
                            x: end.x,
                            y: end.y,
                            z: end.z,
                        }),
                    })),
                }),
                lod500_metadata: meta,
            });
        }

        let response = client
            .submit_datum_batch(BatchDatumRequest {
                datums,
                chunk_size: 1000,
                enforce_parametric_binding: false,
                timeout_seconds: 300,
            })
            .await?
            .into_inner();

        if response.fatal_errors.is_empty() {
            println!(
                "Datums encolados en Revit: {} (correlation_id: {})",
                response.total_processed, response.correlation_id
            );
        } else {
            println!(
                "Fallo al encolar datums [{}]: {}",
                response.correlation_id,
                response.fatal_errors.join("; ")
            );
        }

        Ok(())
    }
}
