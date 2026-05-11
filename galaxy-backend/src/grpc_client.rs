pub mod gabim_datum {
    tonic::include_proto!("gabim_datum");
}

use gabim_datum::level_batch_service_client::LevelBatchServiceClient;
use gabim_datum::grid_batch_service_client::GridBatchServiceClient;
use gabim_datum::{LevelBatchRequest, LevelItem, GridBatchRequest, GridItem, LevelDeleteRequest, GridDeleteRequest};

pub async fn send_levels_to_revit(levels: Vec<LevelItem>) -> Result<u32, Box<dyn std::error::Error>> {
    let mut client = LevelBatchServiceClient::connect("http://127.0.0.1:5000").await?;
    
    let request = tonic::Request::new(LevelBatchRequest {
        levels,
    });

    let response = client.create_levels(request).await?;
    Ok(response.into_inner().created_count as u32)
}

pub async fn send_grids_to_revit(grids: Vec<GridItem>) -> Result<u32, Box<dyn std::error::Error>> {
    let mut client = GridBatchServiceClient::connect("http://127.0.0.1:5000").await?;
    
    let request = tonic::Request::new(GridBatchRequest {
        grids,
    });

    let response = client.create_grids(request).await?;
    Ok(response.into_inner().created_count as u32)
}

pub async fn send_delete_levels_to_revit(level_names: Vec<String>) -> Result<u32, Box<dyn std::error::Error>> {
    let mut client = LevelBatchServiceClient::connect("http://127.0.0.1:5000").await?;
    
    let request = tonic::Request::new(LevelDeleteRequest {
        level_names,
    });

    let response = client.delete_levels(request).await?;
    Ok(response.into_inner().created_count as u32)
}

pub async fn send_delete_grids_to_revit(grid_names: Vec<String>) -> Result<u32, Box<dyn std::error::Error>> {
    let mut client = GridBatchServiceClient::connect("http://127.0.0.1:5000").await?;
    
    let request = tonic::Request::new(GridDeleteRequest {
        grid_names,
    });

    let response = client.delete_grids(request).await?;
    Ok(response.into_inner().created_count as u32)
}

