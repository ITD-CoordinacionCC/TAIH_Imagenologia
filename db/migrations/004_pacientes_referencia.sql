-- Proyección local mínima para resolver UUID de paciente a nombre en la interfaz.
-- No reemplaza ni modifica los datos maestros de Expediente Clínico.
CREATE TABLE IF NOT EXISTS pacientes_referencia (
    paciente_uuid       UUID PRIMARY KEY,
    numero_expediente   VARCHAR(40) NOT NULL UNIQUE,
    nombre_completo     VARCHAR(200) NOT NULL
);
