using System.Security.Claims;
using TAIH_Imagenologia.Infraestructura;
using TAIH_Imagenologia.Application;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using TAIH.Seguridad.SecurityLibrary;
using TAIH_Imagenologia.Api.Auth;
using TAIH_Imagenologia.Api.Security;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// Mantiene las cookies SSO válidas después de recrear el contenedor.
var dataProtection = builder.Services.AddDataProtection()
    .SetApplicationName("TAIH-Imagenologia");
var dataProtectionKeysPath = builder.Configuration["DataProtection:KeysPath"];
if (!string.IsNullOrWhiteSpace(dataProtectionKeysPath))
{
    Directory.CreateDirectory(dataProtectionKeysPath);
    dataProtection.PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysPath));
}

// Origins configurables por ambiente; la librería compartida aplica el CORS.
var seguridadHabilitada = builder.Configuration.GetValue<bool>("Seguridad:AutenticacionHabilitada");
var ssoHabilitado = builder.Configuration.GetValue<bool>("Seguridad:SsoHabilitado");
if (!seguridadHabilitada)
    throw new InvalidOperationException(
        "La autenticación es obligatoria. Configura Seguridad:AutenticacionHabilitada=true y la URL de Seguridad.");

var seguridadUrl = builder.Configuration["Seguridad:Url"]
    ?? throw new InvalidOperationException("Configura Seguridad:Url para validar tokens.");
if (!Uri.TryCreate(seguridadUrl, UriKind.Absolute, out var seguridadUri) ||
    (seguridadUri.Scheme != Uri.UriSchemeHttp && seguridadUri.Scheme != Uri.UriSchemeHttps))
    throw new InvalidOperationException("Seguridad:Url debe ser una URL HTTP/HTTPS absoluta.");
if (!builder.Environment.IsDevelopment() && seguridadUri.Scheme != Uri.UriSchemeHttps)
    throw new InvalidOperationException("Fuera de Development, Seguridad:Url debe usar HTTPS.");
if (!builder.Environment.IsDevelopment())
{
    var publicUrl = builder.Configuration["Api:PublicUrl"];
    if (!Uri.TryCreate(publicUrl, UriKind.Absolute, out var publicUri) || publicUri.Scheme != Uri.UriSchemeHttps)
        throw new InvalidOperationException("Fuera de Development, Api:PublicUrl debe ser el origen HTTPS público de la API.");
}
var clientId = builder.Configuration["Seguridad:ClientId"];
if (ssoHabilitado && string.IsNullOrWhiteSpace(clientId))
    throw new InvalidOperationException("Configura Seguridad:ClientId para habilitar SSO web.");
if (ssoHabilitado && string.IsNullOrWhiteSpace(builder.Configuration["Seguridad:ClientSecret"]))
    throw new InvalidOperationException("Configura Seguridad:ClientSecret en User Secrets o en el gestor de secretos.");

var allowedOrigins = builder.Configuration.GetSection("Seguridad:Proteccion:OrigenesPermitidos").Get<string[]>() ?? [];
if (allowedOrigins.Length == 0)
{
    // Compatibilidad con la clave anterior mientras los equipos actualizan su configuración local.
    allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
    if (allowedOrigins.Length > 0)
    {
        builder.Configuration.AddInMemoryCollection(allowedOrigins.Select((origin, index) =>
            new KeyValuePair<string, string?>(
                $"Seguridad:Proteccion:OrigenesPermitidos:{index}", origin)));
    }
}

