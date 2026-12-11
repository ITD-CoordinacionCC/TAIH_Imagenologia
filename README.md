# TAIH_Imagenologia

API para gestionar solicitudes, programación y resultados de estudios de imagenología.

## Proyectos

- `TAIH_Imagenologia.Api`: endpoints HTTP y configuración de la API.
- `TAIH_Imagenologia.Application`: casos de uso y contratos de aplicación.
- `TAIH_Imagenologia.Domain`: entidades y reglas del dominio.
- `TAIH_Imagenologia.Infraestructura`: persistencia e integraciones externas.
- `TAIH_Imagenologia.Test`: pruebas automatizadas.
- `db`: scripts y documentación de base de datos.

## Ejecutar

```powershell
# Configura una vez en esta computadora; usa el puerto de PostgreSQL que muestra pgAdmin.
dotnet user-secrets set "ConnectionStrings:HspImagenologia" "Host=localhost;Port=5437;Database=hsp_imagenologia;Username=postgres;Password=TU_CONTRASEÑA" --project TAIH_Imagenologia.Api

# Inicia la API en el puerto usado por Postman.
dotnet run --project TAIH_Imagenologia.Api --launch-profile http --urls http://localhost:5027
```

La cadena se guarda localmente con .NET User Secrets, fuera del repositorio. En otra computadora, reemplaza el puerto y la contraseña por los de su servidor PostgreSQL. El código la lee mediante `builder.Configuration.GetConnectionString("HspImagenologia")`.

La API usa Npgsql y ofrece `GET /api/health/database` para comprobar la conexión.

Si la base `hsp_imagenologia` ya existía antes del checklist de atención al paciente, ejecuta una vez `db/migrations/003_atencion_paciente_solicitud.sql` desde pgAdmin. En bases nuevas, la tabla ya está incluida en `db/schema.sql`.

## Interfaz web

Sigue [las instrucciones del frontend](TAIH_Imagenologia_Frontend/README.md) para ejecutar la pantalla local en `http://localhost:5500` y conectarla a esta API.

## Compilar

```powershell
dotnet build TAIH_Imagenologia.sln
```
