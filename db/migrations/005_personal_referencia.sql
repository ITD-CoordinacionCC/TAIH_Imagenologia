-- Proyección local mínima para resolver UUID de médico a nombre en la interfaz.
-- No reemplaza el directorio maestro de personal del hospital.
CREATE TABLE IF NOT EXISTS personal_referencia (
    personal_uuid       UUID PRIMARY KEY,
    nombre_completo     VARCHAR(200) NOT NULL
);
