# 🏗️ Proyecto: Columnas Estructurales (LOD 500 + Rebar)

Este documento establece el contrato de datos y la guía técnica para la implementación del sistema de columnas bajo el estándar PQS. El objetivo es modelar columnas con precisión milimétrica, incluyendo su armado de acero (longitudinal y transversal), garantizando la idempotencia total.

## 1. Contrato de Datos (JSON Schema)

El archivo de origen para este proyecto será `X:\ARQUITECTURA\Raiz\proyecto\columnas.json`. Cada objeto seguirá esta estructura:

```json
{
  "project_id": "uuid-proyecto",
  "elements": [
    {
      "revit_guid": "COL-001",
      "category": "StructuralColumns",
      "family_name": "GABIM_Columna_Rectangular",
      "type_name": "30x50cm",
      "location": {
        "x_m": 0.0,
        "y_m": 0.0,
        "base_level": "NV-00",
        "top_level": "NV-01",
        "base_offset_m": 0.0,
        "top_offset_m": 0.0
      },
      "parameters": {
        "material": "Concreto 4000 PSI",
        "f_c_mpa": 28.0,
        "comments": "Columna Principal Fase 1"
      },
      "rebar": {
        "longitudinal": {
          "bar_type": "No. 5",
          "quantity": 8,
          "layout": "4x2",
          "hook_type": "90_deg"
        },
        "transversal": {
          "bar_type": "No. 3",
          "spacing_m": 0.15,
          "confinement_spacing_m": 0.10,
          "hook_type": "135_deg"
        }
      }
    }
  ]
}
```

## 2. Guía de Implementación

### Fase 1: Repositorio PQS (Storage & Processing)
1. **Crear Esquema**: Ejecutar el DDL para `pqs_columnas` y `pqs_familias`.
2. **Middleware Rust**:
   - Agregar el endpoint `POST /api/orchestrate/columns`.
   - Implementar la lógica ETL que descomponga el JSON en la tabla `pqs_columnas.elementos`.
   - Generar embeddings vectoriales basados en la posición espacial y la cuantía de acero.

### Fase 2: Revit Modeling Service (Consumption)
1. **Family Manager**: Desarrollar el servicio que verifique la existencia de las familias "GABIM_Columna_Rectangular". Si no existen, el servidor MCP debe cargarlas automáticamente desde el catálogo central.
2. **Idempotencia**: Al recibir la orden de modelado, el servicio buscará el `revit_guid` (o `id_galaxy`). Si el elemento ya existe, se actualizarán sus parámetros y armado en lugar de duplicarlo.
3. **Geometría**: Colocación precisa usando `doc.Create.NewFamilyInstance` con el punto de inserción y niveles base/superior.

### Fase 3: Rebar Service (Detalle Estructural)
1. **Host Analysis**: Identificar la cara y el volumen de la columna modelada.
2. **Reinforcement Generation**:
   - **Longitudinal**: Crear canastas de refuerzo basadas en la `quantity` y `layout`.
   - **Transversal**: Implementar la lógica de estribos con espaciamiento diferencial (zonas de confinamiento vs. zona central) según el `rebar` contract.

## 3. Comandos de Orquestación

- **Ingesta PQS**: 
  `curl -X POST https://127.0.0.1:8665/api/orchestrate/columns`
- **Sincronización Revit**:
  El backend de Rust enviará una ráfaga gRPC al método `CreateColumnsBatch` del servidor .NET 10.

---

## Próximos Pasos (Checklist)
- [ ] Crear archivo `columnas.json` de prueba en la carpeta `proyecto`.
- [ ] Implementar `pqs_columnas` en el backend de Rust.
- [ ] Desarrollar `ColumnBatchServiceImpl` en el servidor MCP de Revit.
