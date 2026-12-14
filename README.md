# TAIH_Imagenologia

API para gestionar solicitudes, programación y resultados de estudios de imagenología.

## Proyectos

- `TAIH_Imagenologia.Api`: endpoints HTTP y configuración de la API.
- `TAIH_Imagenologia.Application`: casos de uso y contratos de aplicación.
- `TAIH_Imagenologia.Domain`: entidades y reglas del dominio.
- `TAIH_Imagenologia.Infraestructura`: persistencia e integraciones externas.
- `TAIH_Imagenologia.Test`: pruebas automatizadas.
- `db`: scripts y documentación de base de datos.

## Arquitectura limpia

```text
TAIH_Imagenologia.Api/                 HTTP: Controllers y Contracts
TAIH_Imagenologia.Application/         Casos de uso CQRS, handlers y puertos
TAIH_Imagenologia.Domain/Entidades/    Entidades y reglas del dominio
TAIH_Imagenologia.Infraestructura/
├── Context/                           DbContext y configuraciones de EF Core
└── Repository/                        Implementaciones de los puertos de Application
```

Las dependencias apuntan hacia el núcleo: **API → Application → Domain**. Infraestructura implementa las interfaces definidas por Application y conoce Domain para persistir sus entidades. La API registra Infraestructura en el punto de composición; los controladores no usan directamente el `DbContext`.

## Ejecutar

```powershell
# Si ya clonaste el repositorio, trae la librería de protecciones compartida.
git submodule update --init --recursive

# Crea la base local en Docker (configura .env siguiendo db/README.md).
Copy-Item .env.example .env
notepad .env
docker compose up -d db

# Guarda la conexión local fuera del repositorio.
dotnet user-secrets set "ConnectionStrings:HspImagenologia" "Host=localhost;Port=5437;Database=hsp_imagenologia;Username=postgres;Password=TU_CLAVE_LOCAL" --project TAIH_Imagenologia.Api

# Inicia la API en el puerto usado por Postman.
dotnet run --project TAIH_Imagenologia.Api --launch-profile http --urls http://localhost:5027
```

La base se crea dentro de Docker y conserva sus datos en un volumen local. Cada integrante crea su propio `.env`, ignorado por Git. La cadena de conexión se guarda con .NET User Secrets, fuera del repositorio. Consulta [db/README.md](db/README.md) para pgAdmin, apagar/reiniciar y el acceso de otros módulos.

La API usa Npgsql y ofrece `GET /api/health/database` para comprobar la conexión.

## Dockerizar frontend, API y PostgreSQL

El Compose construye la API y una imagen Nginx que sirve el frontend estático y envía las rutas de API y SSO a .NET sin reescribirlas. Así el frontend y la API comparten origen; ya no hace falta ejecutar Python para probar la interfaz. El despliegue mantiene una sola réplica de API porque el almacén actual de tickets OIDC es en memoria; el volumen `imagenologia_dpkeys` conserva las llaves de las cookies entre reinicios.

```powershell
if (-not (Test-Path .env)) { Copy-Item .env.example .env }
docker compose up --build -d db api nginx
```

