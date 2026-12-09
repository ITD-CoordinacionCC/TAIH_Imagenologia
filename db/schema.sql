-- Esquema inicial para el modulo TAIH_Imagenologia.
-- En pgAdmin: crea primero la base hsp_imagenologia y ejecuta este archivo
-- conectado a esa base de datos.

CREATE EXTENSION IF NOT EXISTS btree_gist;

CREATE TABLE IF NOT EXISTS modalidades (
    modalidad_id       BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    codigo             VARCHAR(20) NOT NULL UNIQUE,
    nombre             VARCHAR(80) NOT NULL UNIQUE,
    activa             BOOLEAN NOT NULL DEFAULT TRUE
);

INSERT INTO modalidades (codigo, nombre) VALUES
    ('RX', 'Radiografia'),
    ('US', 'Ultrasonido'),
    ('CT', 'Tomografia'),
    ('MR', 'Resonancia magnetica')
ON CONFLICT (codigo) DO NOTHING;

CREATE TABLE IF NOT EXISTS catalogo_estudios (
    estudio_catalogo_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    codigo              VARCHAR(40) NOT NULL UNIQUE,
    nombre              VARCHAR(160) NOT NULL,
    modalidad_id        BIGINT NOT NULL REFERENCES modalidades (modalidad_id),
    duracion_minutos    INTEGER NOT NULL CHECK (duracion_minutos > 0),
    indicaciones        TEXT,
    requiere_contraste  BOOLEAN NOT NULL DEFAULT FALSE,
    activo              BOOLEAN NOT NULL DEFAULT TRUE,
    UNIQUE (estudio_catalogo_id, modalidad_id)
);

CREATE TABLE IF NOT EXISTS equipos (
    equipo_id           BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    codigo              VARCHAR(40) NOT NULL UNIQUE,
    nombre              VARCHAR(120) NOT NULL,
    modalidad_id        BIGINT NOT NULL REFERENCES modalidades (modalidad_id),
    sala                VARCHAR(80),
    estado              VARCHAR(20) NOT NULL DEFAULT 'operativo'
                        CHECK (estado IN ('operativo', 'mantenimiento', 'fuera_servicio', 'inactivo')),
    notas               TEXT,
    creado_en           TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE (equipo_id, modalidad_id)
);

CREATE TABLE IF NOT EXISTS mantenimientos_equipo (
    mantenimiento_id   BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    equipo_id           BIGINT NOT NULL REFERENCES equipos (equipo_id),
    tipo                VARCHAR(20) NOT NULL
                        CHECK (tipo IN ('preventivo', 'correctivo', 'revision')),
    estado              VARCHAR(20) NOT NULL DEFAULT 'programado'
                        CHECK (estado IN ('programado', 'en_proceso', 'completado', 'cancelado')),
    inicio_programado   TIMESTAMPTZ NOT NULL,
    fin_programado      TIMESTAMPTZ NOT NULL,
    observaciones       TEXT,
    responsable_id      VARCHAR(100),
    creado_en           TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CHECK (fin_programado > inicio_programado)
);

CREATE TABLE IF NOT EXISTS solicitudes (
    solicitud_id           BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    modulo_origen          VARCHAR(30) NOT NULL
                           CHECK (modulo_origen IN ('urgencias', 'piso_hospitalario', 'quirofano', 'consulta_externa')),
    solicitud_externa_id   VARCHAR(100) NOT NULL,
    paciente_id_externo    VARCHAR(100) NOT NULL,
    medico_solicitante_id  VARCHAR(100) NOT NULL,
    estudio_catalogo_id    BIGINT NOT NULL,
    modalidad_id           BIGINT NOT NULL,
    prioridad              VARCHAR(20) NOT NULL DEFAULT 'normal'
                           CHECK (prioridad IN ('normal', 'urgente', 'critica')),
    estado                 VARCHAR(24) NOT NULL DEFAULT 'recibida'
                           CHECK (estado IN ('recibida', 'devuelta', 'programada', 'en_proceso', 'realizada', 'con_incidencia', 'cancelada', 'resultado_disponible')),
    motivo_devolucion      TEXT,
    motivo_cancelacion     TEXT,
    creada_en              TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    actualizada_en         TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    UNIQUE (modulo_origen, solicitud_externa_id),
    UNIQUE (solicitud_id, modalidad_id),
    FOREIGN KEY (estudio_catalogo_id, modalidad_id)
        REFERENCES catalogo_estudios (estudio_catalogo_id, modalidad_id)
);

