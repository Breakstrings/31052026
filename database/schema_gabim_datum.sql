-- INFRAESTRUCTURA GABIM DATUM
-- Base de datos: BIM-BOT

CREATE SCHEMA IF NOT EXISTS gabim_datum;

-- 1. Dimensión de Niveles (Jerarquía Vertical)
CREATE TABLE IF NOT EXISTS gabim_datum.dim_niveles (
    id_nivel UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    nombre_nivel VARCHAR(50) UNIQUE NOT NULL,
    elevacion_base_m DECIMAL(10,3),
    altura_entrepiso_m DECIMAL(10,3),
    elevacion_superior_m DECIMAL(10,3),
    tipo_nivel VARCHAR(50), -- “Cimentacion”, “Estructural”, “Cubierta”
    data_json JSONB
);

-- 2. Hechos de Grillas (Segmentación Horizontal)
CREATE TABLE IF NOT EXISTS gabim_datum.fact_grillas (
    id_galaxy UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    nombre_nivel VARCHAR(50) NOT NULL REFERENCES gabim_datum.dim_niveles(nombre_nivel),
    eje_principal VARCHAR(10),
    origen VARCHAR(10),       -- punto de inicio del segmento (ej. “A”)
    destino VARCHAR(10),      -- punto final del segmento (ej. “B”)
    longitud_m DECIMAL(10,2),
    longitud_acum_m DECIMAL(10,2),
    fecha_registro TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    data_json JSONB
);

COMMENT ON SCHEMA gabim_datum IS 'Esquema de orquestación GABIM para infraestructura Datum (LOD 500)';