Abre [http://localhost:5027](http://localhost:5027). El contenedor `nginx` sirve el frontend y publica la API bajo ese mismo origen. Los accesos sintéticos por rol funcionan cuando la API está en `Development`; el simulador de Seguridad es opcional y solo se necesita para probar manualmente la validación de JWT locales.

Para integración real, configura `SEGURIDAD_URL`, activa SSO y coloca el secreto en el `.env` local o en un gestor de secretos. En producción establece `ASPNETCORE_ENVIRONMENT=Production`, configura `FRONTEND_URL` y `API_PUBLIC_URL` con el mismo origen HTTPS, y publica Nginx detrás de una entrada TLS confiable. No expongas el puerto HTTP directamente a la red.

No escales `api` a varias réplicas hasta cambiar `InMemoryOidcTicketStore` por almacenamiento compartido. Las rutas HTTP actuales se mantienen en sus controladores.

## Seguridad e integración con SEG

La API valida tokens RS256 de SEG usando Discovery/JWKS (`iss=hospital-seguridad`, `aud=hospital-api`) y aplica roles IMG. También integra `TAIH.Seguridad.SecurityLibrary` como submódulo para límites de peticiones, cabeceras, tamaño/tiempo de solicitudes, filtro de red y CORS. Las rutas clínicas requieren token; sin token responden `401`, y con token sin rol responden `403`.

La dependencia está fijada por submódulo. Después de `git pull`, ejecuta `git submodule update --init --recursive`; GitHub Actions también la descarga para compilar.

### Prueba local de token (simulador de desarrollo)

Mientras Seguridad no publique su ambiente en red, pueden probar el validador con `tools/seguridad-local.js`. El simulador emite tokens RS256 y no requiere registrar una aplicación web ni configurar `client_id` o `client_secret`. En Docker se publica solo en `127.0.0.1:5089`; no representa a SEG y nunca se debe exponer ni usar en producción.

Abre una terminal en la raíz del repositorio y déjala corriendo:

```powershell
node tools/seguridad-local.js
```

En otra terminal configura la API para usar el simulador y reinicia Imagenología:

```powershell
dotnet user-secrets set "Seguridad:AutenticacionHabilitada" "true" --project TAIH_Imagenologia.Api
dotnet user-secrets set "Seguridad:Url" "http://127.0.0.1:5089" --project TAIH_Imagenologia.Api
dotnet run --project TAIH_Imagenologia.Api --launch-profile http --urls http://localhost:5027
```

`appsettings.Development.json` permite solicitudes ficticias desde el formulario local. Esa excepción solo se aplica con `ASPNETCORE_ENVIRONMENT=Development`; en otros ambientes los módulos deben autenticarse como `SERVICIO` y el claim `modulo` debe coincidir con `moduloOrigen` (`HOS`, `QX`, `URG` o `CE`). Las consultas externas por folio solo devuelven solicitudes de ese módulo.

En Postman solicita un token local con `POST http://127.0.0.1:5089/api/auth/token-prueba?rol=IMG_PERSONAL_IMAGENOLOGIA`.

Copia `data.attributes.accessToken`. Luego envía `GET http://localhost:5027/api/catalogo/estudios` con **Authorization → Bearer Token**. Debe responder `200`; sin token debe responder `401`. La base de datos de Imagenología debe estar disponible para consultar el catálogo.

El simulador crea una llave nueva cada vez que se inicia. Si lo reinicias, reinicia también la API para que vuelva a cargar el JWKS. No compartas el token.

Como en Urgencias, la interfaz ofrece el botón SSO cuando está configurado, un campo para pegar un token JWT y accesos de prueba separados por rol durante el desarrollo local. Se retiró el acceso con el usuario y contraseña de prueba anterior. Los botones de desarrollo usan identidades sintéticas aceptadas exclusivamente cuando la API corre en `Development`; no requieren el simulador ni Seguridad. La interfaz guarda el token solo en memoria JavaScript y pide entrar de nuevo al recargar.

### Activar SSO y llamadas a Expediente

Para el sistema integrado, soliciten a SEG el registro de Imagenología como aplicación `CONFIDENCIAL` del módulo `IMG`, con acceso OIDC y tokens de servicio. En un origen HTTPS estable registren estas URI exactas:

- Retorno: `https://<origen-imagenologia>/signin-oidc`
- Cierre de sesión: `https://<origen-imagenologia>/signout-callback-oidc`
- Inicio: `https://<origen-imagenologia>/`

El frontend y la API deben publicarse bajo el mismo origen mediante un proxy inverso. La API usa cookie HttpOnly para SSO y valida claims de rol del access token firmado por SEG; el token queda del lado servidor. El almacén actual de tickets SSO es en memoria, por lo que está preparado para una instancia; antes de escalar a varias instancias hay que conectarlo a un almacén distribuido.

Configura los valores no secretos por ambiente y guarda los secretos con User Secrets durante desarrollo o en el gestor de secretos del despliegue:

```powershell
dotnet user-secrets set "Seguridad:AutenticacionHabilitada" "true" --project TAIH_Imagenologia.Api
dotnet user-secrets set "Seguridad:SsoHabilitado" "true" --project TAIH_Imagenologia.Api
dotnet user-secrets set "Seguridad:Url" "https://<host-seguridad>" --project TAIH_Imagenologia.Api
dotnet user-secrets set "Seguridad:ClientId" "<client-id-oidc>" --project TAIH_Imagenologia.Api
dotnet user-secrets set "Seguridad:ClientSecret" "<secreto-oidc>" --project TAIH_Imagenologia.Api
dotnet user-secrets set "Seguridad:Servicio:ClientId" "<client-id-servicio>" --project TAIH_Imagenologia.Api
dotnet user-secrets set "Seguridad:Servicio:ClientSecret" "<secreto-servicio>" --project TAIH_Imagenologia.Api
dotnet user-secrets set "Api:PublicUrl" "https://<origen-imagenologia>" --project TAIH_Imagenologia.Api
dotnet user-secrets set "Frontend:Url" "https://<origen-imagenologia>" --project TAIH_Imagenologia.Api
dotnet user-secrets set "Seguridad:Proteccion:OrigenesPermitidos:0" "https://<origen-imagenologia>" --project TAIH_Imagenologia.Api
dotnet user-secrets set "Expediente:BaseUrl" "https://<url-expediente>" --project TAIH_Imagenologia.Api
```

Si SEG habilita Client Credentials en el mismo cliente confidencial OIDC, se pueden omitir las dos claves `Seguridad:Servicio:*`; el proveedor reutilizará `Seguridad:ClientId` y `Seguridad:ClientSecret`. La API obtiene `POST /connect/token`, reutiliza el token hasta un minuto antes de que venza y lo envía al backend de Expediente. El antiguo `Expediente:BearerToken` solo se admite en Development para compatibilidad local. **No sustituyan los marcadores por secretos en archivos, commits, capturas o chats.**

Para una API detrás de proxy, configura `ForwardedHeaders:KnownProxies:0` con la IP del proxy para que OIDC genere los callbacks HTTPS correctos. En ambientes distintos de Development, la API exige `Seguridad:Url` y `Api:PublicUrl` HTTPS.

La autorización aplica los roles acordados `IMG_MEDICO_SOLICITANTE`, `IMG_PERSONAL_IMAGENOLOGIA` e `IMG_ADMIN`; las operaciones de gestión quedan para personal de Imagenología/admin. Los servicios de `QX`, `HOS`, `URG` y `CE` solo pueden crear solicitudes con su propio código de origen y consultar sus solicitudes. Los permisos por acción del claim `permiso` siguen pendientes de acuerdo en el contrato SEG; cuando se definan, habrá que sustituir/ampliar estas políticas de rol.

El contrato íntegro de Seguridad está versionado en el submódulo [INTEGRACION_SEGURIDAD.md](external/TAIH_Seguridad/docs/INTEGRACION_SEGURIDAD.md).

Si la base `hsp_imagenologia` ya existía antes del checklist de atención al paciente, ejecuta una vez `db/migrations/003_atencion_paciente_solicitud.sql` desde pgAdmin. En bases nuevas, la tabla ya está incluida en `db/schema.sql`.

## Interfaz web

Sigue [las instrucciones del frontend](TAIH_Imagenologia_Frontend/README.md) para ejecutar toda la aplicación desde Docker en `http://localhost:5027` o, como alternativa, iniciar el frontend y la API por separado.

## Compilar

```powershell
dotnet build TAIH_Imagenologia.sln
```

## CI/CD con GitHub Actions

Los workflows de `develop`, `staging` y `produccion` restauran, compilan y ejecutan las pruebas
en cada `push` y `pull_request`. Cuando la compilación de un `push` termina correctamente,
publican en GitHub Container Registry (GHCR) las imágenes Docker de la API y el frontend. Cada
imagen lleva una etiqueta del entorno (`develop`, `staging` o `produccion`) y otra con el commit;
`latest` se actualiza solo desde `produccion`. El `GITHUB_TOKEN` del workflow publica los paquetes,
sin agregar credenciales de registry al repositorio.

Para usar las imágenes publicadas en un servidor, inicia sesión en GHCR con una cuenta que tenga
acceso de lectura a los paquetes, conserva el `.env` del servidor y define en él, por ejemplo:

```dotenv
IMAGENOLOGIA_API_IMAGE=ghcr.io/itd-coordinacioncc/taih-imagenologia-api:produccion
IMAGENOLOGIA_FRONTEND_IMAGE=ghcr.io/itd-coordinacioncc/taih-imagenologia-frontend:produccion
```

Después ejecuta `docker compose pull api nginx` y `docker compose up -d api nginx`. Los servicios
`db`, sus volúmenes y la configuración de Seguridad se conservan en el servidor. El workflow
entrega las imágenes al registry; no actualiza por SSH un servidor remoto. Para despliegue remoto
automático se necesita configurar el servidor destino y sus credenciales de despliegue fuera del
repositorio.