CREATE TABLE IF NOT EXISTS agenda_equipo (
    agenda_id           BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    solicitud_id        BIGINT NOT NULL UNIQUE,
    equipo_id           BIGINT NOT NULL,
    modalidad_id        BIGINT NOT NULL,
    inicio              TIMESTAMPTZ NOT NULL,
    fin                 TIMESTAMPTZ NOT NULL,
    estado              VARCHAR(20) NOT NULL DEFAULT 'programada'
                        CHECK (estado IN ('programada', 'cancelada', 'realizada', 'con_incidencia')),
    creada_en           TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CHECK (fin > inicio),
    FOREIGN KEY (solicitud_id, modalidad_id)
        REFERENCES solicitudes (solicitud_id, modalidad_id),
    FOREIGN KEY (equipo_id, modalidad_id)
        REFERENCES equipos (equipo_id, modalidad_id),
    UNIQUE (solicitud_id, agenda_id),
    EXCLUDE USING gist (
        equipo_id WITH =,
        tstzrange(inicio, fin, '[)') WITH &&
    ) WHERE (estado <> 'cancelada')
);

CREATE TABLE IF NOT EXISTS estudios_realizados (
    estudio_realizado_id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    solicitud_id          BIGINT NOT NULL UNIQUE REFERENCES solicitudes (solicitud_id),
    agenda_id             BIGINT NOT NULL UNIQUE,
    estado                VARCHAR(20) NOT NULL
                          CHECK (estado IN ('realizado', 'con_incidencia')),
    realizado_en          TIMESTAMPTZ,
    observaciones         TEXT,
    accession_number      VARCHAR(80) UNIQUE,
    dicom_study_instance_uid VARCHAR(128) UNIQUE,
    pacs_study_id         VARCHAR(128),
    creado_en             TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    CHECK (estado <> 'realizado' OR realizado_en IS NOT NULL),
    FOREIGN KEY (solicitud_id, agenda_id)
        REFERENCES agenda_equipo (solicitud_id, agenda_id)
);

CREATE TABLE IF NOT EXISTS informes_radiologicos (
    informe_id            BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    estudio_realizado_id  BIGINT NOT NULL UNIQUE REFERENCES estudios_realizados (estudio_realizado_id),
    radiologo_id          VARCHAR(100) NOT NULL,
    hallazgos             TEXT NOT NULL,
    impresion             TEXT NOT NULL,
    estado                VARCHAR(12) NOT NULL DEFAULT 'borrador'
                          CHECK (estado IN ('borrador', 'firmado')),
    creado_en             TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    firmado_en            TIMESTAMPTZ,
    CHECK ((estado = 'borrador' AND firmado_en IS NULL) OR (estado = 'firmado' AND firmado_en IS NOT NULL))
);

CREATE INDEX IF NOT EXISTS ix_solicitudes_cola
    ON solicitudes (estado, prioridad, creada_en);

CREATE INDEX IF NOT EXISTS ix_solicitudes_paciente
    ON solicitudes (paciente_id_externo, creada_en DESC);

CREATE INDEX IF NOT EXISTS ix_agenda_equipo_inicio
    ON agenda_equipo (equipo_id, inicio);

CREATE INDEX IF NOT EXISTS ix_mantenimientos_equipo_fecha
    ON mantenimientos_equipo (equipo_id, inicio_programado);
