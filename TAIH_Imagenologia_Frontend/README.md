# Frontend de Imagenología

Interfaz estática (HTML, Bootstrap 5 y JavaScript) para atender las solicitudes guardadas por la API. No se conecta directamente a PostgreSQL y no almacena las imágenes médicas.

## Ejecutar con Docker (recomendado)

Desde la raíz del repositorio:

```powershell
if (-not (Test-Path .env)) { Copy-Item .env.example .env }
docker compose up --build -d db api nginx
```

Abre [http://localhost:5027](http://localhost:5027). Nginx sirve esta interfaz y reenvía las llamadas a la API bajo el mismo origen. No necesitas ejecutar Python.

## Ejecutar por separado

1. Configura la cadena de PostgreSQL con User Secrets y arranca la API desde la raíz del repositorio:

   ```powershell
   dotnet user-secrets set "ConnectionStrings:HspImagenologia" "Host=localhost;Port=5437;Database=hsp_imagenologia;Username=postgres;Password=TU_CONTRASEÑA" --project TAIH_Imagenologia.Api
   dotnet run --project TAIH_Imagenologia.Api --launch-profile http --urls http://localhost:5027
   ```

2. En otra terminal, sirve el frontend en el puerto 5500:

   ```powershell
   cd TAIH_Imagenologia_Frontend
   python -m http.server 5500
   ```

   También puedes usar VS Code Live Server, configurado en ese puerto.

3. Abre [http://localhost:5500](http://localhost:5500). No abras `index.html` con doble clic: el navegador necesita un servidor para llamar a la API.

Cuando el frontend se sirve en el puerto 5500, `js/config.js` usa la API `http://localhost:5027`. En Docker y en despliegue usa el mismo origen del frontend; el despliegue debe publicar frontend y API detrás del mismo proxy HTTPS para que funcione el SSO BFF. Los botones de prueba locales no requieren el simulador de Seguridad.

## Flujos disponibles

| Flujo | Acciones y endpoints |
|---|---|
| Cola de solicitudes | Lista paginada con filtros por estado, origen y prioridad; pendientes y urgentes primero: `GET /api/solicitudes` y `GET /api/solicitudes/{folioSolicitud}`. En el detalle muestra el nombre y número de expediente del paciente y el nombre del médico si sus UUID están en las proyecciones locales. |
| Recepción y triage | Marcar `RECHAZADA` con motivo, o abrir una solicitud y programarla |
| Programación | Consultar catálogo y equipos operativos; reservar equipo y horario: `GET /api/catalogo/estudios`, `GET /api/equipos?modalidad=RX`, `POST /api/solicitudes/{folioSolicitud}/programacion` |
| Atención del estudio | Desde `PROGRAMADA`, registrar la realización directamente |
| Preparación y atención del paciente | Registrar identidad, preparación, orientación y asistencia: `PUT /api/solicitudes/{folioSolicitud}/atencion-paciente` |
| Realización | Guardar referencias `accessionNumber`, `dicomStudyInstanceUid` y `pacsStudyId`, sin enviar los archivos de imagen |
| Informe | Firmar y consultar usando los nombres de la guía: `radiologoUuid`, `hallazgos`, `impresion`, `fechaInterpretacion`. También se conservan alias compatibles con Urgencias. |
| Expediente Clínico | Desde una solicitud `INFORMADA`, enviar manualmente el informe y referencias PACS mediante el backend; el navegador nunca recibe el token de Expediente. |
| Cancelación | Cancelar solicitudes `SOLICITADA` o `PROGRAMADA`; una agenda programada se libera |
| Mantenimiento | Consultar equipos incluso fuera de servicio con `GET /api/equipos?modalidad=RX&incluirNoOperativos=true`; consultar, crear, completar o cancelar mantenimientos |

Todos los endpoints usan la misma base `/api`. Los detalles del cuerpo JSON están en [la guía de integración](../docs/Guia_Integracion_Imagenologia_Modulos.md).

## Alcance y configuración

- El frontend refleja datos persistidos en la API; `localStorage` solo conserva preferencias de interfaz como el último radiólogo/equipo seleccionado.
- Para validar JWT en pruebas con Postman o el frontend se puede usar el simulador local documentado en el README raíz. El acceso real usa SSO OIDC registrado para `IMG`. El frontend recibe una cookie HttpOnly de sesión; no recibe ni guarda el JWT. La API verifica los roles `IMG_*`; servicios externos deben presentar un token `SERVICIO` de SEG.
- Para bases existentes, ejecuta `db/migrations/003_atencion_paciente_solicitud.sql` en pgAdmin antes de usar el registro de atención al paciente. Las bases nuevas obtienen la tabla desde `db/schema.sql`.
- La API no se conecta al PACS ni muestra las imágenes; solo guarda sus identificadores DICOM/PACS. Se necesita desplegar e integrar un PACS con visor para visualizar radiografías.
- El botón de crear solicitudes de prueba se muestra solo en localhost cuando `MODO_DESARROLLO` está activo; en el despliegue debe estar desactivado. Los módulos clínicos crean solicitudes desde sus backends llamando a la API.
- Para producción, registra las URI OIDC exactas y configura `Frontend:Url`, `Api:PublicUrl`, `Seguridad:Proteccion:OrigenesPermitidos` y el proxy de HTTPS como se indica en el README raíz. No coloques secretos en el JavaScript del navegador.
- Las fechas se envían con zona `-06:00` y se presentan en `America/Mexico_City`.
