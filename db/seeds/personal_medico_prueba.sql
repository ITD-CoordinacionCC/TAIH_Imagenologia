-- Médico ficticio para probar solicitudes. No corresponde a personal real.
INSERT INTO personal_referencia (personal_uuid, nombre_completo)
VALUES (
    '9af798d6-3db6-495a-8b37-c46a072e229a',
    'Médico de prueba'
)
ON CONFLICT (personal_uuid) DO UPDATE SET
    nombre_completo = EXCLUDED.nombre_completo;
