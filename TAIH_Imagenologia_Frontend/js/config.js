// Configuración del frontend de Imagenología.
// Cambia API_BASE_URL si la API corre en otra dirección o puerto.
const entornoLocal = ["localhost", "127.0.0.1"].includes(window.location.hostname);
window.APP_CONFIG = {
  // En despliegue se requiere publicar frontend y API bajo el mismo origen (proxy inverso).
  API_BASE_URL: entornoLocal && window.location.port === "5500"
    ? "http://localhost:5027"
    : window.location.origin,
  TOKEN_LOCAL_HABILITADO: entornoLocal, // Acceso de prueba solo en localhost.
  SSO_HABILITADO: !entornoLocal, // Producción usa cookie BFF y login OIDC central.
  MODO_DESARROLLO: entornoLocal,
  ZONA_HORARIA: "America/Mexico_City",
  OFFSET_HORARIO: "-06:00"
};
