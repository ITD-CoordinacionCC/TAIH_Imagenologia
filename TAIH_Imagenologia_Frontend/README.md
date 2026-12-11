# Frontend de Imagenología

Interfaz web sencilla (HTML + Bootstrap 5 + JavaScript, sin compilación) para que el personal de
Imagenología atienda solicitudes, programe estudios, registre referencias PACS/DICOM, firme informes y
administre mantenimientos de equipos. Consume la API `TAIH_Imagenologia.Api`; no se conecta a PostgreSQL.

## Estructura

```text
TAIH_Imagenologia_Frontend/
├── index.html        Página única con navegación por hash (#/solicitudes, #/mantenimientos)
├── css/styles.css    Estilos complementarios a Bootstrap
└── js/
    ├── config.js     URL base de la API y zona horaria
    ├── api.js        Cliente de la API (formato { data: { type, attributes } })
    └── app.js        Vistas, formularios y reglas de interfaz
```

## Cómo ejecutarlo

1. Inicia la API (en otra terminal), desde la raíz del repositorio:

   ```powershell
   dotnet run --project TAIH_Imagenologia.Api --launch-profile http --urls http://localhost:5027
   ```

2. Sirve esta carpeta en el puerto **5500** (es el origen permitido por CORS en desarrollo). Opciones:

   - **VS Code + Live Server:** clic derecho en `index.html` → *Open with Live Server*.
   - **Python:**

     ```powershell
     cd TAIH_Imagenologia_Frontend
     python -m http.server 5500
     ```

   - **Node:** `npx serve -l 5500`

3. Abre `http://localhost:5500`.

No abras `index.html` con doble clic (`file://`): el navegador bloquea las llamadas a la API.

Si la API corre en otra dirección, cambia `API_BASE_URL` en `js/config.js`. Si sirves el frontend en
otro puerto, agrégalo a la política CORS `FrontendDev` en `TAIH_Imagenologia.Api/Program.cs`.

## Casos de uso cubiertos

| Caso | Pantalla | Endpoint |
|---|---|---|
| Revisar solicitudes | Solicitudes (recientes + búsqueda por folio) | `GET /api/solicitudes/{folio}` |
| Crear solicitud de prueba | Solicitudes → Nueva solicitud | `POST /api/solicitudes` |
| Ver solicitud | Detalle | `GET /api/solicitudes/{folio}` |
| Programar estudio | Detalle → Programar | `GET /api/catalogo/estudios`, `GET /api/equipos?modalidad=`, `POST /api/solicitudes/{folio}/programacion` |
| Registrar realización | Detalle → Registrar realización | `POST /api/solicitudes/{folio}/realizacion` |
| Firmar informe | Detalle → Firmar informe | `POST /api/solicitudes/{folio}/informe` |
| Cancelar solicitud | Detalle → Cancelar | `PATCH /api/solicitudes/{folio}/cancelacion` |
| Gestionar mantenimiento | Mantenimientos | `GET`, `POST`, `PATCH /api/equipos/{id}/mantenimientos` |

## Limitaciones conocidas

- **No existe `GET /api/solicitudes`** para listar la cola. Por eso la lista de "recientes" se guarda en
  el `localStorage` del navegador con los folios creados o consultados. Cuando el backend agregue el
  listado, se puede reemplazar en `vistaSolicitudes()` de `js/app.js`.
- El detalle de la solicitud no devuelve la agenda; la programación se muestra solo si se hizo desde el
  mismo navegador.
- `GET /api/equipos` exige `?modalidad=` y solo devuelve equipos operativos; la pantalla de mantenimientos consulta cada modalidad del catálogo y junta los resultados. Un equipo que ya está en mantenimiento puede no aparecer en la lista.
- No hay autenticación ni permisos por rol: la separación de tareas es solo visual.
- Las fechas se envían en ISO 8601 con zona `-06:00` y se muestran en hora de México.
