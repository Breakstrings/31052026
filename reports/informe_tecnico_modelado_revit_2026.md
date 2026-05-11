# Informe tecnico del sistema GABIM para modelado de niveles y grillas en Revit 2026

Fecha: 8 de mayo de 2026  
Workspace: `X:\ARQUITECTURA\Raiz`  
Estado general: Listo para prueba de modelado controlada en Revit 2026

## 1. Resumen ejecutivo

El ecosistema GABIM quedo preparado para modelar niveles y grillas en Revit 2026 mediante un flujo gRPC unificado para datums. La capa C# que se ejecuta dentro de Revit expone ahora el servicio `DatumService.SubmitDatumBatch`, el mismo contrato que consume el agente MCP. El orquestador Rust tambien fue alineado para enviar niveles y grillas por ese mismo servicio, dejando el canal legacy de `OrquestadorBimService` reservado para zapatas.

La principal condicion tecnica que bloqueaba la prueba era la discrepancia entre contratos protobuf y servicios C# obsoletos. Esa descalibracion fue corregida retirando los servicios `LevelBatchService` y `GridBatchService`, reemplazandolos por un unico endpoint de datums, y desacoplando el proyecto `Mcp` del proyecto `App` mediante la interfaz `IDatumBatchHandler`.

Resultado: el sistema compila correctamente en C# y Rust, y esta listo para recibir lotes de niveles y grillas desde el agente o desde el orquestador Rust hacia Revit 2026.

## 2. Alcance del informe

Este informe documenta:

- El funcionamiento tecnico del sistema.
- La arquitectura de comunicacion entre agente, Rust, C# y Revit.
- El contrato gRPC usado para niveles y grillas.
- El flujo de ejecucion dentro del hilo STA de Revit.
- El estado de preparacion para modelado en Revit 2026.
- Las validaciones realizadas y los puntos pendientes recomendados.

No cubre una prueba visual dentro de una sesion abierta de Revit, ya que la verificacion realizada fue de compilacion y consistencia de contrato.

## 3. Componentes principales

### 3.1 Agente MCP

Ruta principal:

`X:\ARQUITECTURA\Raiz\.agents\mcp-server`

Funcion:

- Recibe instrucciones de creacion de niveles y grillas.
- Convierte los comandos a `DatumPayload`.
- Usa `DatumService.SubmitDatumBatch` para enviar lotes al servidor gRPC local.
- Genera metadata LOD500 como mapa de strings, incluyendo `datum_type`, `base_elevation_m`, `tipo_nivel`, `origen`, `destino` y datos auxiliares.

El agente trabaja con coordenadas en metros y conserva la responsabilidad de normalizar el payload antes de enviarlo.

### 3.2 Orquestador Rust

Rutas principales:

`X:\ARQUITECTURA\Raiz\miservidorbimrust\proto\gabim_datum.proto`  
`X:\ARQUITECTURA\Raiz\miservidorbimrust\src\application\usecases\orquestar_datums.rs`

Funcion:

- Recibe estructuras de proyecto con niveles y grillas.
- Sanitiza segmentos de grilla demasiado pequenos para evitar curvas invalidas.
- Construye `BatchDatumRequest`.
- Envia datums a Revit por `DatumServiceClient.submit_datum_batch`.

El servicio legacy `OrquestadorBimService` permanece para zapatas. El flujo de datums ya no depende de `OrquestarDatums` por streaming, sino del contrato unificado `DatumService`.

### 3.3 Servidor MCP en C#

Rutas principales:

`X:\ARQUITECTURA\Raiz\src\GABIM.Arquitectura.Mcp\GabimMcpServer.cs`  
`X:\ARQUITECTURA\Raiz\src\GABIM.Arquitectura.Mcp\Services\Grpc\DatumServiceImpl.cs`  
`X:\ARQUITECTURA\Raiz\src\GABIM.Arquitectura.Mcp\Services\Grpc\IDatumBatchHandler.cs`

Funcion:

- Levanta Kestrel en el puerto configurado, por defecto `5000`.
- Registra gRPC, SignalR y servicios BIM auxiliares.
- Expone `DatumServiceImpl`.
- Valida que el servidor tenga un `ExternalEvent` y un handler STA registrado.
- Encola los datums recibidos y solicita ejecucion segura en Revit mediante `ExternalEvent.Raise()`.

Este proyecto ya no depende del proyecto `App`, evitando una referencia circular.

### 3.4 Add-in de Revit 2026

Rutas principales:

