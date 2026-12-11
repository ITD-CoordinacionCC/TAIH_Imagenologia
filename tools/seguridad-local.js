// Simulador SOLO local del login de Seguridad. No usar ni exponer en producción.
// Escucha en loopback, firma JWT RS256 y publica la llave pública por JWKS.
const http = require("node:http");
const crypto = require("node:crypto");

const PORT = 5089;
const ISSUER = "hospital-seguridad";
const AUDIENCE = "hospital-api";
const USER = process.env.SEGURIDAD_LOCAL_USUARIO || "medico";
const PASSWORD = process.env.SEGURIDAD_LOCAL_PASSWORD || "123";
const SUBJECT = "11111111-2222-4333-8444-555555555555";
const PERSONAL = "9af798d6-3db6-495a-8b37-c46a072e229a";
const ROLE = "IMG_PERSONAL_IMAGENOLOGIA";
const KID = crypto.randomUUID();

const { privateKey, publicKey } = crypto.generateKeyPairSync("rsa", {
  modulusLength: 2048,
  publicExponent: 0x10001
});
const publicJwk = publicKey.export({ format: "jwk" });

function base64url(value) {
  return Buffer.from(value).toString("base64url");
}

function makeToken() {
  const now = Math.floor(Date.now() / 1000);
  const header = base64url(JSON.stringify({ alg: "RS256", typ: "JWT", kid: KID }));
  const payload = base64url(JSON.stringify({
    iss: ISSUER,
    aud: AUDIENCE,
    sub: SUBJECT,
    personalUuid: PERSONAL,
    preferred_username: USER,
    rol: [ROLE],
    modulo: ["IMG"],
    jti: crypto.randomUUID(),
    nbf: now - 5,
    iat: now,
    exp: now + 3600
  }));
  const unsigned = `${header}.${payload}`;
  const signature = crypto.sign("RSA-SHA256", Buffer.from(unsigned), privateKey).toString("base64url");
  return `${unsigned}.${signature}`;
}

function sendJson(response, status, body) {
  response.writeHead(status, {
    "Content-Type": "application/json; charset=utf-8",
    "Cache-Control": "no-store"
  });
  response.end(JSON.stringify(body));
}

const server = http.createServer((request, response) => {
  const url = new URL(request.url, `http://${request.headers.host || "localhost"}`);
  const origin = request.headers.origin;
  if (["http://localhost:5500", "http://127.0.0.1:5500"].includes(origin)) {
    response.setHeader("Access-Control-Allow-Origin", origin);
    response.setHeader("Vary", "Origin");
    response.setHeader("Access-Control-Allow-Methods", "GET, POST, OPTIONS");
    response.setHeader("Access-Control-Allow-Headers", "Content-Type, Authorization");
  }
  if (request.method === "OPTIONS") {
    response.writeHead(204);
    return response.end();
  }

  if (request.method === "GET" && url.pathname === "/health") {
    return sendJson(response, 200, { estado: "Seguridad local simulada", soloDesarrollo: true });
  }

  if (request.method === "GET" && url.pathname === "/.well-known/openid-configuration") {
    return sendJson(response, 200, {
      issuer: ISSUER,
      jwks_uri: `http://${request.headers.host || `127.0.0.1:${PORT}`}/.well-known/jwks.json`,
      id_token_signing_alg_values_supported: ["RS256"]
    });
  }

  if (request.method === "GET" && url.pathname === "/.well-known/jwks.json") {
    return sendJson(response, 200, {
      keys: [{
        kty: publicJwk.kty,
        use: "sig",
        alg: "RS256",
        kid: KID,
        n: publicJwk.n,
        e: publicJwk.e
      }]
    });
  }

  if (request.method === "POST" && url.pathname === "/api/auth/login") {
    let body = "";
    request.on("data", chunk => {
      body += chunk;
      if (body.length > 16_384) request.destroy();
    });
    request.on("end", () => {
      let credentials;
      try { credentials = JSON.parse(body); } catch {
        return sendJson(response, 400, { error: "JSON inválido" });
      }
      if (credentials.nombreUsuario !== USER || credentials.password !== PASSWORD)
        return sendJson(response, 401, { error: "Credenciales inválidas" });

      return sendJson(response, 200, {
        data: {
          type: "token",
          attributes: {
            accessToken: makeToken(),
            tokenType: "Bearer",
            expiresIn: 3600,
            modulos: [{ modulo: "IMG", rol: ROLE }]
          }
        }
      });
    });
    return;
  }

  return sendJson(response, 404, { error: "Ruta no encontrada" });
});

server.listen(PORT, "127.0.0.1", () => {
  console.log(`Simulador local de Seguridad: http://127.0.0.1:${PORT}`);
  console.log(`Usuario de prueba: ${USER}`);
  console.log("La llave se genera en memoria; reinicia Imagenología si reinicias este simulador.");
  console.log("SOLO DESARROLLO LOCAL. No usar para compartir o producción.");
});
