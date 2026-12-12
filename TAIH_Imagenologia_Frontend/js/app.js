// Frontend de Imagenología: vistas, formularios y navegación por hash.
(function () {
  const API = window.ImgApi;
  const CFG = window.APP_CONFIG;
  const app = document.getElementById("app");
  let sesionActiva = false;
  let puedeGestionarEquipos = false;
  const puedeCrearSolicitudDePrueba = CFG.MODO_DESARROLLO &&
    ["localhost", "127.0.0.1"].includes(window.location.hostname);
  const botonNuevaSolicitud = puedeCrearSolicitudDePrueba
    ? '<button class="btn btn-primary" id="btnNueva"><i class="bi bi-plus-lg me-1"></i>Nueva solicitud de prueba</button>'
    : "";

  // ---------------------------------------------------------------- utilidades
  const esc = (v) => String(v ?? "").replace(/[&<>"']/g, (c) => ({
    "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;"
  }[c]));

  const spinner = '<span class="spinner-border spinner-border-sm me-1" role="status"></span>';

  function nuevoUuid() {
    if (window.crypto && crypto.randomUUID) return crypto.randomUUID();
    return "xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx".replace(/[xy]/g, (c) => {
      const r = (Math.random() * 16) | 0;
      return (c === "x" ? r : (r & 0x3) | 0x8).toString(16);
    });
  }

  function nuevoUidDicomDePrueba(uuid = nuevoUuid()) {
    const hexadecimal = uuid.replace(/-/g, "");
    return `2.25.${BigInt("0x" + hexadecimal).toString(10)}`;
  }

  // Fechas: la API responde en UTC (con Z) o sin zona; se muestran en hora de México.
  function fmtFecha(valor) {
    if (!valor) return "—";
    const conZona = /(Z|[+-]\d{2}:\d{2})$/.test(valor);
    const fecha = new Date(valor);
    if (isNaN(fecha)) return esc(valor);
    return fecha.toLocaleString("es-MX", {
      timeZone: conZona ? CFG.ZONA_HORARIA : undefined,
      dateStyle: "medium",
      timeStyle: "short"
    });
  }

  // Convierte el valor de un <input type="datetime-local"> a ISO 8601 con zona de México.
  function aIsoMexico(valorLocal) {
    if (!valorLocal) return null;
    const conSegundos = valorLocal.length === 16 ? valorLocal + ":00" : valorLocal;
    return conSegundos + CFG.OFFSET_HORARIO;
  }

  function ahoraLocalInput() {
    const d = new Date();
    d.setMinutes(d.getMinutes() - d.getTimezoneOffset());
    return d.toISOString().slice(0, 16);
  }

  function alerta(tipo, mensaje, icono) {
    const iconos = { danger: "exclamation-octagon", warning: "exclamation-triangle", success: "check-circle", info: "info-circle" };
    return `<div class="alert alert-${tipo} d-flex align-items-start gap-2 mb-3" role="alert">
      <i class="bi bi-${icono || iconos[tipo] || "info-circle"} mt-1"></i><div>${esc(mensaje)}</div></div>`;
  }

  function toast(mensaje, tipo = "success") {
    const cont = document.getElementById("toasts");
    const el = document.createElement("div");
    el.className = `toast align-items-center text-bg-${tipo} border-0`;
    el.setAttribute("role", "status");
    el.innerHTML = `<div class="d-flex"><div class="toast-body">${esc(mensaje)}</div>
      <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast" aria-label="Cerrar"></button></div>`;
    cont.appendChild(el);
    const t = new bootstrap.Toast(el, { delay: 3500 });
    el.addEventListener("hidden.bs.toast", () => el.remove());
    t.show();
  }

  const ESTADOS_SOLICITUD = {
    SOLICITADA: { clase: "text-bg-info", texto: "Solicitada", icono: "inbox" },
    PROGRAMADA: { clase: "text-bg-primary", texto: "Programada", icono: "calendar-check" },
    REALIZADA: { clase: "text-bg-warning", texto: "Realizada", icono: "camera" },
    INFORMADA: { clase: "text-bg-success", texto: "Informada", icono: "file-earmark-check" },
    CANCELADA: { clase: "text-bg-danger", texto: "Cancelada", icono: "x-circle" },
    RECHAZADA: { clase: "text-bg-dark", texto: "Rechazada", icono: "slash-circle" }
  };

  const ESTADOS_MANT = {
    programado: "text-bg-primary",
    en_proceso: "text-bg-warning",
    completado: "text-bg-success",
    cancelado: "text-bg-secondary"
  };

  const badgeEstado = (estado) => {
    const e = ESTADOS_SOLICITUD[estado] || { clase: "text-bg-secondary", texto: estado || "—", icono: "question" };
    return `<span class="badge ${e.clase}"><i class="bi bi-${e.icono} me-1"></i>${esc(e.texto)}</span>`;
  };

  const badgePrioridad = (prioridad) => {
    const config = {
      CRITICA: ["text-bg-danger", "Crítica"],
      URGENTE: ["text-bg-warning", "Urgente"],
      NORMAL: ["text-bg-secondary", "Normal"]
    }[prioridad] || ["text-bg-secondary", prioridad || "—"];
    return `<span class="badge ${config[0]}">${esc(config[1])}</span>`;
  };

  const MODULOS = { URG: "Urgencias", HOS: "Piso Hospitalario", PISO: "Piso Hospitalario", QX: "Quirófano", CE: "Consulta Externa" };

  // ------------------------------------------------- preferencias del navegador
  // Solo se guardan preferencias de uso; las solicitudes y sus estados vienen de la API.
  const store = {
    leer(clave, def) {
      try { return JSON.parse(localStorage.getItem(clave)) ?? def; } catch { return def; }
    },
    guardar(clave, valor) {
      try { localStorage.setItem(clave, JSON.stringify(valor)); } catch { /* sin almacenamiento */ }
    }
  };

  // ------------------------------------------------------------------- modal
  function abrirModal({ titulo, cuerpo, textoBoton, claseBoton = "btn-primary", tamano = "", alGuardar, alAbrir }) {
    const el = document.getElementById("appModal");
    el.querySelector(".modal-dialog").className = `modal-dialog modal-dialog-centered modal-dialog-scrollable ${tamano}`;
    el.querySelector(".modal-title").textContent = titulo;
    el.querySelector(".modal-body").innerHTML = `<div class="modal-alert"></div>${cuerpo}`;
    const boton = el.querySelector(".btn-submit");
    boton.className = `btn btn-submit ${claseBoton}`;
    boton.textContent = textoBoton;
    boton.disabled = false;

    const modal = bootstrap.Modal.getOrCreateInstance(el);
    boton.onclick = async () => {
      const form = el.querySelector("form");
      if (form && !form.reportValidity()) return;
      const original = boton.innerHTML;
      boton.disabled = true;
      boton.innerHTML = spinner + "Guardando…";
      el.querySelector(".modal-alert").innerHTML = "";
      try {
        await alGuardar(el);
        modal.hide();
      } catch (e) {
        el.querySelector(".modal-alert").innerHTML = alerta("danger", e.message);
      } finally {
        boton.disabled = false;
        boton.innerHTML = original;
      }
    };
    const form = el.querySelector("form");
    if (form) form.onsubmit = (ev) => { ev.preventDefault(); boton.click(); };
    modal.show();
    if (alAbrir) alAbrir(el);
    return el;
  }

  // ---------------------------------------------------------- estado de la API
  async function verificarApi() {
    const badge = document.getElementById("apiStatus");
    try {
      const r = await API.health();
      const conectada = r && r.estado === "conectada";
      badge.className = `badge rounded-pill ${conectada ? "text-bg-success" : "text-bg-warning"}`;
      badge.innerHTML = `<i class="bi bi-${conectada ? "database-check" : "database-exclamation"} me-1"></i>` +
        (conectada ? "API y base conectadas" : "API sin base de datos");
    } catch (e) {
      if (e.status === 401) {
        badge.className = "badge rounded-pill text-bg-warning";
        badge.innerHTML = '<i class="bi bi-person-lock me-1"></i>Inicia sesión para usar la API';
        return;
      }
      badge.className = "badge rounded-pill text-bg-danger";
      badge.innerHTML = '<i class="bi bi-plug me-1"></i>API no disponible';
      badge.title = e.message;
    }
  }

  async function actualizarSesion() {
    const tokenLocal = CFG.TOKEN_LOCAL_HABILITADO && CFG.MODO_DESARROLLO &&
      ["localhost", "127.0.0.1"].includes(window.location.hostname);
    const loginScreen = document.getElementById("loginScreen");
    const appShell = document.getElementById("appShell");
    const tokenPanel = document.getElementById("tokenLoginPanel");
    const devPanel = document.getElementById("devLoginPanel");
    const ssoPanel = document.getElementById("ssoLoginPanel");
    const loginStatus = document.getElementById("loginStatus");
    const logout = document.getElementById("btnLogout");
    const usuario = document.getElementById("usuarioSesion");

    tokenPanel.classList.toggle("d-none", CFG.SSO_HABILITADO && !CFG.MODO_DESARROLLO);
    devPanel.classList.toggle("d-none", !tokenLocal);
    ssoPanel.classList.toggle("d-none", !CFG.SSO_HABILITADO);
    document.getElementById("btnSsoLogin").onclick = API.login;

    if (!CFG.SSO_HABILITADO && !tokenLocal) {
      sesionActiva = true;
      loginScreen.classList.add("d-none");
      appShell.classList.remove("d-none");
      return true;
    }

    try {
      const sesion = await API.authStatus();
      if (!sesion?.autenticado) throw new API.ApiError(401, "Inicia sesión para continuar.");
      puedeGestionarEquipos = (sesion.roles || []).some((rol) =>
        rol === "IMG_ADMIN" || rol === "IMG_PERSONAL_IMAGENOLOGIA");
      usuario.textContent = sesion.usuario || "Sesión activa";
      usuario.classList.remove("d-none");
      logout.classList.remove("d-none");
      logout.onclick = tokenLocal && !CFG.SSO_HABILITADO
        ? () => { API.logoutLocal(); window.location.reload(); }
        : API.logout;
      loginStatus.classList.add("d-none");
      loginScreen.classList.add("d-none");
      appShell.classList.remove("d-none");
      sesionActiva = true;
      return true;
    } catch (error) {
      sesionActiva = false;
      puedeGestionarEquipos = false;
      appShell.classList.add("d-none");
      loginScreen.classList.remove("d-none");
      usuario.classList.add("d-none");
      logout.classList.add("d-none");
      if (error.status !== 401) {
        loginStatus.textContent = CFG.SSO_HABILITADO
          ? `No se pudo verificar tu sesión. ${error.message}`
          : `No se pudo contactar la API local. ${error.message}`;
        loginStatus.classList.remove("d-none");
      } else {
        loginStatus.classList.add("d-none");
      }
      return false;
    }
  }

  function configurarLoginLocal() {
    if (!(CFG.TOKEN_LOCAL_HABILITADO && CFG.MODO_DESARROLLO &&
      ["localhost", "127.0.0.1"].includes(window.location.hostname))) return;

    const tokenForm = document.getElementById("tokenLoginForm");
    const error = document.getElementById("loginError");
    const conectar = async (boton, iniciar) => {
      error.classList.add("d-none");
      boton.disabled = true;
      try {
        await iniciar();
        if (!await actualizarSesion()) throw new Error("El token no es válido o no tiene acceso al módulo de Imagenología.");
        tokenForm.reset();
        await verificarApi();
        router();
      } catch (e) {
        API.logoutLocal();
        error.textContent = e.message;
        error.classList.remove("d-none");
      } finally {
        boton.disabled = false;
      }
    };

    tokenForm.addEventListener("submit", (event) => {
      event.preventDefault();
      conectar(tokenForm.querySelector('button[type="submit"]'), () =>
        API.usarToken(document.getElementById("loginToken").value));
    });

    document.querySelectorAll("[data-dev-role]").forEach((boton) => {
      boton.addEventListener("click", () => conectar(boton, () => API.loginDesarrollo(boton.dataset.devRole)));
    });
  }

  // ------------------------------------------------------------------ router
  function marcarNav(vista) {
    document.querySelectorAll("[data-nav]").forEach((a) => {
      const activo = a.dataset.nav === vista || (vista === "solicitud" && a.dataset.nav === "solicitudes");
      a.classList.toggle("active", activo);
      if (activo) a.setAttribute("aria-current", "page"); else a.removeAttribute("aria-current");
    });
  }

  function router() {
    if (!sesionActiva) return;
    const partes = (location.hash || "#/solicitudes").replace(/^#\/?/, "").split("/");
    const vista = partes[0] || "solicitudes";
    marcarNav(vista);
    if (vista === "solicitud" && partes[1]) return vistaDetalle(decodeURIComponent(partes[1]));
    if (vista === "mantenimientos") return vistaMantenimientos();
    return vistaSolicitudes();
  }

  // ------------------------------------------------------- vista: solicitudes
  let paginaSolicitudes = 1;
  let filtroEstadoSolicitudes = "";
  let filtroModuloSolicitudes = "";
  let filtroPrioridadSolicitudes = "";

  async function vistaSolicitudes(pagina = paginaSolicitudes) {
    paginaSolicitudes = pagina;
    app.innerHTML = `<div class="text-center py-5 text-muted">${spinner} Cargando solicitudes…</div>`;
    let respuesta;
    try {
      respuesta = await API.listarSolicitudes({
        estado: filtroEstadoSolicitudes,
        moduloOrigen: filtroModuloSolicitudes,
        prioridad: filtroPrioridadSolicitudes,
        pagina,
        tamano: 25
      });
    } catch (e) {
      app.innerHTML = `
        <div class="d-flex justify-content-between align-items-start gap-3 mb-4">
          <div><h1 class="h3 mb-1">Solicitudes de estudio</h1><p class="text-muted">Cola de solicitudes de Imagenología</p></div>
          ${botonNuevaSolicitud}
        </div>${alerta("danger", e.message)}
        <button class="btn btn-outline-primary" id="btnReintentar"><i class="bi bi-arrow-clockwise me-1"></i>Reintentar</button>`;
      const btnNueva = document.getElementById("btnNueva");
      if (btnNueva) btnNueva.onclick = abrirNuevaSolicitud;
      document.getElementById("btnReintentar").onclick = () => vistaSolicitudes(pagina);
      return;
    }

    const items = respuesta.data || [];
    const meta = respuesta.meta || { pagina, tamano: 25, total: items.length, totalPaginas: 1 };
    const filas = items.length ? items.map((item) => {
      const s = item.attributes;
      return `<tr>
        <td><a href="#/solicitud/${encodeURIComponent(s.folioSolicitud)}" class="fw-semibold text-decoration-none">${esc(s.folioSolicitud)}</a></td>
        <td>${esc(s.moduloOrigen)}</td>
        <td>${esc(s.estudio)}</td>
        <td>${badgePrioridad(s.prioridad)}</td>
        <td>${badgeEstado(s.estado)}</td>
        <td class="text-muted small">${fmtFecha(s.fechaActualizacion)}</td>
        <td class="text-end"><a class="btn btn-sm btn-outline-primary" href="#/solicitud/${encodeURIComponent(s.folioSolicitud)}"><i class="bi bi-eye"></i> Ver</a></td>
      </tr>`;
    }).join("") : `<tr><td colspan="7"><div class="empty-state"><i class="bi bi-inbox"></i>No hay solicitudes para estos filtros.</div></td></tr>`;

    app.innerHTML = `
      <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-4">
        <div><h1 class="h3 mb-1">Solicitudes de estudio</h1><p class="text-muted mb-0">${esc(meta.total)} solicitudes recibidas · pendientes urgentes primero</p></div>
        ${botonNuevaSolicitud}
      </div>
      <div class="card mb-4"><div class="card-body">
        <div class="row g-3 align-items-end">
          <div class="col-lg-3 col-md-6"><label class="form-label" for="filtroEstado">Estado</label>
            <select id="filtroEstado" class="form-select">
              <option value="">Todos</option>
              <option>SOLICITADA</option><option>PROGRAMADA</option>
              <option>REALIZADA</option><option>INFORMADA</option><option>CANCELADA</option><option>RECHAZADA</option>
            </select>
          </div>
          <div class="col-lg-3 col-md-6"><label class="form-label" for="filtroModulo">Módulo de origen</label>
            <select id="filtroModulo" class="form-select">
              <option value="">Todos</option><option value="URG">Urgencias</option><option value="HOS">Piso Hospitalario</option>
              <option value="QX">Quirófano</option><option value="CE">Consulta Externa</option>
            </select>
          </div>
          <div class="col-lg-3 col-md-6"><label class="form-label" for="filtroPrioridad">Prioridad</label>
            <select id="filtroPrioridad" class="form-select"><option value="">Todas</option><option value="CRITICA">Crítica</option><option value="URGENTE">Urgente</option><option value="NORMAL">Normal</option></select>
          </div>
          <div class="col-lg-3 col-md-6 d-grid"><button class="btn btn-outline-primary" id="btnFiltrar"><i class="bi bi-funnel me-1"></i>Aplicar filtros</button></div>
          <form id="formBuscar" class="col-12 row g-2 align-items-end">
            <div class="col-md-8"><label for="folioBuscar" class="form-label">Buscar un folio específico</label>
              <input id="folioBuscar" class="form-control" placeholder="IMG-2026-000001" required></div>
            <div class="col-md-4 d-grid"><button class="btn btn-outline-secondary"><i class="bi bi-search me-1"></i>Abrir folio</button></div>
          </form>
        </div>
      </div></div>
      <div class="card">
        <div class="table-responsive"><table class="table table-hover mb-0">
          <thead class="table-light"><tr><th>Folio</th><th>Origen</th><th>Estudio</th><th>Prioridad</th><th>Estado</th><th>Actualizada</th><th></th></tr></thead>
          <tbody>${filas}</tbody>
        </table></div>
        <div class="card-footer d-flex justify-content-between align-items-center">
          <span class="small text-muted">Página ${esc(meta.pagina)} de ${esc(meta.totalPaginas)}</span>
          <div class="btn-group"><button class="btn btn-sm btn-outline-secondary" id="btnAnterior" ${pagina <= 1 ? "disabled" : ""}>Anterior</button>
            <button class="btn btn-sm btn-outline-secondary" id="btnSiguiente" ${pagina >= meta.totalPaginas ? "disabled" : ""}>Siguiente</button></div>
        </div>
      </div>`;

    document.getElementById("filtroEstado").value = filtroEstadoSolicitudes;
    document.getElementById("filtroModulo").value = filtroModuloSolicitudes;
    document.getElementById("filtroPrioridad").value = filtroPrioridadSolicitudes;
    const btnNueva = document.getElementById("btnNueva");
    if (btnNueva) btnNueva.onclick = abrirNuevaSolicitud;
    document.getElementById("btnFiltrar").onclick = () => {
      filtroEstadoSolicitudes = document.getElementById("filtroEstado").value;
      filtroModuloSolicitudes = document.getElementById("filtroModulo").value;
      filtroPrioridadSolicitudes = document.getElementById("filtroPrioridad").value;
      vistaSolicitudes(1);
    };
    document.getElementById("btnAnterior").onclick = () => vistaSolicitudes(pagina - 1);
    document.getElementById("btnSiguiente").onclick = () => vistaSolicitudes(pagina + 1);
    document.getElementById("formBuscar").onsubmit = (ev) => {
      ev.preventDefault();
      const folio = document.getElementById("folioBuscar").value.trim().toUpperCase();
      if (folio) location.hash = `#/solicitud/${encodeURIComponent(folio)}`;
    };
  }

  async function abrirNuevaSolicitud() {
    const opcionesModulo = Object.entries(MODULOS)
      .map(([k, v]) => `<option value="${k}">${esc(v)} (${k})</option>`).join("");
    abrirModal({
      titulo: "Nueva solicitud de prueba",
      textoBoton: "Crear solicitud",
      tamano: "modal-lg",
      cuerpo: `
        <p class="text-muted small">En producción las solicitudes las envían Urgencias, Piso, Quirófano o Consulta Externa.
          Este formulario sirve para generar solicitudes de prueba.</p>
        <form class="row g-3">
          <div class="col-md-6">
            <label class="form-label" for="fModulo">Módulo de origen</label>
            <select id="fModulo" class="form-select" required>${opcionesModulo}</select>
          </div>
          <div class="col-md-6">
            <label class="form-label" for="fFolioRef">Folio de referencia del módulo</label>
            <input id="fFolioRef" class="form-control" placeholder="URG-2026-000123" maxlength="40">
          </div>
          <div class="col-md-6">
            <label class="form-label" for="fEstudio">Estudio</label>
            <select id="fEstudio" class="form-select" required><option value="">Cargando catálogo…</option></select>
          </div>
          <div class="col-md-6">
            <label class="form-label" for="fPrioridad">Prioridad</label>
            <select id="fPrioridad" class="form-select" required>
              <option value="NORMAL">Normal</option><option value="URGENTE">Urgente</option><option value="CRITICA">Crítica</option>
            </select>
          </div>
          <div class="col-md-6">
            <label class="form-label" for="fPaciente">Paciente de prueba</label>
            <select id="fPaciente" class="form-select" required><option value="">Cargando pacientes…</option></select>
          </div>
          <div class="col-md-6">
            <label class="form-label" for="fMedico">Médico solicitante de prueba</label>
            <select id="fMedico" class="form-select" required><option value="">Cargando personal…</option></select>
          </div>
          <div class="col-12">
            <label class="form-label" for="fIndicaciones">Indicaciones clínicas</label>
            <textarea id="fIndicaciones" class="form-control" rows="2" placeholder="Motivo del estudio, datos relevantes…"></textarea>
          </div>
        </form>`,
      alAbrir: async (el) => {
        const select = el.querySelector("#fEstudio");
        const pacienteSelect = el.querySelector("#fPaciente");
        const medicoSelect = el.querySelector("#fMedico");
        try {
          const [catalogo, pacientes, personal] = await Promise.all([
            API.catalogoEstudios(), API.listarPacientes(), API.listarPersonal()
          ]);
          select.innerHTML = '<option value="">Selecciona un estudio…</option>' + (catalogo.data || []).map((e) =>
            `<option value="${esc(e.attributes.codigo)}">${esc(e.attributes.nombre)} (${esc(e.attributes.modalidad)})</option>`).join("");
          pacienteSelect.innerHTML = '<option value="">Selecciona un paciente…</option>' + (pacientes.data || []).map((item) =>
            `<option value="${esc(item.attributes.pacienteUuid)}">${esc(item.attributes.nombreCompleto)} · ${esc(item.attributes.numeroExpediente)}</option>`).join("");
          if (!pacientes.data?.length)
            pacienteSelect.innerHTML = '<option value="">No hay pacientes de prueba registrados</option>';
          medicoSelect.innerHTML = '<option value="">Selecciona un médico…</option>' + (personal.data || []).map((item) =>
            `<option value="${esc(item.attributes.personalUuid)}">${esc(item.attributes.nombreCompleto)}</option>`).join("");
          if (!personal.data?.length)
            medicoSelect.innerHTML = '<option value="">No hay personal de prueba registrado</option>';
        } catch (e) {
          select.innerHTML = '<option value="">No se pudo cargar el catálogo</option>';
          pacienteSelect.innerHTML = '<option value="">No se pudieron cargar los pacientes</option>';
          medicoSelect.innerHTML = '<option value="">No se pudo cargar el personal</option>';
          el.querySelector(".modal-alert").innerHTML = alerta("danger", e.message);
        }
      },
      alGuardar: async (el) => {
        const v = (id) => el.querySelector("#" + id).value.trim();
        const r = await API.crearSolicitud({
          moduloOrigen: v("fModulo"),
          claveOrigen: nuevoUuid(),
          folioReferencia: v("fFolioRef") || null,
          pacienteUuid: v("fPaciente"),
          estudio: v("fEstudio"),
          prioridad: v("fPrioridad"),
          medicoSolicitanteUuid: v("fMedico"),
          indicaciones: v("fIndicaciones") || null
        });
        const a = r.data.attributes;
        toast(`Solicitud ${a.folioSolicitud} creada.`);
        location.hash = `#/solicitud/${encodeURIComponent(a.folioSolicitud)}`;
      }
    });
  }

  // ------------------------------------------------------------ vista: detalle
  async function vistaDetalle(folio) {
    app.innerHTML = `<div class="text-center py-5 text-muted">${spinner} Cargando ${esc(folio)}…</div>`;
    let sol;
    try {
      const r = await API.obtenerSolicitud(folio);
      sol = r.data.attributes;
    } catch (e) {
      app.innerHTML = `
        <a href="#/solicitudes" class="btn btn-link px-0 mb-3"><i class="bi bi-arrow-left"></i> Volver</a>
        ${alerta(e.status === 404 ? "warning" : "danger",
          e.status === 404 ? `No se encontró la solicitud ${folio}.` : e.message)}
        ${e.status === 404 ? `<a class="btn btn-outline-secondary" href="#/solicitudes">Volver a solicitudes</a>` : ""}`;
      return;
    }

    const prog = sol.programacion;

    const pasos = ["SOLICITADA", "PROGRAMADA", "REALIZADA", "INFORMADA"];
    const idx = pasos.indexOf(sol.estado);
    const stepper = pasos.map((p, i) => {
      const clase = idx === -1 ? "" : i < idx ? "done" : i === idx ? (p === "INFORMADA" ? "done" : "current") : "";
      return `<div class="step ${clase}"><span class="dot"><i class="bi bi-${ESTADOS_SOLICITUD[p].icono}"></i></span>
        <span class="label">${ESTADOS_SOLICITUD[p].texto}</span></div>`;
    }).join("");

    const acciones = [];
    if (sol.estado === "SOLICITADA") acciones.push(`<button class="btn btn-primary" data-accion="programar"><i class="bi bi-calendar-plus me-1"></i>Programar estudio</button>`);
    if (sol.estado === "PROGRAMADA") acciones.push(`<button class="btn btn-warning" data-accion="realizar"><i class="bi bi-camera me-1"></i>Registrar realización</button>`);
    if (sol.estado === "PROGRAMADA") acciones.push(`<button class="btn btn-outline-primary" data-accion="atencion"><i class="bi bi-person-check me-1"></i>Atención al paciente</button>`);
    if (sol.estado === "REALIZADA") acciones.push(`<button class="btn btn-success" data-accion="informe"><i class="bi bi-pen me-1"></i>Firmar informe</button>`);
    if (sol.estado === "INFORMADA") acciones.push(`<button class="btn btn-outline-primary" data-accion="enviarExpediente"><i class="bi bi-send me-1"></i>Enviar resultado a Expediente</button>`);
    if (sol.estado === "SOLICITADA") acciones.push(`<button class="btn btn-outline-warning" data-accion="rechazar"><i class="bi bi-slash-circle me-1"></i>Rechazar</button>`);
    if (sol.estado === "SOLICITADA" || sol.estado === "PROGRAMADA") acciones.push(`<button class="btn btn-outline-danger" data-accion="cancelar"><i class="bi bi-x-circle me-1"></i>Cancelar solicitud</button>`);

    const tarjetaProg = prog ? `
      <dl class="row dl-compact mb-0">
        <dt class="col-sm-4">Equipo</dt><dd class="col-sm-8">${esc(prog.equipo)} <span class="text-muted">(ID ${esc(prog.equipoId)})</span></dd>
        <dt class="col-sm-4">Sala</dt><dd class="col-sm-8">${esc(prog.sala || "—")}</dd>
        <dt class="col-sm-4">Estado de agenda</dt><dd class="col-sm-8">${esc(prog.estado)}</dd>
        <dt class="col-sm-4">Inicio</dt><dd class="col-sm-8">${fmtFecha(prog.inicio)}</dd>
        <dt class="col-sm-4">Fin</dt><dd class="col-sm-8">${fmtFecha(prog.fin)}</dd>
      </dl>
      <p class="text-muted small mb-0 mt-2"><i class="bi bi-info-circle"></i> Programación consultada desde la API.</p>`
      : `<p class="text-muted mb-0">${sol.estado === "SOLICITADA" ? "Aún no se ha programado." : "No hay información de agenda disponible."}</p>`;

    const atencion = sol.atencionPaciente;
    const tarjetaAtencion = atencion ? `
      <div class="row g-2">
        <div class="col-sm-6">Identidad: ${atencion.identidadVerificada ? '<span class="text-success">Verificada</span>' : '<span class="text-muted">Pendiente</span>'}</div>
        <div class="col-sm-6">Preparación: ${atencion.preparacionConfirmada ? '<span class="text-success">Confirmada</span>' : '<span class="text-muted">Pendiente</span>'}</div>
        <div class="col-sm-6">Orientación: ${atencion.explicacionProporcionada ? '<span class="text-success">Proporcionada</span>' : '<span class="text-muted">Pendiente</span>'}</div>
        <div class="col-sm-6">Asistencia: ${atencion.asistenciaRequerida ? (atencion.asistenciaProporcionada ? '<span class="text-success">Proporcionada</span>' : '<span class="text-warning">Requerida</span>') : 'No requerida'}</div>
        <div class="col-12 mt-2"><span class="text-muted">Observaciones:</span> ${esc(atencion.observaciones || '—')}</div>
        <div class="col-12 small text-muted">Responsable: ${esc(atencion.responsableId || '—')} · ${fmtFecha(atencion.actualizadaEn)}</div>
      </div>` : `<p class="text-muted mb-0">Aún no hay preparación u orientación registrada.</p>`;

    const real = sol.realizacion;
    const tarjetaReal = real ? `
      <dl class="row dl-compact mb-0">
        <dt class="col-sm-4">Accession number</dt><dd class="col-sm-8 mono">${esc(real.accessionNumber)}</dd>
        <dt class="col-sm-4">Study Instance UID</dt><dd class="col-sm-8 mono">${esc(real.dicomStudyInstanceUid)}</dd>
        <dt class="col-sm-4">ID en PACS</dt><dd class="col-sm-8 mono">${esc(real.pacsStudyId)}</dd>
        <dt class="col-sm-4">Realizado</dt><dd class="col-sm-8">${fmtFecha(real.realizadoEn)}</dd>
      </dl>` : `<p class="text-muted mb-0">Sin realización registrada.</p>`;

    const inf = sol.informe;
    const tarjetaInf = inf ? `
      <div class="mb-2">${inf.firmado ? '<span class="badge text-bg-success"><i class="bi bi-patch-check me-1"></i>Firmado</span>' : '<span class="badge text-bg-secondary">Sin firma</span>'}</div>
      <h6 class="text-muted mb-1">Hallazgos</h6><p style="white-space:pre-wrap">${esc(inf.hallazgos ?? inf.texto)}</p>
      <h6 class="text-muted mb-1">Impresión diagnóstica</h6><p style="white-space:pre-wrap">${esc(inf.impresion ?? inf.conclusion)}</p>
      <dl class="row dl-compact mb-0">
        <dt class="col-sm-4">Radiólogo (UUID)</dt><dd class="col-sm-8 mono">${esc(inf.radiologoUuid ?? inf.personalUuid)}</dd>
        <dt class="col-sm-4">Fecha de interpretación</dt><dd class="col-sm-8">${fmtFecha(inf.fechaInterpretacion ?? inf.fechaInforme)}</dd>
      </dl>` : `<p class="text-muted mb-0">Sin informe.</p>`;

    app.innerHTML = `
      <a href="#/solicitudes" class="btn btn-link px-0 mb-2"><i class="bi bi-arrow-left"></i> Solicitudes</a>
      <div class="d-flex flex-wrap justify-content-between align-items-start gap-3 mb-4">
        <div>
          <h1 class="h3 mb-1">${esc(sol.folioSolicitud)} ${badgeEstado(sol.estado)}</h1>
          <p class="text-muted mb-0">Estudio: <strong>${esc(sol.estudio)}</strong> · Actualizado ${fmtFecha(sol.fechaActualizacion)}</p>
        </div>
        <div class="d-flex flex-wrap gap-2">${acciones.join("")}
          <button class="btn btn-outline-secondary" id="btnRecargar" title="Actualizar"><i class="bi bi-arrow-clockwise"></i></button>
        </div>
      </div>

      ${sol.estado === "CANCELADA" ? alerta("danger", `Solicitud cancelada. Motivo: ${sol.motivoCancelacion || "—"}`) : ""}
      ${sol.estado === "RECHAZADA" ? alerta("warning", `Solicitud rechazada. Motivo: ${sol.motivoRechazo || "—"}`) : ""}

      <div class="card mb-4"><div class="card-header"><i class="bi bi-person-vcard me-1"></i>Datos recibidos del módulo solicitante</div><div class="card-body">
        <dl class="row dl-compact mb-0">
          <dt class="col-sm-3">Módulo</dt><dd class="col-sm-9">${esc(MODULOS[sol.moduloOrigen] || sol.moduloOrigen)}</dd>
          <dt class="col-sm-3">Folio de referencia</dt><dd class="col-sm-9">${esc(sol.folioReferencia || "—")}</dd>
          <dt class="col-sm-3">Paciente</dt><dd class="col-sm-9">${sol.paciente ? esc(sol.paciente.nombreCompleto) : '<span class="text-muted">Paciente no sincronizado en esta base</span>'}</dd>
          ${sol.paciente ? `<dt class="col-sm-3">Número de expediente</dt><dd class="col-sm-9">${esc(sol.paciente.numeroExpediente)}</dd>` : ""}
          <dt class="col-sm-3">Médico solicitante</dt><dd class="col-sm-9">${sol.medicoSolicitante ? esc(sol.medicoSolicitante.nombreCompleto) : '<span class="text-muted">Médico no sincronizado en esta base</span>'}</dd>
          <dt class="col-sm-3">Prioridad</dt><dd class="col-sm-9">${esc(sol.prioridad || "—")}</dd>
          <dt class="col-sm-3">Indicaciones</dt><dd class="col-sm-9" style="white-space:pre-wrap">${esc(sol.indicaciones || "—")}</dd>
        </dl>
      </div></div>

      <div class="card mb-4"><div class="card-body"><div class="stepper">${stepper}</div></div></div>

      <div class="row g-4">
        <div class="col-lg-6">
          <div class="card h-100">
            <div class="card-header"><i class="bi bi-calendar3 me-1"></i>Programación</div>
            <div class="card-body">${tarjetaProg}</div>
          </div>
        </div>
        <div class="col-lg-6">
          <div class="card h-100">
            <div class="card-header"><i class="bi bi-person-heart me-1"></i>Preparación y atención del paciente</div>
            <div class="card-body">${tarjetaAtencion}<p class="small text-muted mt-2 mb-0">Registro operativo; sigue las indicaciones clínicas del estudio.</p></div>
          </div>
        </div>
        <div class="col-lg-6">
          <div class="card h-100">
            <div class="card-header"><i class="bi bi-camera me-1"></i>Realización (referencias PACS/DICOM)</div>
            <div class="card-body">${tarjetaReal}</div>
          </div>
        </div>
        <div class="col-12">
          <div class="card">
            <div class="card-header"><i class="bi bi-file-earmark-medical me-1"></i>Informe radiológico</div>
            <div class="card-body">${tarjetaInf}</div>
          </div>
        </div>
        <div class="col-12">
          <div class="card"><div class="card-body small text-muted">
            ID interno: <span class="mono">${esc(sol.solicitudId)}</span>
          </div></div>
        </div>
      </div>`;

    document.getElementById("btnRecargar").onclick = () => vistaDetalle(sol.folioSolicitud);
    const handlers = {
      programar: abrirProgramar,
      realizar: abrirRealizacion,
      atencion: abrirAtencionPaciente,
      informe: abrirInforme,
      enviarExpediente: enviarResultadoExpediente,
      cancelar: abrirCancelar,
      rechazar: abrirRechazar
    };
    app.querySelectorAll("[data-accion]").forEach((b) => { b.onclick = () => handlers[b.dataset.accion](sol); });
  }

  async function enviarResultadoExpediente(sol) {
    try {
      const result = await API.enviarResultadoExpediente(sol.folioSolicitud);
      const nota = result.reutilizado ? " (registro ya existente; no se duplicó)" : "";
      toast(`Resultado enviado a Expediente: ${result.folioDocumento}${nota}.`);
      vistaDetalle(sol.folioSolicitud);
    } catch (error) {
      toast(error.message || "No se pudo enviar el resultado a Expediente.", "danger");
    }
  }

  // ------------------------------------------------------------ acciones
  function abrirAtencionPaciente(sol) {
    const a = sol.atencionPaciente || {};
    const checked = (value) => value ? "checked" : "";
    abrirModal({
      titulo: `Preparación y atención · ${sol.folioSolicitud}`,
      textoBoton: "Guardar registro",
      claseBoton: "btn-primary",
      cuerpo: `
        <p class="small text-muted">Registra la verificación y asistencia realizadas. Este checklist no sustituye las indicaciones clínicas específicas.</p>
        <form class="row g-3">
          <div class="col-md-6 form-check ms-2"><input id="apIdentidad" class="form-check-input" type="checkbox" ${checked(a.identidadVerificada)}><label class="form-check-label" for="apIdentidad">Identidad del paciente verificada</label></div>
          <div class="col-md-6 form-check ms-2"><input id="apPreparacion" class="form-check-input" type="checkbox" ${checked(a.preparacionConfirmada)}><label class="form-check-label" for="apPreparacion">Preparación indicada confirmada</label></div>
          <div class="col-md-6 form-check ms-2"><input id="apExplicacion" class="form-check-input" type="checkbox" ${checked(a.explicacionProporcionada)}><label class="form-check-label" for="apExplicacion">Procedimiento explicado al paciente</label></div>
          <div class="col-md-6 form-check ms-2"><input id="apAsistenciaRequerida" class="form-check-input" type="checkbox" ${checked(a.asistenciaRequerida)}><label class="form-check-label" for="apAsistenciaRequerida">Requiere asistencia adicional</label></div>
          <div class="col-md-6 form-check ms-2"><input id="apAsistencia" class="form-check-input" type="checkbox" ${checked(a.asistenciaProporcionada)}><label class="form-check-label" for="apAsistencia">Asistencia proporcionada</label></div>
          <div class="col-md-6"><label class="form-label" for="apResponsable">Responsable (opcional)</label><input id="apResponsable" class="form-control" maxlength="100" value="${esc(a.responsableId || "")}"></div>
          <div class="col-12"><label class="form-label" for="apObservaciones">Observaciones (opcional)</label><textarea id="apObservaciones" class="form-control" rows="3" maxlength="2000">${esc(a.observaciones || "")}</textarea></div>
        </form>`,
      alGuardar: async (el) => {
        const v = (id) => el.querySelector("#" + id);
        await API.guardarAtencionPaciente(sol.folioSolicitud, {
          identidadVerificada: v("apIdentidad").checked,
          preparacionConfirmada: v("apPreparacion").checked,
          explicacionProporcionada: v("apExplicacion").checked,
          asistenciaRequerida: v("apAsistenciaRequerida").checked,
          asistenciaProporcionada: v("apAsistencia").checked,
          responsableId: v("apResponsable").value.trim() || null,
          observaciones: v("apObservaciones").value.trim() || null
        });
        toast("Atención del paciente guardada.");
        vistaDetalle(sol.folioSolicitud);
      }
    });
  }

  async function abrirProgramar(sol) {
    abrirModal({
      titulo: `Programar ${sol.folioSolicitud}`,
      textoBoton: "Programar",
      cuerpo: `
        <form class="row g-3">
          <div class="col-12"><div id="infoEstudio" class="small text-muted">${spinner} Cargando estudio y equipos…</div></div>
          <div class="col-12">
            <label class="form-label" for="pEquipo">Equipo</label>
            <select id="pEquipo" class="form-select" required><option value="">Cargando…</option></select>
          </div>
          <div class="col-12">
            <label class="form-label" for="pInicio">Fecha y hora de inicio (hora de México)</label>
            <input id="pInicio" type="datetime-local" class="form-control" required min="${ahoraLocalInput()}">
          </div>
        </form>`,
      alAbrir: async (el) => {
        const info = el.querySelector("#infoEstudio");
        const select = el.querySelector("#pEquipo");
        try {
          const cat = await API.catalogoEstudios();
          const estudio = (cat.data || []).map((e) => e.attributes).find((e) => e.codigo === sol.estudio);
          const modalidad = estudio ? estudio.modalidad : null;
          info.innerHTML = estudio
            ? `<strong>${esc(estudio.nombre)}</strong> · Modalidad ${esc(estudio.modalidad)} · Duración ${esc(estudio.duracionMinutos)} min` +
              (estudio.indicaciones ? `<br>Indicaciones: ${esc(estudio.indicaciones)}` : "")
            : `Estudio ${esc(sol.estudio)}`;
          if (!modalidad) throw new Error(`No se encontró el estudio ${sol.estudio} en el catálogo para saber su modalidad.`);
          const eq = await API.equipos(modalidad);
          const lista = eq.data || [];
          select.innerHTML = lista.length
            ? '<option value="">Selecciona un equipo…</option>' + lista.map((e) =>
                `<option value="${esc(e.id)}">${esc(e.attributes.nombre)} · ${esc(e.attributes.sala || "sin sala")} (${esc(e.attributes.codigo)})</option>`).join("")
            : '<option value="">No hay equipos operativos para esta modalidad</option>';
        } catch (e) {
          el.querySelector(".modal-alert").innerHTML = alerta("danger", e.message);
        }
      },
      alGuardar: async (el) => {
        const equipoId = Number(el.querySelector("#pEquipo").value);
        const inicio = aIsoMexico(el.querySelector("#pInicio").value);
        const r = await API.programar(sol.folioSolicitud, equipoId, inicio);
        toast(`Estudio programado en ${r.data.attributes.equipo}.`);
        vistaDetalle(sol.folioSolicitud);
      }
    });
  }

  function abrirRechazar(sol) {
    abrirModal({
      titulo: `Rechazar ${sol.folioSolicitud}`,
      textoBoton: "Rechazar solicitud",
      claseBoton: "btn-warning",
      cuerpo: `
        <form>
          <label class="form-label" for="rechMotivo">Motivo del rechazo</label>
          <textarea id="rechMotivo" class="form-control" rows="3" required maxlength="2000"></textarea>
          <div class="form-text">Solo se puede rechazar una solicitud aún no programada.</div>
        </form>`,
      alGuardar: async (el) => {
        const motivo = el.querySelector("#rechMotivo").value.trim();
        await API.cambiarEstadoSolicitud(sol.folioSolicitud, "RECHAZADA", motivo);
        toast("Solicitud rechazada.", "warning");
        vistaDetalle(sol.folioSolicitud);
      }
    });
  }

  function abrirRealizacion(sol) {
    abrirModal({
      titulo: `Registrar realización · ${sol.folioSolicitud}`,
      textoBoton: "Registrar realización",
      claseBoton: "btn-warning",
      cuerpo: `
        <p class="text-muted small">Captura las referencias que entrega el PACS. Las imágenes no se suben a esta API.</p>
        <form class="row g-3">
          ${puedeCrearSolicitudDePrueba ? `
          <div class="col-12">
            <button class="btn btn-outline-secondary" type="button" id="rGenerarReferencias"><i class="bi bi-shuffle me-1"></i>Generar referencias de ejemplo</button>
            <div class="form-text">Solo para pruebas locales; en uso real captura los valores entregados por el PACS.</div>
          </div>` : ""}
          <div class="col-12">
            <label class="form-label" for="rAcc">Accession number</label>
            <input id="rAcc" class="form-control mono" required placeholder="ACC-2026-000031">
          </div>
          <div class="col-12">
            <label class="form-label" for="rUid">DICOM Study Instance UID</label>
            <input id="rUid" class="form-control mono" required placeholder="1.2.840.113619.2.55.3...">
          </div>
          <div class="col-12">
            <label class="form-label" for="rPacs">ID del estudio en PACS</label>
            <input id="rPacs" class="form-control mono" required placeholder="pacs-study-98765">
          </div>
          <div class="col-12">
            <label class="form-label" for="rObs">Observaciones (opcional)</label>
            <textarea id="rObs" class="form-control" rows="2"></textarea>
          </div>
        </form>`,
      alAbrir: (el) => {
        const generar = el.querySelector("#rGenerarReferencias");
        if (!generar) return;
        generar.onclick = () => {
          const uuid = nuevoUuid();
          const sufijo = `${Date.now()}${Math.floor(Math.random() * 1_000_000).toString().padStart(6, "0")}`;
          el.querySelector("#rAcc").value = `ACC-${new Date().getFullYear()}-${sufijo}`;
          el.querySelector("#rUid").value = nuevoUidDicomDePrueba(uuid);
          el.querySelector("#rPacs").value = `pacs-study-${uuid}`;
        };
      },
      alGuardar: async (el) => {
        const v = (id) => el.querySelector("#" + id).value.trim();
        await API.registrarRealizacion(sol.folioSolicitud, {
          accessionNumber: v("rAcc"),
          dicomStudyInstanceUid: v("rUid"),
          pacsStudyId: v("rPacs"),
          observaciones: v("rObs") || null
        });
        toast("Realización registrada.");
        vistaDetalle(sol.folioSolicitud);
      }
    });
  }

  function abrirInforme(sol) {
    abrirModal({
      titulo: `Firmar informe · ${sol.folioSolicitud}`,
      textoBoton: "Firmar informe",
      claseBoton: "btn-success",
      tamano: "modal-lg",
      cuerpo: `
        <form class="row g-3">
          <div class="col-12">
            <label class="form-label" for="iRad">UUID del radiólogo</label>
            <div class="input-group">
              <input id="iRad" class="form-control mono" required>
              <button class="btn btn-outline-secondary" type="button" id="iGen" title="Generar"><i class="bi bi-shuffle"></i></button>
            </div>
          </div>
          <div class="col-12">
            <label class="form-label" for="iHall">Hallazgos</label>
            <textarea id="iHall" class="form-control" rows="4" required></textarea>
          </div>
          <div class="col-12">
            <label class="form-label" for="iImp">Impresión diagnóstica</label>
            <textarea id="iImp" class="form-control" rows="3" required></textarea>
          </div>
          <div class="col-12"><div class="form-text"><i class="bi bi-lock"></i> Una vez firmado, el informe queda de solo lectura.</div></div>
        </form>`,
      alAbrir: (el) => {
        const input = el.querySelector("#iRad");
        input.value = store.leer("img_radiologo", "") || nuevoUuid();
        el.querySelector("#iGen").onclick = () => { input.value = nuevoUuid(); };
      },
      alGuardar: async (el) => {
        const v = (id) => el.querySelector("#" + id).value.trim();
        await API.firmarInforme(sol.folioSolicitud, {
          radiologoUuid: v("iRad"), hallazgos: v("iHall"), impresion: v("iImp")
        });
        store.guardar("img_radiologo", v("iRad"));
        toast("Informe firmado.");
        vistaDetalle(sol.folioSolicitud);
      }
    });
  }

  function abrirCancelar(sol) {
    abrirModal({
      titulo: `Cancelar ${sol.folioSolicitud}`,
      textoBoton: "Cancelar solicitud",
      claseBoton: "btn-danger",
      cuerpo: `
        ${sol.estado === "PROGRAMADA" ? alerta("warning", "La solicitud está programada: al cancelarla se libera el horario del equipo.") : ""}
        <form>
          <label class="form-label" for="cMotivo">Motivo de la cancelación</label>
          <textarea id="cMotivo" class="form-control" rows="3" required></textarea>
        </form>`,
      alGuardar: async (el) => {
        await API.cancelar(sol.folioSolicitud, el.querySelector("#cMotivo").value.trim());
        toast("Solicitud cancelada.", "secondary");
        vistaDetalle(sol.folioSolicitud);
      }
    });
  }

  // --------------------------------------------------- vista: mantenimientos
  async function vistaMantenimientos() {
    app.innerHTML = `
      <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-4">
        <div>
          <h1 class="h3 mb-1">Mantenimiento de equipos</h1>
          <p class="text-muted mb-0">Mientras un equipo está en mantenimiento no se puede agendar.</p>
        </div>
        <div class="d-flex flex-wrap gap-2">
          ${puedeGestionarEquipos ? '<button class="btn btn-outline-primary" id="btnNuevoEquipo"><i class="bi bi-plus-lg me-1"></i>Registrar equipo</button>' : ""}
          <button class="btn btn-primary" id="btnProgMant" disabled><i class="bi bi-wrench-adjustable me-1"></i>Programar mantenimiento</button>
        </div>
      </div>
      <div class="card mb-4"><div class="card-body">
        <label class="form-label" for="mEquipo">Equipo</label>
        <div class="d-flex gap-2"><select id="mEquipo" class="form-select"><option>Cargando equipos…</option></select>
        ${puedeGestionarEquipos ? '<button class="btn btn-outline-secondary text-nowrap" id="btnEditarEquipo" type="button" disabled><i class="bi bi-pencil me-1"></i>Editar</button>' : ""}</div>
      </div></div>
      <div id="mAlert"></div>
      <div class="card">
        <div class="card-header"><i class="bi bi-list-check me-1"></i>Mantenimientos del equipo</div>
        <div id="mLista"><div class="empty-state"><i class="bi bi-tools"></i>Selecciona un equipo.</div></div>
      </div>`;

    const select = document.getElementById("mEquipo");
    const btnProg = document.getElementById("btnProgMant");
    const btnEditar = document.getElementById("btnEditarEquipo");
    let equipos = [];
    try {
      // La API exige ?modalidad=, así que se consultan las modalidades del catálogo y se juntan.
      let modalidades = ["RX", "US", "CT", "MR"];
      try {
        const cat = await API.catalogoEstudios();
        const delCatalogo = [...new Set((cat.data || []).map((e) => e.attributes.modalidad).filter(Boolean))];
        if (delCatalogo.length) modalidades = delCatalogo;
      } catch { /* se usan las modalidades por defecto */ }
      const respuestas = await Promise.all(modalidades.map((m) => API.equipos(m, true)));
      equipos = respuestas.flatMap((r) => r.data || [])
        .sort((a, b) => Number(a.id) - Number(b.id));
      select.innerHTML = equipos.length
        ? equipos.map((e) => `<option value="${esc(e.id)}">${esc(e.attributes.nombre)} · ${esc(e.attributes.modalidad)} · ${esc(e.attributes.estado)} · ${esc(e.attributes.sala || "sin sala")} (ID ${esc(e.id)})</option>`).join("")
        : "<option value=''>No hay equipos registrados</option>";
    } catch (e) {
      document.getElementById("mAlert").innerHTML = alerta("danger", e.message);
      select.innerHTML = "<option value=''>Sin equipos</option>";
      return;
    }

    const recordado = store.leer("img_equipo_mant", null);
    if (recordado && equipos.some((e) => e.id === recordado)) select.value = recordado;

    const cargar = async () => {
      const equipoId = select.value;
      btnProg.disabled = !equipoId;
      if (btnEditar) btnEditar.disabled = !equipoId;
      if (!equipoId) return;
      store.guardar("img_equipo_mant", equipoId);
      const cont = document.getElementById("mLista");
      cont.innerHTML = `<div class="text-center py-4 text-muted">${spinner} Cargando…</div>`;
      try {
        const r = await API.mantenimientos(equipoId);
        const lista = r.data || [];
        cont.innerHTML = lista.length ? `
          <div class="table-responsive"><table class="table table-hover mb-0">
            <thead class="table-light"><tr><th>ID</th><th>Tipo</th><th>Estado</th><th>Inicio</th><th>Fin</th><th>Responsable</th><th>Observaciones</th><th></th></tr></thead>
            <tbody>${lista.map((m) => {
              const a = m.attributes;
              const editable = a.estado === "programado" || a.estado === "en_proceso";
              return `<tr>
                <td>${esc(m.id)}</td>
                <td class="text-capitalize">${esc(a.tipo)}</td>
                <td><span class="badge ${ESTADOS_MANT[a.estado] || "text-bg-secondary"}">${esc(a.estado)}</span></td>
                <td>${fmtFecha(a.inicioProgramado)}</td>
                <td>${fmtFecha(a.finProgramado)}</td>
                <td>${esc(a.responsableId || "—")}</td>
                <td class="small">${esc(a.observaciones || "—")}</td>
                <td class="text-end text-nowrap">${editable ? `
                  <button class="btn btn-sm btn-outline-success" data-mant="${esc(m.id)}" data-estado="completado"><i class="bi bi-check2"></i> Completar</button>
                  <button class="btn btn-sm btn-outline-secondary" data-mant="${esc(m.id)}" data-estado="cancelado"><i class="bi bi-x"></i> Cancelar</button>` : ""}
                </td></tr>`;
            }).join("")}</tbody></table></div>`
          : `<div class="empty-state"><i class="bi bi-calendar2-x"></i>Este equipo no tiene mantenimientos registrados.</div>`;

        cont.querySelectorAll("[data-mant]").forEach((b) => {
          b.onclick = async () => {
            b.disabled = true;
            document.getElementById("mAlert").innerHTML = "";
            try {
              await API.cambiarEstadoMantenimiento(equipoId, b.dataset.mant, b.dataset.estado);
              toast(`Mantenimiento ${b.dataset.mant} marcado como ${b.dataset.estado}.`);
              cargar();
            } catch (e) {
              document.getElementById("mAlert").innerHTML = alerta("danger", e.message);
              b.disabled = false;
            }
          };
        });
      } catch (e) {
        cont.innerHTML = "";
        document.getElementById("mAlert").innerHTML = alerta("danger", e.message);
      }
    };

    select.onchange = cargar;
    btnProg.onclick = () => abrirProgramarMantenimiento(select.value, select.selectedOptions[0]?.text, cargar);
    const btnNuevo = document.getElementById("btnNuevoEquipo");
    if (btnNuevo) btnNuevo.onclick = () => abrirGestionEquipo(null, async () => { store.guardar("img_equipo_mant", null); await vistaMantenimientos(); });
    if (btnEditar) btnEditar.onclick = () => {
      const equipo = equipos.find((e) => e.id === select.value);
      if (equipo) abrirGestionEquipo(equipo, () => vistaMantenimientos());
    };
    cargar();
  }

  async function abrirGestionEquipo(equipo, alTerminar) {
    let modalidades;
    try { modalidades = (await API.modalidadesEquipo()).data || []; }
    catch (e) { toast(e.message, "danger"); return; }
    const a = equipo?.attributes || {};
    abrirModal({
      titulo: equipo ? "Editar equipo" : "Registrar equipo",
      textoBoton: equipo ? "Guardar cambios" : "Registrar equipo",
      cuerpo: `<form class="row g-3">
        <div class="col-md-6"><label class="form-label" for="eqCodigo">Código</label><input id="eqCodigo" class="form-control" maxlength="40" required value="${esc(a.codigo || "")}" placeholder="RX-01"></div>
        <div class="col-md-6"><label class="form-label" for="eqNombre">Nombre</label><input id="eqNombre" class="form-control" maxlength="120" required value="${esc(a.nombre || "")}" placeholder="Rayos X fijo"></div>
        <div class="col-md-6"><label class="form-label" for="eqModalidad">Modalidad</label><select id="eqModalidad" class="form-select" required>${modalidades.map((m) => `<option value="${esc(m.attributes.codigo)}" ${a.modalidad === m.attributes.codigo ? "selected" : ""}>${esc(m.attributes.nombre)} (${esc(m.attributes.codigo)})</option>`).join("")}</select></div>
        <div class="col-md-6"><label class="form-label" for="eqSala">Sala</label><input id="eqSala" class="form-control" maxlength="80" value="${esc(a.sala || "")}" placeholder="Sala 2"></div>
        <div class="col-12"><label class="form-label" for="eqEstado">Estado</label><select id="eqEstado" class="form-select"><option value="operativo" ${!a.estado || a.estado === "operativo" ? "selected" : ""}>Operativo</option><option value="mantenimiento" ${a.estado === "mantenimiento" ? "selected" : ""}>En mantenimiento</option><option value="fuera_servicio" ${a.estado === "fuera_servicio" ? "selected" : ""}>Fuera de servicio</option><option value="inactivo" ${a.estado === "inactivo" ? "selected" : ""}>Inactivo</option></select></div>
      </form>`,
      alGuardar: async (el) => {
        const attrs = { codigo: el.querySelector("#eqCodigo").value.trim(), nombre: el.querySelector("#eqNombre").value.trim(), modalidad: el.querySelector("#eqModalidad").value, sala: el.querySelector("#eqSala").value.trim() || null, estado: el.querySelector("#eqEstado").value };
        if (equipo) await API.actualizarEquipo(equipo.id, attrs); else await API.crearEquipo(attrs);
        toast(equipo ? "Equipo actualizado." : "Equipo registrado.");
        await alTerminar();
      }
    });
  }

  function abrirProgramarMantenimiento(equipoId, nombreEquipo, alTerminar) {
    abrirModal({
      titulo: "Programar mantenimiento",
      textoBoton: "Programar",
      cuerpo: `
        <p class="text-muted small mb-3">${esc(nombreEquipo || "")}</p>
        <form class="row g-3">
          <div class="col-12">
            <label class="form-label" for="mtTipo">Tipo</label>
            <select id="mtTipo" class="form-select" required>
              <option value="preventivo">Preventivo</option><option value="correctivo">Correctivo</option><option value="revision">Revisión</option>
            </select>
          </div>
          <div class="col-md-6">
            <label class="form-label" for="mtInicio">Inicio (hora de México)</label>
            <input id="mtInicio" type="datetime-local" class="form-control" required min="${ahoraLocalInput()}">
          </div>
          <div class="col-md-6">
            <label class="form-label" for="mtFin">Fin (hora de México)</label>
            <input id="mtFin" type="datetime-local" class="form-control" required min="${ahoraLocalInput()}">
          </div>
          <div class="col-12">
            <label class="form-label" for="mtResp">Responsable</label>
            <input id="mtResp" class="form-control" placeholder="tecnico-123" maxlength="100">
          </div>
          <div class="col-12">
            <label class="form-label" for="mtObs">Observaciones</label>
            <textarea id="mtObs" class="form-control" rows="2"></textarea>
          </div>
        </form>`,
      alGuardar: async (el) => {
        const v = (id) => el.querySelector("#" + id).value.trim();
        if (v("mtFin") <= v("mtInicio")) throw new Error("La fecha de fin debe ser posterior al inicio.");
        await API.crearMantenimiento(equipoId, {
          tipo: v("mtTipo"),
          inicioProgramado: aIsoMexico(v("mtInicio")),
          finProgramado: aIsoMexico(v("mtFin")),
          observaciones: v("mtObs") || null,
          responsableId: v("mtResp") || null
        });
        toast("Mantenimiento programado.");
        alTerminar();
      }
    });
  }

  // ------------------------------------------------------------------ inicio
  window.addEventListener("hashchange", () => {
    if (sesionActiva) router();
  });
  configurarLoginLocal();
  (async () => {
    if (await actualizarSesion()) {
      await verificarApi();
      router();
    }
  })();
})();
