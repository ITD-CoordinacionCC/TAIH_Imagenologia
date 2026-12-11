-- Rollback de 005: elimina únicamente la proyección local de personal y sus filas.
-- Exporta personal_referencia antes de ejecutar si necesitas conservar sus datos.
DROP TABLE IF EXISTS personal_referencia;
