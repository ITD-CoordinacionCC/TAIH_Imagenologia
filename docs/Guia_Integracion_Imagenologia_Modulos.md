# Integración de módulos con Imagenología

**Contratos de API, catálogo de estudios y ejemplos JSON**  
Guía técnica basada en la implementación local del repositorio.  
Actualizada: 10 de diciembre de 2026.

> La URL desplegada y la autenticación de servicio siguen pendientes de coordinación. `http://localhost:5027` solo sirve en la computadora donde corre la API.

## Módulos relacionados

| Módulo | Código | Uso de la API |
|---|---|---|
| Urgencias | `URG` | Solicita estudios y consulta estado, realización e informe. |
| Piso Hospitalario | `HOS` | Solicita estudios y consulta estado y resultado. Se acepta `PISO` como alias legado al recibir solicitudes. |
| Quirófano | `QX` | Solicita fluoroscopía o radiografía portátil y consulta su estado. |
| Consulta Externa | `CE` | Solicita estudios complementarios y consulta resultado. |
| Expediente Clínico | `IMG` | Imagenología envía el informe y las referencias PACS al endpoint de documentos adjuntos. |

Cada módulo conserva su propia base de datos. Los módulos no leen ni escriben directamente en PostgreSQL de Imagenología: se comunican por HTTP y JSON mediante esta API.

## Estructura de la solución

| Capa | Responsabilidad |
|---|---|
| `TAIH_Imagenologia.Api` | Rutas HTTP, controladores y contratos JSON. |
| `TAIH_Imagenologia.Application` | Comandos y consultas CQRS enviados mediante MediatR. |
| `TAIH_Imagenologia.Domain` | Entidades y reglas del módulo. |
| `TAIH_Imagenologia.Infraestructura` | Persistencia PostgreSQL con Entity Framework Core. |

## Datos comunes

### Módulos, prioridades y estados

| Dato | Valores aceptados |
|---|---|
| `moduloOrigen` | `URG`, `HOS`, `QX`, `CE` (`PISO` se acepta como alias legado) |
| `prioridad` | `NORMAL`, `URGENTE` o `CRITICA`. Urgencias indicó que usará `NORMAL` o `URGENTE`. |
| `estado` | `SOLICITADA`, `PROGRAMADA`, `REALIZADA`, `INFORMADA`, `CANCELADA`, `RECHAZADA` |

El flujo implementa `SOLICITADA → PROGRAMADA → REALIZADA → INFORMADA`, rechazo desde `SOLICITADA` y cancelación desde `SOLICITADA` o `PROGRAMADA`.

### Catálogo de modalidades y estudios

| Modalidad | Códigos iniciales de estudio |
|---|---|
| `RX` | `RADIOGRAFIA`, `RADIOGRAFIA_PORTATIL`, `FLUOROSCOPIA` |
| `US` | `ULTRASONIDO` |
| `CT` | `TOMOGRAFIA` |
| `MR` | `RESONANCIA` |

Consulta la API para obtener los códigos activos. Los nombres y duraciones iniciales son editables en `catalogo_estudios`; las duraciones cargadas inicialmente son estimaciones operativas, no indicaciones clínicas.

## Consultar catálogo y equipos

### Estudios activos

`GET /api/catalogo/estudios`

Opcionalmente filtra por modalidad, por ejemplo `GET /api/catalogo/estudios?modalidad=RX`. El atributo `codigo` es el valor que se envía en `attributes.estudio` al crear una solicitud.

```json
{
  "data": [
    {
      "type": "estudioCatalogo",
      "id": "3",
      "attributes": {
        "codigo": "FLUOROSCOPIA",
        "nombre": "Fluoroscopía",
        "modalidad": "RX",
        "nombreModalidad": "Radiografia",
        "duracionMinutos": 30,
        "requiereContraste": false,
        "indicaciones": null
      }
    }
  ]
}
```

### Equipos por modalidad

`GET /api/equipos?modalidad=RX`

También acepta `US`, `CT` o `MR`. El `id` de cada elemento se envía como `equipoId` al programar. Por defecto solo lista equipos operativos. Para consultar también equipos en mantenimiento u otros estados, agrega `incluirNoOperativos=true`. Al reservar, la API revisa mantenimiento y traslapes de agenda.

```json
{
  "data": [
    {
      "type": "equipo",
      "id": "1",
      "attributes": {
        "codigo": "RX-01",
        "nombre": "Rayos X portátil",
        "modalidad": "RX",
        "nombreModalidad": "Radiografia",
        "sala": "Imagenología",
        "estado": "operativo"
      }
    }
  ]
}
```

## Crear y consultar una solicitud

