-- Esquema para la Base de Datos de GABIM Arquitectura
-- Target: PostgreSQL 18
-- Disciplina: Datum (Niveles y Grillas)

CREATE SCHEMA IF NOT EXISTS gabim_datum;

-- Tabla para gestionar los niveles del proyecto
CREATE TABLE IF NOT EXISTS gabim_datum.niveles (
    id_galaxy UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    nombre VARCHAR(100) NOT NULL UNIQUE,
    elevacion NUMERIC(10, 4) NOT NULL,
    crear_vista_planta BOOLEAN DEFAULT TRUE,
    comentario TEXT,
    fecha_creacion TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    fecha_actualizacion TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP
);

-- Tabla para gestionar las rejillas (ejes) del proyecto
CREATE TABLE IF NOT EXISTS gabim_datum.ejes (
    id_galaxy UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    nombre VARCHAR(50) NOT NULL UNIQUE,
    inicio_x NUMERIC(10, 4) NOT NULL,
    inicio_y NUMERIC(10, 4) NOT NULL,
    inicio_z NUMERIC(10, 4) NOT NULL,
    fin_x NUMERIC(10, 4) NOT NULL,
    fin_y NUMERIC(10, 4) NOT NULL,
    fin_z NUMERIC(10, 4) NOT NULL,
    es_arco BOOLEAN DEFAULT FALSE,
    radio NUMERIC(10, 4),
    comentario TEXT,
    fecha_creacion TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP,
    fecha_actualizacion TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP
);

-- Índices para búsqueda rápida por nombre
CREATE INDEX IF NOT EXISTS idx_niveles_nombre ON gabim_datum.niveles(nombre);
CREATE INDEX IF NOT EXISTS idx_ejes_nombre ON gabim_datum.ejes(nombre);

-- Comentario de la tabla en español
COMMENT ON TABLE gabim_datum.niveles IS 'Almacena la definición de niveles maestros para la coordinación BIM.';
COMMENT ON TABLE gabim_datum.ejes IS 'Almacena la definición de ejes coordenados y rejillas del proyecto.';
