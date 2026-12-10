# API de Imagenología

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
