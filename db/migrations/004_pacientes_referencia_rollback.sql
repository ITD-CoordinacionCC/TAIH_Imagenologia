-- Rollback de 004: elimina únicamente la proyección local de pacientes y sus filas.
-- Exporta pacientes_referencia antes de ejecutar si necesitas conservar sus datos.
DROP TABLE IF EXISTS pacientes_referencia;
