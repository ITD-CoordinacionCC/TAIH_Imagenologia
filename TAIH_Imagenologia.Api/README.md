# API de Imagenología

## Consultas para el formulario de programación

### Listar estudios activos

`GET /api/catalogo/estudios`

Opcionalmente filtra por código de modalidad, por ejemplo `GET /api/catalogo/estudios?modalidad=RX`. Devuelve el ID y los datos descriptivos de cada estudio. Al crear una solicitud, envía el `codigo` del estudio en `attributes.estudio`.

### Listar equipos operativos de una modalidad

`GET /api/equipos?modalidad=RX`

El parámetro `modalidad` es obligatorio y acepta códigos activos como `RX`, `US`, `CT` o `MR`. Devuelve equipos cuyo estado actual es `operativo`, con su ID, código, nombre y sala; usa el ID como `equipoId` al programar. La disponibilidad durante un periodo de mantenimiento se valida al reservar y tendrá su consulta administrativa en el siguiente paso.

## Mantenimiento de equipos

### Programar mantenimiento

`POST /api/equipos/{equipoId}/mantenimientos`

```json
{
  "data": {
    "type": "mantenimientoEquipo",
    "attributes": {
      "tipo": "preventivo",
      "inicioProgramado": "2026-12-12T09:00:00-06:00",
      "finProgramado": "2026-12-12T11:00:00-06:00",
      "observaciones": "Revisión programada",
      "responsableId": "tecnico-123"
    }
  }
}
```

El equipo debe estar operativo y el inicio debe ser futuro. La API rechaza el periodo (`409`) si se cruza con una agenda o con otro mantenimiento activo. Los tipos válidos son `preventivo`, `correctivo` y `revision`.

### Consultar mantenimientos

`GET /api/equipos/{equipoId}/mantenimientos`

Devuelve los mantenimientos del equipo ordenados por fecha de inicio descendente, incluidos los completados y cancelados.

### Completar o cancelar mantenimiento

`PATCH /api/equipos/{equipoId}/mantenimientos/{mantenimientoId}`

```json
{
  "data": {
    "type": "mantenimientoEquipo",
    "attributes": {
      "estado": "completado"
    }
  }
}
```

`estado` acepta `completado` o `cancelado`. Solo se permite actualizar mantenimientos en estado `programado` o `en_proceso`; al cancelar, su periodo deja de bloquear reservas.

## Primer contrato: solicitudes de estudios

Antes de ejecutar una base creada con el esquema anterior, aplica `db/migrations/001_solicitudes_integracion.sql` en pgAdmin. Después inicia la API desde Visual Studio o con `dotnet run --project TAIH_Imagenologia.Api`.

### Registrar solicitud

`POST /api/solicitudes`

```json
{
  "data": {
    "type": "solicitudEstudio",
    "attributes": {
      "moduloOrigen": "QX",
      "claveOrigen": "019b0a6e-5c21-7d3a-9f4e-2b8c1d0e3f46",
      "folioReferencia": "QX-2026-000031",
      "pacienteUuid": "3f6c1a52-8d0e-4b7a-9c1d-2e5f7a8b9c01",
      "estudio": "FLUOROSCOPIA",
      "prioridad": "URGENTE",
      "medicoSolicitanteUuid": "a1b2c3d4-e5f6-4a7b-8c9d-0e1f2a3b4c5d",
      "indicaciones": "Sala SALA-03. Control de reducción de fractura de fémur"
    }
  }
}
```

Los módulos aceptados son `URG`, `PISO`, `QX` y `CE`; prioridades: `NORMAL`, `URGENTE`, `CRITICA`. El catálogo inicial está en `catalogo_estudios`. Repetir el par `moduloOrigen` + `claveOrigen` devuelve la solicitud existente sin duplicarla.

### Consultar solicitud

`GET /api/solicitudes/{folioSolicitud}`

Devuelve identificador público, código de estudio, estado y fecha de actualización local. Responde `404` cuando no encuentra el folio.

### Programar solicitud y reservar equipo

`POST /api/solicitudes/{folioSolicitud}/programacion`

```json
{
  "data": {
    "type": "programacionSolicitud",
    "attributes": {
      "equipoId": 1,
      "fechaHoraInicio": "2026-12-11T08:00:00-06:00"
    }
  }
}
```

La hora debe ser futura e incluir zona horaria. La duración se toma de `catalogo_estudios`; el equipo debe existir, estar operativo, corresponder a la modalidad y no tener mantenimiento ni otra reserva en ese intervalo. Si se guarda, la solicitud pasa a `PROGRAMADA` y la respuesta incluye la agenda, el equipo y las horas en UTC. Responde `404` si no existe la solicitud o el equipo, `409` si la solicitud ya no está pendiente o el equipo no puede reservarse, y `400` si los datos son inválidos.

### Registrar la realización y referencias PACS

`POST /api/solicitudes/{folioSolicitud}/realizacion`

```json
{
  "data": {
    "type": "realizacionEstudio",
    "attributes": {
      "accessionNumber": "ACC-2026-000031",
      "dicomStudyInstanceUid": "1.2.840.113619.2.55.3.604688123.781.1700000000.1",
      "pacsStudyId": "pacs-study-98765",
      "observaciones": "Estudio completado sin incidencias"
    }
  }
}
```

Los tres identificadores son obligatorios; `observaciones` es opcional. Solo se aceptan solicitudes `PROGRAMADA`. La operación registra las referencias en `estudios_realizados`, marca la agenda como realizada y cambia la solicitud a `REALIZADA` dentro de una transacción. Las imágenes permanecen en PACS. `GET /api/solicitudes/{folioSolicitud}` devuelve el estado y las referencias registradas. Responde `404` si no existe la solicitud, `409` si no está programada, ya fue realizada o una referencia está duplicada, y `400` si faltan datos o exceden los límites del esquema.

### Registrar y consultar el informe radiológico

`POST /api/solicitudes/{folioSolicitud}/informe`

```json
{
  "data": {
    "type": "informeRadiologico",
    "attributes": {
      "radiologoUuid": "b3f1a814-5d63-4ee1-8af2-6e19b6c2f809",
      "hallazgos": "No se observan fracturas ni lesiones óseas agudas.",
      "impresion": "Estudio sin alteraciones agudas."
    }
  }
}
```

Solo se acepta una solicitud `REALIZADA`. El endpoint guarda el informe como firmado, actualiza la solicitud a `INFORMADA` y registra `firmado_en` en UTC dentro de una transacción. Cada estudio admite un solo informe firmado; un segundo intento responde `409`. Responde `404` si no existe el folio, `409` si el estudio no está realizado o ya tiene informe, y `400` si los campos faltan o no son válidos.

El `GET /api/solicitudes/{folioSolicitud}` incluye `realizacion` con las referencias DICOM/PACS e `informe` con `hallazgos`, `impresion`, UUID del radiólogo y fecha de interpretación; antes de firmar, `informe` es `null`.

### Cancelar una solicitud

`PATCH /api/solicitudes/{folioSolicitud}/cancelacion`

```json
{
  "data": {
    "type": "cancelacionSolicitud",
    "attributes": {
      "motivoCancelacion": "El médico solicitante ya no requiere el estudio."
    }
  }
}
```

Solo se pueden cancelar solicitudes `SOLICITADA` o `PROGRAMADA`. Si ya estaba programada, la misma transacción marca su agenda como `cancelada` para liberar el equipo. Si ya fue realizada o informada, responde `409`; si el folio no existe, responde `404`.