### Crear solicitud de estudio

`POST /api/solicitudes`

`claveOrigen` es un UUID único por pedido en el módulo que lo envía. El par `moduloOrigen` + `claveOrigen` hace idempotente la operación: si se repite, Imagenología devuelve el folio existente sin duplicar la solicitud.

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
      "indicaciones": "Sala SALA-03. Control de reducción de fractura"
    }
  }
}
```

Una solicitud nueva responde `201 Created`; un reintento con la misma clave responde `200 OK` con el mismo folio.

Los módulos deben seguir enviando `pacienteUuid`, que debe ser el UUID común asignado por Expediente Clínico. Imagenología conserva ese UUID en la solicitud. Para mostrar nombre y número de expediente, la interfaz consulta una proyección local mínima (`pacientes_referencia`); la base maestra de pacientes sigue perteneciendo a Expediente.

`medicoSolicitanteUuid` también se conserva como UUID en el contrato. Para mostrar su nombre en Imagenología se usa la proyección local `personal_referencia`; el directorio maestro de empleados pertenece al módulo dueño del personal.

```json
{
  "data": {
    "type": "solicitudEstudio",
    "attributes": {
      "solicitudId": "36d1d152-635f-4f70-952c-9a1f1bc06f77",
      "folioSolicitud": "IMG-2026-000001",
      "estado": "SOLICITADA"
    }
  }
}
```

### Consultar estado y resultado

`GET /api/solicitudes/{folioSolicitud}`

Responde `404` si el folio no existe. `realizacion` e `informe` son `null` hasta que se registren. Después, la respuesta incluye las referencias DICOM/PACS y el informe firmado.

```json
{
  "data": {
    "type": "solicitudEstudio",
    "attributes": {
      "solicitudId": "36d1d152-635f-4f70-952c-9a1f1bc06f77",
      "folioSolicitud": "IMG-2026-000001",
      "estudio": "FLUOROSCOPIA",
      "estado": "INFORMADA",
      "fechaActualizacion": "2026-12-10T15:10:14",
      "motivoCancelacion": null,
      "realizacion": {
        "accessionNumber": "ACC-2026-000031",
        "dicomStudyInstanceUid": "1.2.840.113619.2.55.3.604688123.781.1700000000.1",
        "pacsStudyId": "pacs-study-98765",
        "realizadoEn": "2026-12-10T21:10:14.4376714+00:00"
      },
      "informe": {
        "informeId": 1,
        "radiologoUuid": "b3f1a814-5d63-4ee1-8af2-6e19b6c2f809",
        "hallazgos": "No se observan lesiones óseas agudas.",
        "impresion": "Estudio sin alteraciones agudas.",
        "fechaInterpretacion": "2026-12-10T21:20:00+00:00",
        "firmado": true
      }
    }
  }
}
```

### Listar solicitudes

`GET /api/solicitudes?estado=SOLICITADA&moduloOrigen=URG&pagina=1&tamano=25`

Todos los filtros son opcionales. `estado` acepta los estados oficiales; `moduloOrigen` acepta `URG`, `HOS`, `QX` o `CE` (también se acepta el alias legado `PISO`); `tamano` va de 1 a 100. La respuesta contiene `data` con solicitudes y `meta` con página, tamaño, total y total de páginas.

También se puede filtrar por prioridad: `?prioridad=URGENTE`. Si no se filtra, solicitudes `SOLICITADA`/`PROGRAMADA` aparecen antes que las cerradas y se ordenan por prioridad `CRITICA`, `URGENTE`, `NORMAL`; la actualización más reciente desempata.

### Fechas

Envía fechas de programación y mantenimiento en ISO 8601 con zona horaria, por ejemplo `2026-12-11T08:00:00-06:00`. Las respuestas de agenda, realización e informe usan ISO 8601. `fechaActualizacion` se devuelve como hora local del centro sin sufijo de zona.

## Programar y realizar un estudio

### Programar y reservar equipo

`POST /api/solicitudes/{folioSolicitud}/programacion`

La duración se toma del catálogo. La API valida que el equipo exista, esté operativo, corresponda a la modalidad, no esté en mantenimiento y no tenga otra reserva en ese intervalo.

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

Responde `200 OK` con `agendaId`, equipo, sala, inicio, fin y estado `PROGRAMADA`. Un horario ocupado, mantenimiento o estado no permitido responde `409 Conflict`.

### Rechazar solicitud

`PATCH /api/solicitudes/{folioSolicitud}/estado`

Para rechazar una solicitud pendiente, envía `RECHAZADA` y un motivo; solo aplica desde `SOLICITADA`.

```json
{
  "data": {
    "type": "cambioEstadoSolicitud",
    "attributes": {
      "estado": "RECHAZADA",
      "motivoRechazo": "El estudio solicitado no corresponde al catálogo disponible."
    }
  }
}
```

Responde `200 OK` con el estado actualizado. Transiciones no válidas responden `409 Conflict`; un folio inexistente responde `404`.

### Registrar realización y referencias PACS

`POST /api/solicitudes/{folioSolicitud}/realizacion`

Solo se permite cuando el estado es `PROGRAMADA`. La operación registra el estudio, marca la agenda como realizada y cambia la solicitud a `REALIZADA`.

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

Las imágenes no se envían en el JSON ni se guardan en la base de Imagenología. PACS conserva los archivos; Imagenología guarda los identificadores para localizarlos.

### Registrar preparación y atención del paciente

`PUT /api/solicitudes/{folioSolicitud}/atencion-paciente`

Solo se permite en estado `PROGRAMADA`. El checklist se puede guardar o actualizar antes de registrar la realización. No bloquea la realización y no reemplaza las indicaciones clínicas propias de cada estudio.

```json
{
  "data": {
    "type": "atencionPacienteSolicitud",
    "attributes": {
      "identidadVerificada": true,
      "preparacionConfirmada": true,
      "explicacionProporcionada": true,
      "asistenciaRequerida": false,
      "asistenciaProporcionada": false,
      "observaciones": "Paciente orientado sobre el procedimiento",
      "responsableId": "tecnico-123"
    }
  }
}
```

El detalle devuelve el registro en `atencionPaciente`, o `null` si todavía no existe. No almacena nombre ni otros datos identificables del paciente.

### Firmar el informe radiológico

`POST /api/solicitudes/{folioSolicitud}/informe`

Solo se permite si la solicitud está `REALIZADA`. La API registra un informe firmado, guarda la fecha de firma y actualiza el estado a `INFORMADA`. Solo se admite un informe firmado por estudio.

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

### Enviar el resultado firmado a Expediente Clínico

Cuando la solicitud esté `INFORMADA`, el personal puede enviarla desde el detalle de la solicitud en la interfaz, con **Enviar resultado a Expediente**. La interfaz llama al backend de Imagenología; el token nunca se guarda en el navegador.

El backend envía `POST /api/documentos-adjuntos` a Expediente con el token de servicio `IMG`:

```json
{
  "data": {
    "type": "documentoAdjunto",
    "attributes": {
      "moduloOrigen": "IMG",
      "folioReferencia": "IMG-2026-000455",
      "pacienteUuid": "7154c24d-dd56-41fd-bc27-06bfce64f5a2",
      "tipoDocumento": "RESULTADO_IMAGENOLOGIA",
      "autorPersonalUuid": "c3d4e5f6-a7b8-4c9d-8e1f-2a3b4c5d6e7f",
      "fechaDocumento": "2026-12-11",
      "titulo": "Ultrasonido abdominal",
      "folioOrden": "IMG-2026-000455",
      "referenciaImagenes": {
        "dicomStudyInstanceUid": "1.2.840.113619.2.55.3.604688123.781.1700000000.1",
        "pacsStudyId": "pacs-study-98765"
      },
      "contenido": {
        "estado": "INFORMADA",
        "informe": {
          "hallazgos": "No se observan alteraciones.",
          "impresion": "Estudio sin alteraciones agudas."
        }
      },
      "archivo": null
    }
  }
}
```

`folioReferencia` y `folioOrden` usan el mismo folio `IMG-...`; por lo tanto, Expediente puede tratar un reintento como idempotente. El resultado incluye informe y referencias PACS, no los archivos de imagen.

Configura la base URL y el token temporal en User Secrets del proyecto API (no los guardes en el repositorio):

```powershell
dotnet user-secrets set "Expediente:BaseUrl" "https://ultimately-disturbed-lot-survey.trycloudflare.com" --project TAIH_Imagenologia.Api
dotnet user-secrets set "Expediente:BearerToken" "<token privado de IMG>" --project TAIH_Imagenologia.Api
```

El token de pruebas vence a los 60 minutos. Expediente proporciona la URL de pruebas; si su URL de Cloudflare cambia, actualiza el secreto `Expediente:BaseUrl`.

## Cancelar solicitud

`PATCH /api/solicitudes/{folioSolicitud}/cancelacion`

Solo se puede cancelar desde `SOLICITADA` o `PROGRAMADA`. Si ya había una agenda, la misma operación la marca cancelada para liberar el equipo. Una solicitud realizada o informada responde `409 Conflict`.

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

## Mantenimiento de equipos

Estas rutas son para la operación administrativa de Imagenología; no forman parte de la solicitud que envían los módulos clínicos.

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

Los tipos válidos son `preventivo`, `correctivo` y `revision`. Se rechaza con `409` si el periodo se cruza con una agenda u otro mantenimiento activo.

### Consultar, completar o cancelar mantenimiento

- Consultar: `GET /api/equipos/{equipoId}/mantenimientos`
- Actualizar: `PATCH /api/equipos/{equipoId}/mantenimientos/{mantenimientoId}`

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

El estado admite `completado` o `cancelado`. Solo se actualizan mantenimientos `programado` o `en_proceso`; un mantenimiento cancelado deja de bloquear reservas.

## Códigos HTTP frecuentes

| Código | Significado |
|---|---|
| `200` | Consulta o actualización exitosa; también un reintento idempotente. |
| `201` | Se creó una solicitud, un informe o un mantenimiento. |
| `400` | JSON, UUID, prioridad, catálogo o fechas no válidos. |
| `404` | No existe el folio, equipo o mantenimiento indicado. |
| `409` | Estado incompatible, equipo ocupado, mantenimiento traslapado o duplicado. |
| `503` | Servicio no disponible; el módulo puede reintentar con la misma `claveOrigen`. |

## Correspondencia con la base de datos

| JSON o dato externo | Campo / tabla de Imagenología |
|---|---|
| `moduloOrigen` | `solicitudes.modulo_origen` (`URG` → `urgencias`; `HOS`/`PISO` → `piso_hospitalario`; `QX` → `quirofano`; `CE` → `consulta_externa`). |
| `claveOrigen` | `solicitudes.solicitud_externa_id`; llave junto con `modulo_origen` para evitar duplicados. |
| `folioReferencia` | `solicitudes.folio_referencia`. |
| `pacienteUuid` / `medicoSolicitanteUuid` | `solicitudes.paciente_id_externo` / `medico_solicitante_id`; son referencias, no datos personales duplicados. |
| `estudio` | `catalogo_estudios.codigo`; se resuelve al ID y modalidad internos. |
| `equipoId` e intervalo | `agenda_equipo`, validando `equipos` y `mantenimientos_equipo`. |
| `accessionNumber` / UID DICOM / ID PACS | `estudios_realizados`; se guardan identificadores, no imágenes. |
| `radiologoUuid` / `hallazgos` / `impresion` | `informes_radiologicos.radiologo_id` / `hallazgos` / `impresion`. |

## Nombres de informe

El contrato principal de esta guía —y el que debe usar Piso Hospitalario— es `radiologoUuid`, `hallazgos`, `impresion` y `fechaInterpretacion`, tal como aparece en el ejemplo del GET de detalle.

Para mantener compatibilidad con la propuesta de Urgencias, el GET y la respuesta de creación incluyen además los siguientes alias:

| Alias de Urgencias | Campo principal de la guía |
|---|---|
| `texto` | `hallazgos` |
| `conclusion` | `impresion` |
| `fechaInforme` | `fechaInterpretacion` |
| `personalUuid` | `radiologoUuid` |

El request para registrar el informe permanece con `radiologoUuid`, `hallazgos` e `impresion`. Los módulos que sigan esta guía pueden ignorar los alias adicionales.

## Pendiente de coordinación

- URL desplegada de Imagenología para que otros módulos la consuman.
- Credenciales permanentes del módulo `IMG`; para las pruebas actuales se utiliza el token temporal entregado por Expediente.

**Fuentes técnicas:** `TAIH_Imagenologia.Api/README.md`, controladores de Solicitudes, Catálogos y Mantenimientos, y `db/schema.sql`.

## Cobertura de las actividades del servicio

| Actividad de Imagenología | Cobertura del sistema |
|---|---|
| Realización de estudios | Agenda equipo/horario y registra las referencias del estudio realizado. La ejecución física la hace el personal con el equipo. |
| Apoyo al diagnóstico | Guarda referencias DICOM/PACS; para mostrar la imagen se necesita configurar un PACS y un visor. |
| Interpretación | Registra y firma informes radiológicos. |
| Atención al paciente | Guarda checklist de identidad, preparación, orientación y asistencia. |
| Mantenimiento | Programa y administra mantenimientos, y evita reservar equipo en periodos bloqueados. |
| Gestión de estudios e imágenes | Gestiona solicitudes, agenda, realización e informe. Las imágenes quedan en el PACS. |
| Atención oportuna | Prioriza solicitudes pendientes/programadas y ordena `CRITICA`, `URGENTE`, `NORMAL`; la prioridad clínica la define el módulo solicitante. |
