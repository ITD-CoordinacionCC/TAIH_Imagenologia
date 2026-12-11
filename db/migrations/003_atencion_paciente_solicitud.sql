-- Añade el checklist operativo de preparación y asistencia al paciente.
-- Ejecutar una sola vez sobre hsp_imagenologia en instalaciones existentes.
CREATE TABLE IF NOT EXISTS atencion_paciente_solicitud (
    solicitud_id              BIGINT PRIMARY KEY REFERENCES solicitudes (solicitud_id) ON DELETE CASCADE,
    identidad_verificada      BOOLEAN NOT NULL DEFAULT FALSE,
    preparacion_confirmada    BOOLEAN NOT NULL DEFAULT FALSE,
    explicacion_proporcionada BOOLEAN NOT NULL DEFAULT FALSE,
    asistencia_requerida      BOOLEAN NOT NULL DEFAULT FALSE,
    asistencia_proporcionada  BOOLEAN NOT NULL DEFAULT FALSE,
    observaciones             TEXT,
    responsable_id            VARCHAR(100),
    actualizada_en            TIMESTAMPTZ NOT NULL DEFAULT NOW()
);
