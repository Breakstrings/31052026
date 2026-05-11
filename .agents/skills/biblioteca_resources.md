# 📚 Biblioteca de Recursos BIM (GABIM)

Esta "Skill" define el contrato de datos y los esquemas modulares para la automatización de Revit 2026. El objetivo es evitar el análisis repetitivo del código fuente permitiendo que el agente interactúe con el modelo basándose en **Esquemas de Datos** estandarizados.

## 1. Contrato de Datos (Data Contract)

Todos los servicios MCP de GABIM deben obedecer a estos esquemas de entrada/salida.

### 1.1 Elementos de Referencia (Datum)

#### Esquema: `LevelSchema`
```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "title": "Nivel Revit",
  "type": "object",
  "properties": {
    "name": { "type": "string", "description": "Nombre del nivel (ej. Nivel 1)" },
    "elevation": { "type": "number", "description": "Elevación en metros" },
    "createPlanView": { "type": "boolean", "default": true }
  },
  "required": ["name", "elevation"]
}
```

#### Esquema: `GridSchema`
```json
{
  "$schema": "http://json-schema.org/draft-07/schema#",
  "title": "Rejilla Revit (Segmento)",
  "type": "object",
  "properties": {
    "id_galaxy": { "type": "string", "format": "uuid" },
    "nombre_eje": { "type": "string" },
    "eje_principal": { "type": "string" },
    "origen": { "type": "string", "description": "Hito de inicio (ej. A)" },
    "destino": { "type": "string", "description": "Hito de fin (ej. B)" },
    "longitud_m": { "type": "number" },
    "longitud_acum_m": { "type": "number" },
    "tipo_eje": { "type": "string", "enum": ["Longitudinal", "Transversal", "Radial"] },
    "geometria": {
      "type": "object",
      "properties": {
        "p1": { "type": "object", "properties": { "x": { "type": "number" }, "y": { "type": "number" } } },
        "p2": { "type": "object", "properties": { "x": { "type": "number" }, "y": { "type": "number" } } }
      }
    }
  },
  "required": ["nombre_eje", "origen", "destino", "longitud_m"]
}
```

## 2. Herramientas Modulares (Tool Registry)

Las herramientas de GABIM se registran dinámicamente y deben ser agnósticas a la implementación interna.

| Herramienta | Input Schema | Descripción |
|-------------|--------------|-------------|
| `create_levels_batch` | `Array<LevelSchema>` | Crea múltiples niveles de forma atómica. |
| `create_grids_batch` | `Array<GridSchema>` | Crea un sistema de rejillas. |
| `get_project_datum` | `none` | Devuelve el estado actual de niveles y ejes en formato JSON. |

## 3. Flujo de Trabajo Basado en Esquemas

1.  **Validación**: El agente valida el input JSON contra el esquema de la biblioteca.
2.  **Serialización**: El MCP envía el payload JSON serializado al servidor C# de Revit.
3.  **Ejecución**: El servidor C# interpreta el JSON (usando `System.Text.Json` en el ALC aislado) y ejecuta la acción en el hilo UI.

---
**Regla de Oro**: Ninguna herramienta debe requerir el análisis del código fuente C# para ser utilizada. Si el esquema existe en esta biblioteca, la herramienta se considera "descubierta" y lista para su uso semántico.
