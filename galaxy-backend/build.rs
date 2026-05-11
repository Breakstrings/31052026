fn main() -> Result<(), Box<dyn std::error::Error>> {
    tonic_build::configure()
        .build_server(false) // Solo necesitamos el cliente en el orquestador
        .compile_protos(
            &["../protos/gabim_datum.proto"],
            &["../protos"],
        )?;
    Ok(())
}