`X:\ARQUITECTURA\Raiz\src\GABIM.Arquitectura.App\CommandStartStopMCP.cs`  
`X:\ARQUITECTURA\Raiz\src\GABIM.Arquitectura.App\Grpc\OrquestadorBimServiceImpl.cs`

Funcion:

- Inicia o detiene el servidor MCP desde Revit.
- Crea el `ExternalEvent` en el hilo correcto de Revit.
- Inyecta `SincronizadorDatumHandler` al servidor.
- Ejecuta la creacion o actualizacion de niveles y grillas dentro de una transaccion de Revit.

El handler implementa `IDatumBatchHandler`, por lo que puede recibir lotes desde `DatumServiceImpl` sin que `Mcp` necesite referenciar directamente a `App`.

## 4. Contrato gRPC para datums

Contrato base:

`X:\ARQUITECTURA\Raiz\protos\gabim_datum.proto`

Servicio activo:

```proto
service DatumService {
  rpc SubmitDatumBatch (BatchDatumRequest) returns (BatchDatumResponse);
}
```

Payload principal:

```proto
message DatumPayload {
  string idempotency_key = 1;
  string element_name = 2;
  string host_level_ref = 3;
  string host_grid_ref = 4;
  double offset_mm = 5;
  CurveDefinition geometry = 6;
  map<string, string> lod500_metadata = 7;
}
```

Puntos tecnicos relevantes:

- Todas las coordenadas viajan en metros.
- C# convierte a unidades internas de Revit mediante `UnitUtils.ConvertToInternalUnits`.
- El tipo de datum se identifica por metadata `datum_type`, con valores esperados `Level` o `Grid`.
- Los niveles usan `base_elevation_m` en `lod500_metadata`.
- Las grillas usan geometria `line` o `arc`.
- El campo `idempotency_key` queda disponible para trazabilidad y futuras politicas de upsert deterministico.

## 5. Flujo funcional de modelado

```mermaid
flowchart LR
    A["Agente MCP o API Rust"] --> B["DatumService.SubmitDatumBatch"]
    B --> C["Servidor MCP C# en Kestrel"]
    C --> D["IDatumBatchHandler.EnqueueDatums"]
    D --> E["ExternalEvent.Raise"]
    E --> F["Hilo STA de Revit 2026"]
    F --> G["Transaction: Orquestacion masiva de datums"]
    G --> H["Crear o actualizar Levels"]
    G --> I["Crear o actualizar Grids"]
```

Secuencia:

1. El usuario solicita crear niveles o grillas.
2. El agente MCP o el orquestador Rust construye un `BatchDatumRequest`.
3. El request llega a `DatumServiceImpl` en el servidor C#.
4. `DatumServiceImpl` valida el lote y encola los datums.
5. El servidor dispara un `ExternalEvent`.
6. Revit ejecuta `SincronizadorDatumHandler.Execute` en el hilo STA.
7. Se abre una transaccion de Revit.
8. Cada payload se clasifica como nivel o grilla.
9. Se crea o actualiza el elemento BIM.
10. Se escriben metadatos tecnicos en comentarios del elemento para trazabilidad.

## 6. Logica actual de niveles

Entrada esperada:

- `element_name`: nombre del nivel.
- `lod500_metadata["datum_type"] = "Level"`.
- `lod500_metadata["base_elevation_m"]`: elevacion en metros.
- Metadata opcional: `tipo_nivel`, `altura_entrepiso_m`, `crear_planta`, `idGalaxy`.

Comportamiento:

- Busca un `Level` existente por nombre.
- Si existe, actualiza su elevacion.
- Si no existe, crea un nuevo `Level`.
- Convierte metros a pies internos de Revit.
- Escribe metadata en `ALL_MODEL_INSTANCE_COMMENTS`.

Estado: listo para modelar niveles en Revit 2026.

## 7. Logica actual de grillas

Entrada esperada:

- `element_name`: nombre de la grilla.
- `lod500_metadata["datum_type"] = "Grid"`.
- `geometry.line` para grillas rectas.
- `geometry.arc` para grillas curvas.
- Metadata opcional: `origen`, `destino`, `host_level_ref`, `idGalaxy`.

Comportamiento:

- Construye una curva Revit a partir del payload.
- Ignora curvas menores al umbral de tolerancia corta de Revit.
- Busca una grilla existente por nombre.
- Si existe, la elimina y crea la nueva version con la geometria recibida.
- Si no existe, crea la grilla.
- Escribe metadata en comentarios del elemento.

Estado: listo para modelar grillas rectas y arcos simples en Revit 2026.