if (ssoHabilitado)
{
    var frontendUrl = builder.Configuration["Frontend:Url"]
        ?? throw new InvalidOperationException("Configura Frontend:Url para registrar el callback SSO.");
    var apiPublicUrl = builder.Configuration["Api:PublicUrl"]
        ?? throw new InvalidOperationException("Configura Api:PublicUrl con el origen público de la API.");
    if (allowedOrigins.Length == 0 || !allowedOrigins.Contains(frontendUrl, StringComparer.OrdinalIgnoreCase))
        throw new InvalidOperationException(
            "Con SSO web activo, Seguridad:Proteccion:OrigenesPermitidos debe incluir exactamente Frontend:Url.");
    if (!Uri.TryCreate(frontendUrl, UriKind.Absolute, out var frontendUri) ||
        !Uri.TryCreate(apiPublicUrl, UriKind.Absolute, out var apiUri) ||
        !string.Equals(frontendUri.GetLeftPart(UriPartial.Authority), apiUri.GetLeftPart(UriPartial.Authority), StringComparison.OrdinalIgnoreCase))
    {
        // La SecurityLibrary limita CORS a Bearer tokens; el flujo BFF con cookie requiere mismo origen.
        // En despliegue, publicar frontend y API bajo un mismo origen mediante proxy inverso.
        throw new InvalidOperationException(
            "El SSO BFF requiere que frontend y API compartan origen. Configura un proxy inverso de mismo origen.");
    }
}

builder.Services.AddTaihProteccion(builder.Configuration);

var usuariosDesarrollo = new Dictionary<string, (string Sub, string Nombre, string PersonalUuid)>(StringComparer.Ordinal)
{
    ["IMG_PERSONAL_IMAGENOLOGIA"] = ("dev-personal-img", "Personal de Imagenología (prueba)", "9af798d6-3db6-495a-8b37-c46a072e229a"),
    ["IMG_MEDICO_SOLICITANTE"] = ("dev-medico-img", "Médico solicitante (prueba)", "9af798d6-3db6-495a-8b37-c46a072e229a"),
    ["IMG_ADMIN"] = ("dev-admin-img", "Administrador de Imagenología (prueba)", "9af798d6-3db6-495a-8b37-c46a072e229a")
};

var authentication = builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = "ImagenologiaAuth";
        options.DefaultChallengeScheme = "ImagenologiaAuth";
    })
    .AddPolicyScheme("ImagenologiaAuth", "Bearer o sesión SSO", options =>
    {
        options.ForwardDefaultSelector = context =>
        {
            if (context.Request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                return JwtBearerDefaults.AuthenticationScheme;
            return ssoHabilitado ? CookieAuthenticationDefaults.AuthenticationScheme : JwtBearerDefaults.AuthenticationScheme;
        };
    })
    .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
    {
        options.Authority = seguridadUrl;
        options.Audience = "hospital-api";
        options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
        options.MapInboundClaims = false;
        options.TokenValidationParameters.ValidIssuer = "hospital-seguridad";
        options.TokenValidationParameters.ValidAlgorithms = ["RS256"];
        options.TokenValidationParameters.RoleClaimType = "rol";
        options.TokenValidationParameters.NameClaimType = "sub";
        options.TokenValidationParameters.ClockSkew = TimeSpan.FromSeconds(30);
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                const string prefijo = "Bearer img-dev:";
                var authorization = context.Request.Headers.Authorization.ToString();
                if (!builder.Environment.IsDevelopment() ||
                    !authorization.StartsWith(prefijo, StringComparison.Ordinal))
                    return Task.CompletedTask;

                var datosAcceso = authorization[prefijo.Length..].Split(':', 2);
                var rol = datosAcceso[0];
                if (!usuariosDesarrollo.TryGetValue(rol, out var usuario))
                {
                    context.Fail("El rol de prueba no está permitido.");
                    return Task.CompletedTask;
                }

                var nombre = datosAcceso.Length == 2
                    ? Uri.UnescapeDataString(datosAcceso[1])
                    : usuario.Nombre;
                if (string.IsNullOrWhiteSpace(nombre)) nombre = usuario.Nombre;

                var identidad = new ClaimsIdentity(
                    [
                        new Claim("sub", usuario.Sub),
                        new Claim("preferred_username", nombre),
                        new Claim("personalUuid", usuario.PersonalUuid),
                        new Claim("rol", rol),
                        new Claim("modulo", "IMG"),
                        new Claim("jti", $"dev-{Guid.NewGuid():N}")
                    ],
                    JwtBearerDefaults.AuthenticationScheme,
                    "preferred_username",
                    "rol");

                context.Principal = new ClaimsPrincipal(identidad);
                context.Success();
                return Task.CompletedTask;
            },
            OnTokenValidated = context =>
            {
                var principal = context.Principal;
                if (principal is null ||
                    string.IsNullOrWhiteSpace(principal.FindFirst("sub")?.Value) ||
                    string.IsNullOrWhiteSpace(principal.FindFirst("jti")?.Value) ||
                    !principal.FindAll("rol").Any() ||
                    !principal.FindAll("modulo").Any())
                    context.Fail("El JWT no cumple los claims obligatorios del contrato de Seguridad.");
                return Task.CompletedTask;
            }
        };
    });

