# Informe Técnico: Infraestructura GABIM 2026 (Fase 1)

Este documento detalla la arquitectura de la Fase 1, centrada en la entrada de datos maestros (Datum) y su persistencia en PostgreSQL 18.

## 1. Topología de Puertos

| Componente | Puerto | Protocolo | Responsabilidad |
| :--- | :--- | :--- | :--- |
| **GABIM Web Hub** | `8666` | HTTP/TCP | Interfaz gráfica moderna para usuario final. |
| **Galaxy API** | `8665` | Python (FastAPI) | Backend asíncrono de alta compatibilidad (Win11 Safe). |
| **Revit MCP** | `5000` | SSE/Kestrel | Comunicación directa con la API de Revit 2026. |

---

## 2. Diagrama de Arquitectura (UML)

```mermaid
sequenceDiagram
    participant U as Usuario (Modelador)
    participant WH as GABIM Web Hub (Port 8666)
    participant API as Galaxy Python API (Port 8665)
    participant DB as PostgreSQL 18 (galaxy_bim)
    participant R as Revit 2026 (Port 5000)

    U->>WH: Ingresa datos (Nivel/Eje)
    WH->>API: POST /api/niveles (JSON)
    API->>DB: INSERT INTO gabim_datum.niveles
    DB-->>API: Success (UUID)
    API-->>WH: 200 OK
    WH-->>U: Notificación de Éxito

    Note over DB, R: Sincronización (Fase 2)
    R->>API: GET /api/galaxy/datum
    API->>DB: SELECT * FROM gabim_datum
    DB-->>API: Dataset LOD 500
    API-->>R: Payload JSON
    R->>R: Generar Elementos en Revit
```

---

## 3. Modelo de Datos (ERD)

```mermaid
erDiagram
    GABIM_DATUM_NIVELES {
        uuid id_galaxy PK
        varchar nombre_nivel UK
        numeric elevacion_m
        numeric altura_piso_m
        jsonb datos_as_built
        jsonb metadatos_iso
        timestamp fecha_creacion
    }

    GABIM_DATUM_EJES_SEGMENTOS {
        uuid id_galaxy PK
        varchar nombre_eje
        varchar eje_principal
        varchar origen
        varchar destino
        numeric longitud_m
        numeric longitud_acum_m
        varchar tipo_eje
        jsonb data_json
    }

    GABIM_DATUM_NIVELES ||--o{ GABIM_DATUM_EJES_SEGMENTOS : "contiene (contexto)"
```

---

## 4. Verificación de Funcionamiento

### Interfaz Gráfica (Web Hub)
- **Estética**: Implementada con CSS variable-based, dark mode y efectos de desenfoque gaussiano (glassmorphism).
- **Reactividad**: El formulario captura eventos `submit`, previene la recarga de página y utiliza `fetch` asíncrono para la comunicación.

### Backend (Galaxy Python API 🐍)
- **Tecnología**: Python 3.12 + FastAPI + asyncpg.
- **Seguridad**: Ejecución interpretada (evita bloqueos de binarios WDAC).
- **HTTPS**: Cifrado TLS utilizando `uvicorn` y certificados PEM locales.

---
**Resultado de la Auditoría**: La Fase 1 es **OPERATIVA** y cumple con los requisitos de puerto `8666` y `8665`.
