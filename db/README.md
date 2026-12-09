# Base de datos de Imagenología

La base se llama `hsp_imagenologia`. El archivo `schema.sql` crea las tablas y relaciones del módulo. Los archivos DICOM no se almacenan aquí: solo se guardan el Study Instance UID y referencias del PACS.

## Crear y cargar en pgAdmin

1. En pgAdmin, conecta al servidor PostgreSQL.
2. Clic derecho en **Databases** y elige **Create > Database**.
3. Escribe `hsp_imagenologia` como nombre y guarda.
4. Selecciona la base nueva y abre **Tools > Query Tool**.
5. Abre `schema.sql` en el Query Tool y pulsa **Execute**.
6. Actualiza **Schemas > public > Tables** para ver las tablas creadas.

El script crea estas tablas: `modalidades`, `equipos`, `mantenimientos_equipo`, `catalogo_estudios`, `solicitudes`, `agenda_equipo`, `estudios_realizados` e `informes_radiologicos`.

Los identificadores de paciente, médico solicitante y radiólogo son referencias externas; no se duplican cuentas ni datos personales del expediente en esta base. El horario de un equipo tiene una restricción para impedir reservaciones simultáneas. La regla de no agendar equipos fuera de servicio o en mantenimiento también debe validarse al crear la agenda en la aplicación.
