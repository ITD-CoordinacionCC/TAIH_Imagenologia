-- Registro mínimo del paciente de prueba compartido por Expediente Clínico.
-- No incluye CURP, fecha de nacimiento ni sexo; Expediente sigue siendo el dueño.
INSERT INTO pacientes_referencia (paciente_uuid, numero_expediente, nombre_completo)
VALUES (
    '7154c24d-dd56-41fd-bc27-06bfce64f5a2',
    'EXP-2026-000005',
    'Rosa Martínez Delgado'
)
ON CONFLICT (paciente_uuid) DO UPDATE SET
    numero_expediente = EXCLUDED.numero_expediente,
    nombre_completo = EXCLUDED.nombre_completo;