## 8. Preparacion especifica para Revit 2026

El sistema esta preparado para Revit 2026 por los siguientes puntos:

- El proyecto `GABIM.Arquitectura.App` usa referencias `Autodesk.Revit.Sdk.Refs.2026`.
- El arranque del servidor se hace desde un comando externo de Revit.
- La creacion del `ExternalEvent` ocurre dentro del contexto STA de Revit.
- La modificacion del documento se ejecuta dentro de `IExternalEventHandler.Execute`.
- La escritura BIM ocurre dentro de una `Transaction`.
- Las unidades se convierten con la API moderna de Revit usando `UnitTypeId.Meters`.

Esto evita el problema clasico de llamar la API de Revit desde un hilo externo de servidor web o gRPC.

## 9. Estado de compilacion y validacion

Validaciones ejecutadas:

```powershell
dotnet build src\GABIM.Arquitectura.App\GABIM.Arquitectura.App.csproj --no-restore
```

Resultado:

- Compilacion correcta.
- 0 advertencias.
- 0 errores.

```powershell
cargo build
```

Directorio:

`X:\ARQUITECTURA\Raiz\miservidorbimrust`

Resultado:

- Compilacion correcta.
- 0 errores.
- Advertencia externa: `sqlx-postgres v0.7.4` contiene codigo que Rust rechazara en una version futura.

Busqueda de referencias obsoletas en C#:

- Sin referencias a `LevelBatchService`.
- Sin referencias a `GridBatchService`.
- Sin referencias a `OrquestadorBimService` para datums en C#.

Busqueda de contrato Rust:

- Datums usan `DatumServiceClient`.
- El proto Rust expone `SubmitDatumBatch`.
- `OrquestadorBimServiceClient` permanece solo en el flujo de zapatas.

## 10. Criterio de listo para modelar

El sistema se considera listo para modelado de niveles y grillas porque:

- Existe un contrato unico para datums.
- El agente y Rust hablan el mismo endpoint de datums.
- El servidor C# expone el servicio esperado.
- El handler de Revit recibe el lote sin dependencia circular entre proyectos.
- La ejecucion BIM se transfiere correctamente al hilo STA.
- Los elementos se crean o actualizan dentro de transacciones de Revit.
- La solucion C# compila limpia.
- El orquestador Rust compila limpio.

## 11. Procedimiento operativo recomendado

1. Abrir Revit 2026.
2. Cargar el add-in GABIM.
3. Ejecutar el comando de inicio del servidor MCP.
4. Verificar que el servidor escuche en `127.0.0.1:5000`.
5. Enviar un lote pequeno de prueba:
   - 2 niveles.
   - 2 grillas rectas.
   - 1 grilla curva si se requiere validar arcos.
6. Confirmar en Revit:
   - Nombres de niveles.
   - Elevaciones.
   - Nombres de grillas.
   - Geometria.
   - Metadata escrita en comentarios.
7. Ejecutar un segundo lote con los mismos nombres para validar actualizacion.

## 12. Riesgos y mejoras recomendadas

Riesgos residuales:

- Las grillas se actualizan eliminando y recreando el elemento, lo cual puede cambiar `ElementId`.
- El `idempotency_key` aun se usa para trazabilidad, no como llave completa de upsert persistente.
- Las splines existen en el contrato, pero el handler de Revit aun no las modela.
- La metadata se escribe en comentarios; una version LOD500 mas robusta deberia usar parametros compartidos dedicados.

Mejoras recomendadas:

- Implementar upsert por parametro compartido `idempotency_key`.
- Mantener `ElementId` cuando sea posible ajustando curvas existentes en lugar de recrearlas.
- Agregar soporte controlado para `NurbSplineCurve`.
- Registrar resultados por elemento en `BatchDatumResponse`.
- Agregar una prueba automatizada de contrato gRPC con payloads de ejemplo.
- Ejecutar una prueba visual dentro de Revit 2026 con un archivo RVT de validacion.

## 13. Veredicto tecnico

El sistema esta tecnicamente listo para iniciar modelado de niveles y grillas en Revit 2026. La condicion critica previa, que era la discrepancia entre contratos gRPC y servicios implementados, fue corregida.

La arquitectura actual permite que el agente, Rust y C# trabajen sobre un mismo contrato de datums, manteniendo la seguridad de hilo requerida por Revit mediante `ExternalEvent` y transacciones STA. Con esto, el flujo queda preparado para pruebas de modelado masivo controlado y para evolucionar hacia upsert LOD500 deterministico.