if (ssoHabilitado)
{
    var ticketStore = new InMemoryOidcTicketStore();
    builder.Services.AddSingleton<ITicketStore>(ticketStore);
    builder.Services.AddSingleton<OidcAccessTokenClaimsEnricher>();
    authentication.AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
    {
        options.Cookie.Name = "taih_imagenologia_sesion";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromHours(1);
        options.SlidingExpiration = false;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.SessionStore = ticketStore;
        options.Events.OnRedirectToLogin = context =>
        {
            if (context.Request.Path.StartsWithSegments("/api"))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            }
            context.Response.Redirect(context.RedirectUri);
            return Task.CompletedTask;
        };
    }).AddOpenIdConnect(OpenIdConnectDefaults.AuthenticationScheme, options =>
    {
        options.Authority = seguridadUrl;
        options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
        options.ClientId = clientId!;
        options.ClientSecret = builder.Configuration["Seguridad:ClientSecret"];
        options.ResponseType = "code";
        options.ResponseMode = "query";
        options.UsePkce = true;
        options.Scope.Clear();
        options.Scope.Add("openid");
        options.CallbackPath = "/signin-oidc";
        options.SignedOutCallbackPath = "/signout-callback-oidc";
        options.SaveTokens = true;
        options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.MapInboundClaims = false;
        options.TokenValidationParameters.NameClaimType = "preferred_username";
        options.TokenValidationParameters.RoleClaimType = "rol";
        options.Events.OnTicketReceived = async context =>
        {
            var accessToken = context.Properties?.GetTokenValue("access_token");
            if (context.Principal is null || string.IsNullOrWhiteSpace(accessToken))
                throw new SecurityTokenValidationException("La respuesta SSO no incluye un access_token válido.");
            await context.HttpContext.RequestServices.GetRequiredService<OidcAccessTokenClaimsEnricher>()
                .AddValidatedAccessTokenClaimsAsync(context.Principal, accessToken, context.HttpContext.RequestAborted);
        };
    });
}

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
    options.AddPolicy(ImgAuthorizationPolicies.Personal, ImgAuthorizationPolicies.CreatePersonalPolicy());
    options.AddPolicy(ImgAuthorizationPolicies.Administrador, ImgAuthorizationPolicies.CreateAdministradorPolicy());
    options.AddPolicy(ImgAuthorizationPolicies.LecturaModulo, ImgAuthorizationPolicies.CreateModuloPolicy());
    options.AddPolicy(ImgAuthorizationPolicies.CrearSolicitud, ImgAuthorizationPolicies.CreateModuloPolicy());
});

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
    options.ForwardLimit = 1;
    foreach (var proxy in builder.Configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [])
        if (System.Net.IPAddress.TryParse(proxy, out var address))
            options.KnownProxies.Add(address);
        else
            throw new InvalidOperationException($"ForwardedHeaders:KnownProxies contiene una IP inválida: '{proxy}'.");
});
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "TAIH Imagenología API",
        Version = "v1",
        Description = "API para solicitudes, programación y resultados de estudios de imagenología."
    });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "En desarrollo usa img-dev:IMG_PERSONAL_IMAGENOLOGIA."
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseForwardedHeaders();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "TAIH Imagenología API v1");
        options.RoutePrefix = "swagger";
    });
}

app.UseTaihProteccion();

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
