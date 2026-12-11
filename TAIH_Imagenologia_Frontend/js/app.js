// Frontend de Imagenología: vistas, formularios y navegación por hash.
(function () {
  const API = window.ImgApi;
  const CFG = window.APP_CONFIG;
  const app = document.getElementById("app");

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
    EN_SALA: { clase: "text-bg-dark", texto: "En sala", icono: "door-open" },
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

  const MODULOS = { URG: "Urgencias", PISO: "Piso Hospitalario", QX: "Quirófano", CE: "Consulta Externa" };

  // ------------------------------------------------- almacenamiento del navegador
  // No existe GET /api/solicitudes para listar, así que se guardan los folios usados aquí.
  const store = {
    leer(clave, def) {
      try { return JSON.parse(localStorage.getItem(clave)) ?? def; } catch { return def; }
    },
    guardar(clave, valor) {
      try { localStorage.setItem(clave, JSON.stringify(valor)); } catch { /* sin almacenamiento */ }
    }
  };

  function recientes() { return store.leer("img_recientes", []); }

  function guardarReciente(datos) {
    const lista = recientes().filter((r) => r.folio !== datos.folio);
    const previo = recientes().find((r) => r.folio === datos.folio) || {};
    lista.unshift({ ...previo, ...datos, visto: new Date().toISOString() });
    store.guardar("img_recientes", lista.slice(0, 30));
  }

  function quitarReciente(folio) {
    store.guardar("img_recientes", recientes().filter((r) => r.folio !== folio));
  }

  function guardarProgramacion(folio, prog) {
    const todas = store.leer("img_programaciones", {});
    todas[folio] = prog;
    store.guardar("img_programaciones", todas);
  }

  const programacionDe = (folio) => store.leer("img_programaciones", {})[folio];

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
      badge.className = "badge rounded-pill text-bg-danger";
      badge.innerHTML = '<i class="bi bi-plug me-1"></i>API no disponible';
      badge.title = e.message;
    }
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
    const partes = (location.hash || "#/solicitudes").replace(/^#\/?/, "").split("/");
    const vista = partes[0] || "solicitudes";
    marcarNav(vista);
    if (vista === "solicitud" && partes[1]) return vistaDetalle(decodeURIComponent(partes[1]));
    if (vista === "mantenimientos") return vistaMantenimientos();
    return vistaSolicitudes();
  }

  // ------------------------------------------------------- vista: solicitudes
  function vistaSolicitudes() {
    const lista = recientes();
    const contar = (estado) => lista.filter((r) => r.estado === estado).length;
    const tarjetas = [
      ["SOLICITADA", "Por programar", "inbox", "info"],
      ["PROGRAMADA", "Programadas", "calendar-check", "primary"],
      ["REALIZADA", "Por informar", "camera", "warning"],
      ["INFORMADA", "Informadas", "file-earmark-check", "success"]
    ].map(([estado, texto, icono, color]) => `
      <div class="col-6 col-lg-3">
        <div class="card stat-card h-100"><div class="card-body d-flex align-items-center gap-3">
          <span class="fs-2 text-${color}"><i class="bi bi-${icono}"></i></span>
          <div><div class="display-6">${contar(estado)}</div><div class="text-muted small">${texto}</div></div>
        </div></div>
      </div>`).join("");

    const filas = lista.length ? lista.map((r) => `
      <tr>
        <td><a href="#/solicitud/${encodeURIComponent(r.folio)}" class="fw-semibold text-decoration-none">${esc(r.folio)}</a></td>
        <td>${esc(r.estudio || "—")}</td>
        <td>${r.estado ? badgeEstado(r.estado) : "—"}</td>
        <td class="text-muted small">${fmtFecha(r.visto)}</td>
        <td class="text-end">
          <a class="btn btn-sm btn-outline-primary" href="#/solicitud/${encodeURIComponent(r.folio)}"><i class="bi bi-eye"></i> Ver</a>
          <button class="btn btn-sm btn-outline-secondary" data-quitar="${esc(r.folio)}" title="Quitar de la lista"><i class="bi bi-x-lg"></i></button>
        </td>
      </tr>`).join("") : `
      <tr><td colspan="5"><div class="empty-state"><i class="bi bi-inbox"></i>
        Aún no hay solicitudes en esta lista. Busca un folio o crea una solicitud de prueba.</div></td></tr>`;

    app.innerHTML = `
      <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-4">
        <div>
          <h1 class="h3 mb-1">Solicitudes de estudio</h1>
          <p class="text-muted mb-0">Recibe, programa, realiza e informa los estudios de imagen.</p>
        </div>
        <button class="btn btn-primary" id="btnNueva"><i class="bi bi-plus-lg me-1"></i>Nueva solicitud de prueba</button>
      </div>

      <div class="row g-3 mb-4">${tarjetas}</div>

      <div class="card mb-4"><div class="card-body">
        <form id="formBuscar" class="row g-2 align-items-end">
          <div class="col-md-8">
            <label for="folioBuscar" class="form-label">Buscar por folio de Imagenología</label>
            <input id="folioBuscar" class="form-control" placeholder="IMG-2026-000001" required>
          </div>
          <div class="col-md-4 d-grid">
            <button class="btn btn-outline-primary"><i class="bi bi-search me-1"></i>Abrir solicitud</button>
          </div>
        </form>
      </div></div>

      <div class="card">
        <div class="card-header d-flex justify-content-between align-items-center">
          <span><i class="bi bi-clock-history me-1"></i>Solicitudes recientes</span>
          <span class="text-muted small fw-normal">Guardadas en este navegador · el estado se actualiza al abrirlas</span>
        </div>
        <div class="table-responsive">
          <table class="table table-hover mb-0">
            <thead class="table-light"><tr><th>Folio</th><th>Estudio</th><th>Estado</th><th>Consultada</th><th></th></tr></thead>
            <tbody>${filas}</tbody>
          </table>
        </div>
      </div>`;

    document.getElementById("formBuscar").onsubmit = (ev) => {
      ev.preventDefault();
      const folio = document.getElementById("folioBuscar").value.trim().toUpperCase();
      if (folio) location.hash = `#/solicitud/${encodeURIComponent(folio)}`;
    };
    document.getElementById("btnNueva").onclick = abrirNuevaSolicitud;
    app.querySelectorAll("[data-quitar]").forEach((b) => {
      b.onclick = () => { quitarReciente(b.dataset.quitar); vistaSolicitudes(); };
    });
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
            <label class="form-label" for="fPaciente">UUID del paciente</label>
            <div class="input-group">
              <input id="fPaciente" class="form-control mono" required>
              <button class="btn btn-outline-secondary" type="button" data-generar="fPaciente" title="Generar"><i class="bi bi-shuffle"></i></button>
            </div>
          </div>
          <div class="col-md-6">
            <label class="form-label" for="fMedico">UUID del médico solicitante</label>
            <div class="input-group">
              <input id="fMedico" class="form-control mono" required>
              <button class="btn btn-outline-secondary" type="button" data-generar="fMedico" title="Generar"><i class="bi bi-shuffle"></i></button>
            </div>
          </div>
          <div class="col-12">
            <label class="form-label" for="fIndicaciones">Indicaciones clínicas</label>
            <textarea id="fIndicaciones" class="form-control" rows="2" placeholder="Motivo del estudio, datos relevantes…"></textarea>
          </div>
        </form>`,
      alAbrir: async (el) => {
        el.querySelector("#fPaciente").value = nuevoUuid();
        el.querySelector("#fMedico").value = nuevoUuid();
        el.querySelectorAll("[data-generar]").forEach((b) => {
          b.onclick = () => { el.querySelector("#" + b.dataset.generar).value = nuevoUuid(); };
        });
        const select = el.querySelector("#fEstudio");
        try {
          const r = await API.catalogoEstudios();
          select.innerHTML = '<option value="">Selecciona un estudio…</option>' + (r.data || []).map((e) =>
            `<option value="${esc(e.attributes.codigo)}">${esc(e.attributes.nombre)} (${esc(e.attributes.modalidad)})</option>`).join("");
        } catch (e) {
          select.innerHTML = '<option value="">No se pudo cargar el catálogo</option>';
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
        guardarReciente({ folio: a.folioSolicitud, estado: a.estado, estudio: v("fEstudio") });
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
        ${e.status === 404 ? `<button class="btn btn-outline-secondary" id="btnQuitar">Quitar de recientes</button>` : ""}`;
      const b = document.getElementById("btnQuitar");
      if (b) b.onclick = () => { quitarReciente(folio); location.hash = "#/solicitudes"; };
      return;
    }

    guardarReciente({ folio: sol.folioSolicitud, estado: sol.estado, estudio: sol.estudio });
    const prog = programacionDe(sol.folioSolicitud);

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
    if (sol.estado === "REALIZADA") acciones.push(`<button class="btn btn-success" data-accion="informe"><i class="bi bi-pen me-1"></i>Firmar informe</button>`);
    if (sol.estado === "SOLICITADA" || sol.estado === "PROGRAMADA") acciones.push(`<button class="btn btn-outline-danger" data-accion="cancelar"><i class="bi bi-x-circle me-1"></i>Cancelar solicitud</button>`);

    const tarjetaProg = prog ? `
      <dl class="row dl-compact mb-0">
        <dt class="col-sm-4">Equipo</dt><dd class="col-sm-8">${esc(prog.equipo)} <span class="text-muted">(ID ${esc(prog.equipoId)})</span></dd>
        <dt class="col-sm-4">Sala</dt><dd class="col-sm-8">${esc(prog.sala || "—")}</dd>
        <dt class="col-sm-4">Inicio</dt><dd class="col-sm-8">${fmtFecha(prog.inicio)}</dd>
        <dt class="col-sm-4">Fin</dt><dd class="col-sm-8">${fmtFecha(prog.fin)}</dd>
      </dl>
      <p class="text-muted small mb-0 mt-2"><i class="bi bi-info-circle"></i> Dato guardado al programar desde este navegador.</p>`
      : `<p class="text-muted mb-0">${sol.estado === "SOLICITADA" ? "Aún no se ha programado." : "La API no devuelve la agenda en la consulta; se muestra solo si se programó desde este navegador."}</p>`;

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
      <h6 class="text-muted mb-1">Hallazgos</h6><p style="white-space:pre-wrap">${esc(inf.hallazgos)}</p>
      <h6 class="text-muted mb-1">Impresión diagnóstica</h6><p style="white-space:pre-wrap">${esc(inf.impresion)}</p>
      <dl class="row dl-compact mb-0">
        <dt class="col-sm-4">Radiólogo (UUID)</dt><dd class="col-sm-8 mono">${esc(inf.radiologoUuid)}</dd>
        <dt class="col-sm-4">Interpretado</dt><dd class="col-sm-8">${fmtFecha(inf.fechaInterpretacion)}</dd>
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
    const handlers = { programar: abrirProgramar, realizar: abrirRealizacion, informe: abrirInforme, cancelar: abrirCancelar };
    app.querySelectorAll("[data-accion]").forEach((b) => { b.onclick = () => handlers[b.dataset.accion](sol); });
  }

  // ------------------------------------------------------------ acciones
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
        const a = r.data.attributes;
        guardarProgramacion(sol.folioSolicitud, { equipoId: a.equipoId, equipo: a.equipo, sala: a.sala, inicio: a.inicio, fin: a.fin });
        toast(`Estudio programado en ${a.equipo}.`);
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
        <button class="btn btn-primary" id="btnProgMant" disabled><i class="bi bi-plus-lg me-1"></i>Programar mantenimiento</button>
      </div>
      <div class="card mb-4"><div class="card-body">
        <label class="form-label" for="mEquipo">Equipo</label>
        <select id="mEquipo" class="form-select"><option>Cargando equipos…</option></select>
      </div></div>
      <div id="mAlert"></div>
      <div class="card">
        <div class="card-header"><i class="bi bi-list-check me-1"></i>Mantenimientos del equipo</div>
        <div id="mLista"><div class="empty-state"><i class="bi bi-tools"></i>Selecciona un equipo.</div></div>
      </div>`;

    const select = document.getElementById("mEquipo");
    const btnProg = document.getElementById("btnProgMant");
    let equipos = [];
    try {
      // La API exige ?modalidad=, así que se consultan las modalidades del catálogo y se juntan.
      let modalidades = ["RX", "US", "CT", "MR"];
      try {
        const cat = await API.catalogoEstudios();
        const delCatalogo = [...new Set((cat.data || []).map((e) => e.attributes.modalidad).filter(Boolean))];
        if (delCatalogo.length) modalidades = delCatalogo;
      } catch { /* se usan las modalidades por defecto */ }
      const respuestas = await Promise.all(modalidades.map((m) => API.equipos(m)));
      equipos = respuestas.flatMap((r) => r.data || [])
        .sort((a, b) => Number(a.id) - Number(b.id));
      select.innerHTML = equipos.length
        ? equipos.map((e) => `<option value="${esc(e.id)}">${esc(e.attributes.nombre)} · ${esc(e.attributes.modalidad)} · ${esc(e.attributes.sala || "sin sala")} (ID ${esc(e.id)})</option>`).join("")
        : "<option value=''>No hay equipos operativos</option>";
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
    cargar();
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
  window.addEventListener("hashchange", router);
  verificarApi();
  router();
})();
