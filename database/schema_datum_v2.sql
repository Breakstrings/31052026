-- Infraestructura de Datos BIM-BOT
-- Target: PostgreSQL 18
-- Esquema: Grilla-Nivel

-- Limpieza total previa
DROP SCHEMA IF EXISTS "Grilla-Nivel" CASCADE;

CREATE SCHEMA "Grilla-Nivel";

-- 1. Tabla de Niveles
CREATE TABLE "Grilla-Nivel".niveles (
    id_bot UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    nombre VARCHAR(100) NOT NULL UNIQUE,
    elevacion_m NUMERIC(10, 4) NOT NULL,
    altura_m NUMERIC(10, 4),
    fecha_registro TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP
);

-- 2. Tabla de Grillas / Ejes
CREATE TABLE "Grilla-Nivel".ejes (
    id_bot UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    nombre_eje VARCHAR(50) NOT NULL,
    tipo VARCHAR(50),
    origen VARCHAR(50),
    destino VARCHAR(50),
    longitud_m NUMERIC(10, 4),
    fecha_registro TIMESTAMP WITH TIME ZONE DEFAULT CURRENT_TIMESTAMP
);

-- Comentarios
COMMENT ON SCHEMA "Grilla-Nivel" IS 'Esquema dedicado para la orquestación de niveles y ejes del bot de arquitectura.';
