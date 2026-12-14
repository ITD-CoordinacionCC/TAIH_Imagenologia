// Cliente de la API de Imagenología. Todas las peticiones usan el formato
// { data: { type, attributes } } que espera el backend.
(function () {
  const BASE = window.APP_CONFIG.API_BASE_URL.replace(/\/$/, "");
  let accessTokenEnMemoria = null;

  class ApiError extends Error {
    constructor(status, message) {
      super(message);
      this.status = status;
    }
  }

  function mensajeError(status, data) {
    let detalle = (data && (data.error || data.title)) || "";
    if (data && data.errors) {
      detalle += " " + Object.values(data.errors).flat().join(" ");
    }
    const prefijo = {
      400: "Datos inválidos",
      404: "No encontrado",
      409: "Conflicto",
      500: "Error del servidor"
    }[status] || `Error ${status}`;
    return `${prefijo}: ${detalle.trim() || "sin detalle"}`;
  }

  async function request(method, path, body) {
    const options = {
      method,
      headers: { Accept: "application/json" },
      credentials: window.APP_CONFIG.SSO_HABILITADO ? "include" : "omit"
    };
    if (accessTokenEnMemoria) options.headers.Authorization = `Bearer ${accessTokenEnMemoria}`;
    if (body !== undefined) {
      options.headers["Content-Type"] = "application/json";
      options.body = JSON.stringify(body);
    }

    let res;
    try {
      res = await fetch(BASE + path, options);
    } catch (e) {
      throw new ApiError(0,
        `No se pudo conectar con la API (${BASE}). Verifica que esté corriendo con dotnet run.`);
    }

    const text = await res.text();
    let data = null;
    if (text) {
      try { data = JSON.parse(text); } catch { data = { error: text }; }
    }
    if (!res.ok) throw new ApiError(res.status, mensajeError(res.status, data));
    return data;
  }

  const doc = (type, attributes) => ({ data: { type, attributes } });
  const enc = encodeURIComponent;

  function loginDesarrollo(rol, nombre) {
    accessTokenEnMemoria = `img-dev:${rol}:${encodeURIComponent(nombre.trim())}`;
  }

  function usarToken(token) {
    accessTokenEnMemoria = token?.trim() || null;
  }

  window.ImgApi = {
    ApiError,
    authStatus: () => request("GET", "/auth/me"),
    loginDesarrollo,
    usarToken,
    logoutLocal: () => { accessTokenEnMemoria = null; },
    login: () => { window.location.href = BASE + "/auth/login"; },
    logout: () => { window.location.href = BASE + "/auth/logout"; },
    health: () => request("GET", "/api/health/database"),
    listarPacientes: () => request("GET", "/api/pacientes"),
    listarPersonal: () => request("GET", "/api/personal"),

    listarSolicitudes: ({ estado, moduloOrigen, prioridad, pagina = 1, tamano = 25 } = {}) => {
      const params = new URLSearchParams({ pagina: String(pagina), tamano: String(tamano) });
      if (estado) params.set("estado", estado);
      if (moduloOrigen) params.set("moduloOrigen", moduloOrigen);
      if (prioridad) params.set("prioridad", prioridad);
      return request("GET", `/api/solicitudes?${params.toString()}`);
    },
    crearSolicitud: (attrs) => request("POST", "/api/solicitudes", doc("solicitudEstudio", attrs)),
    obtenerSolicitud: (folio) => request("GET", `/api/solicitudes/${enc(folio)}`),
    cambiarEstadoSolicitud: (folio, estado, motivoRechazo = null) =>
      request("PATCH", `/api/solicitudes/${enc(folio)}/estado`,
        doc("cambioEstadoSolicitud", { estado, motivoRechazo })),
    guardarAtencionPaciente: (folio, attrs) =>
      request("PUT", `/api/solicitudes/${enc(folio)}/atencion-paciente`,
        doc("atencionPacienteSolicitud", attrs)),
    programar: (folio, equipoId, fechaHoraInicio) =>
      request("POST", `/api/solicitudes/${enc(folio)}/programacion`,
        doc("programacionSolicitud", { equipoId, fechaHoraInicio })),
    registrarRealizacion: (folio, attrs) =>
      request("POST", `/api/solicitudes/${enc(folio)}/realizacion`, doc("realizacionEstudio", attrs)),
    firmarInforme: (folio, attrs) =>
      request("POST", `/api/solicitudes/${enc(folio)}/informe`, doc("informeRadiologico", attrs)),
    enviarResultadoExpediente: (folio) =>
      request("POST", `/api/solicitudes/${enc(folio)}/envio-expediente`),
    cancelar: (folio, motivoCancelacion) =>
      request("PATCH", `/api/solicitudes/${enc(folio)}/cancelacion`,
        doc("cancelacionSolicitud", { motivoCancelacion })),

    catalogoEstudios: (modalidad) =>
      request("GET", "/api/catalogo/estudios" + (modalidad ? `?modalidad=${enc(modalidad)}` : "")),
    // La API exige el parámetro modalidad (RX, US, CT, MR).
    equipos: (modalidad, incluirNoOperativos = false) => {
      const params = new URLSearchParams({ modalidad });
      if (incluirNoOperativos) params.set("incluirNoOperativos", "true");
      return request("GET", `/api/equipos?${params.toString()}`);
    },
    modalidadesEquipo: () => request("GET", "/api/modalidades"),
    crearEquipo: (attrs) => request("POST", "/api/equipos", doc("equipo", attrs)),
    actualizarEquipo: (equipoId, attrs) => request("PUT", `/api/equipos/${enc(equipoId)}`, doc("equipo", attrs)),

    mantenimientos: (equipoId) => request("GET", `/api/equipos/${enc(equipoId)}/mantenimientos`),
    crearMantenimiento: (equipoId, attrs) =>
      request("POST", `/api/equipos/${enc(equipoId)}/mantenimientos`, doc("mantenimientoEquipo", attrs)),
    cambiarEstadoMantenimiento: (equipoId, mantenimientoId, estado) =>
      request("PATCH", `/api/equipos/${enc(equipoId)}/mantenimientos/${enc(mantenimientoId)}`,
        doc("mantenimientoEquipo", { estado }))
  };
})();
