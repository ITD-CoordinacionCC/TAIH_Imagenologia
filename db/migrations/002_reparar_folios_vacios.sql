-- Repara solicitudes creadas antes de que EF omitiera correctamente el folio generado por PostgreSQL.
BEGIN;

UPDATE solicitudes
SET folio_solicitud = 'IMG-' || to_char(CURRENT_DATE, 'YYYY') || '-' || lpad(nextval('solicitudes_folio_seq')::text, 6, '0')
WHERE NULLIF(btrim(folio_solicitud), '') IS NULL;

COMMIT;
