-- Migración aditiva para bases creadas con una versión anterior de schema.sql.
-- Conserva solicitudes y las llaves BIGINT que usan agenda_equipo y estudios_realizados.
BEGIN;

CREATE SEQUENCE IF NOT EXISTS solicitudes_folio_seq START WITH 1;

ALTER TABLE solicitudes
    ADD COLUMN IF NOT EXISTS solicitud_uuid UUID,
    ADD COLUMN IF NOT EXISTS folio_solicitud VARCHAR(32),
    ADD COLUMN IF NOT EXISTS folio_referencia VARCHAR(100),
    ADD COLUMN IF NOT EXISTS indicaciones TEXT;

-- Cambia los estados anteriores al contrato aceptado.
ALTER TABLE solicitudes DROP CONSTRAINT IF EXISTS solicitudes_estado_check;
UPDATE solicitudes
SET estado = CASE lower(estado)
    WHEN 'recibida' THEN 'SOLICITADA'
    WHEN 'solicitada' THEN 'SOLICITADA'
    WHEN 'devuelta' THEN 'RECHAZADA'
    WHEN 'rechazada' THEN 'RECHAZADA'
    WHEN 'programada' THEN 'PROGRAMADA'
    WHEN 'en_proceso' THEN 'EN_SALA'
    WHEN 'en_sala' THEN 'EN_SALA'
    WHEN 'realizada' THEN 'REALIZADA'
    WHEN 'con_incidencia' THEN 'REALIZADA'
    WHEN 'resultado_disponible' THEN 'INFORMADA'
    WHEN 'informada' THEN 'INFORMADA'
    WHEN 'cancelada' THEN 'CANCELADA'
    ELSE estado
END;
ALTER TABLE solicitudes
    ALTER COLUMN estado SET DEFAULT 'SOLICITADA',
    ADD CONSTRAINT solicitudes_estado_check
        CHECK (estado IN ('SOLICITADA', 'PROGRAMADA', 'EN_SALA', 'REALIZADA', 'INFORMADA', 'CANCELADA', 'RECHAZADA'));

UPDATE solicitudes
SET solicitud_uuid = gen_random_uuid()
WHERE solicitud_uuid IS NULL;

UPDATE solicitudes AS solicitud
SET folio_solicitud = 'IMG-' || to_char(CURRENT_DATE, 'YYYY') || '-' || lpad(nextval('solicitudes_folio_seq')::text, 6, '0')
WHERE solicitud.folio_solicitud IS NULL;

ALTER TABLE solicitudes
    ALTER COLUMN solicitud_uuid SET DEFAULT gen_random_uuid(),
    ALTER COLUMN solicitud_uuid SET NOT NULL,
    ALTER COLUMN folio_solicitud SET DEFAULT
        ('IMG-' || to_char(CURRENT_DATE, 'YYYY') || '-' || lpad(nextval('solicitudes_folio_seq')::text, 6, '0')),
    ALTER COLUMN folio_solicitud SET NOT NULL;

CREATE UNIQUE INDEX IF NOT EXISTS ux_solicitudes_solicitud_uuid ON solicitudes (solicitud_uuid);
CREATE UNIQUE INDEX IF NOT EXISTS ux_solicitudes_folio_solicitud ON solicitudes (folio_solicitud);

-- Catálogo común inicial. Las duraciones son estimaciones modificables.
INSERT INTO catalogo_estudios (codigo, nombre, modalidad_id, duracion_minutos)
SELECT datos.codigo, datos.nombre, modalidades.modalidad_id, datos.duracion_minutos
FROM (VALUES
    ('RADIOGRAFIA', 'Radiografía', 'RX', 30),
    ('RADIOGRAFIA_PORTATIL', 'Radiografía portátil', 'RX', 30),
    ('FLUOROSCOPIA', 'Fluoroscopía', 'RX', 30),
    ('ULTRASONIDO', 'Ultrasonido', 'US', 30),
    ('TOMOGRAFIA', 'Tomografía', 'CT', 45),
    ('RESONANCIA', 'Resonancia magnética', 'MR', 60)
) AS datos(codigo, nombre, modalidad_codigo, duracion_minutos)
JOIN modalidades ON modalidades.codigo = datos.modalidad_codigo
ON CONFLICT (codigo) DO NOTHING;

COMMIT;
