# Base de datos de Imagenología

La base se llama `hsp_imagenologia`. El archivo `schema.sql` crea las tablas y relaciones del módulo. Los archivos DICOM no se almacenan aquí: solo se guardan el Study Instance UID y referencias del PACS.

## Crear y cargar en pgAdmin

1. En pgAdmin, conecta al servidor PostgreSQL.
2. Clic derecho en **Databases** y elige **Create > Database**.
3. Escribe `hsp_imagenologia` como nombre y guarda.
4. Selecciona la base nueva y abre **Tools > Query Tool**.
5. Abre `schema.sql` en el Query Tool y pulsa **Execute**.
6. Actualiza **Schemas > public > Tables** para ver las tablas creadas.

El script crea estas tablas: `modalidades`, `pacientes_referencia`, `personal_referencia`, `equipos`, `mantenimientos_equipo`, `catalogo_estudios`, `solicitudes`, `agenda_equipo`, `estudios_realizados` e `informes_radiologicos`.

Para cargar el paciente de prueba de Expediente, ejecuta también `seeds/paciente_expediente_prueba.sql`. La tabla guarda solo UUID, número de expediente y nombre para resolver referencias en pantalla; Expediente Clínico continúa siendo el sistema maestro y conserva CURP y demás datos personales.

Para cargar un médico ficticio de prueba, ejecuta `seeds/personal_medico_prueba.sql`. El formulario mostrará su nombre y enviará internamente el UUID seleccionado. En producción, el directorio dueño del personal debe proporcionar la proyección actualizada por UUID.

## Actualizar una base existente

Si ya ejecutaste una versión anterior de `schema.sql`, selecciona `hsp_imagenologia`, abre **Tools > Query Tool**, carga `migrations/001_solicitudes_integracion.sql` y ejecútalo. Es una migración aditiva: conserva las solicitudes y los IDs internos existentes, y agrega UUID público, folio, referencia e indicaciones. No vuelvas a crear ni borrar la base.

Si una solicitud creada durante la primera prueba quedó con `folio_solicitud` vacío, ejecuta también `migrations/002_reparar_folios_vacios.sql` en esa misma base para asignarle un folio.

La programación reutiliza `agenda_equipo`, la restricción de traslapes y los campos de equipo y mantenimiento del esquema inicial. No requiere una migración adicional; las solicitudes deben tener aplicada `001_solicitudes_integracion.sql` para usar el estado `PROGRAMADA`.

El registro de realización reutiliza `estudios_realizados` del esquema inicial. No requiere una migración adicional: guarda `accession_number`, `dicom_study_instance_uid` y `pacs_study_id`, y no almacena los archivos de imagen.

El catálogo inicial incluye los códigos `RADIOGRAFIA`, `RADIOGRAFIA_PORTATIL`, `FLUOROSCOPIA`, `ULTRASONIDO`, `TOMOGRAFIA` y `RESONANCIA`. Sus duraciones iniciales son estimaciones editables en `catalogo_estudios`.

Los UUID de paciente, médico solicitante y radiólogo siguen siendo referencias externas. `pacientes_referencia` es una proyección local mínima de solo lectura usada para mostrar nombre y número de expediente; no sustituye la base maestra ni copia CURP, nacimiento o sexo. El horario de un equipo tiene una restricción para impedir reservaciones simultáneas. La regla de no agendar equipos fuera de servicio o en mantenimiento también debe validarse al crear la agenda en la aplicación.

`personal_referencia` es una proyección local mínima de solo lectura que resuelve `medicoSolicitanteUuid` a nombre. No reemplaza el directorio maestro de personal.
