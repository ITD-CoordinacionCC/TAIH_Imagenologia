using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TAIH_Imagenologia.Application.Health;
using TAIH_Imagenologia.Infraestructura.Context;
using TAIH_Imagenologia.Infraestructura.Integracion;
using TAIH_Imagenologia.Infraestructura.Repository;

namespace TAIH_Imagenologia.Infraestructura;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("HspImagenologia");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Falta configurar ConnectionStrings:HspImagenologia. " +
                "Configúrala con User Secrets para desarrollo local.");
        }

        services.AddDbContext<ImagenologiaDbContext>(options =>
            options.UseNpgsql(connectionString));
        services.AddScoped<TAIH_Imagenologia.Application.Solicitudes.ISolicitudRepository,
            SolicitudRepository>();
        services.AddScoped<TAIH_Imagenologia.Application.Solicitudes.IAtencionPacienteRepository,
            AtencionPacienteRepository>();
        services.AddScoped<TAIH_Imagenologia.Application.Equipos.IMantenimientoEquipoRepository,
            MantenimientoEquipoRepository>();
        services.AddScoped<TAIH_Imagenologia.Application.Equipos.IEquipoRepository, EquipoRepository>();
        services.AddScoped<IDatabaseHealthRepository, DatabaseHealthRepository>();
        services.AddHttpClient("ExpedienteDocumentos", client => client.Timeout = TimeSpan.FromSeconds(12));
        services.AddHttpClient("SeguridadToken", client => client.Timeout = TimeSpan.FromSeconds(12));
        services.AddSingleton<SeguridadServiceTokenProvider>();
        services.AddTransient<TAIH_Imagenologia.Application.Integracion.Expediente.IExpedienteDocumentosClient>(provider =>
            new ExpedienteDocumentosClient(
                provider.GetRequiredService<IHttpClientFactory>().CreateClient("ExpedienteDocumentos"),
                configuration,
                provider.GetRequiredService<Microsoft.Extensions.Hosting.IHostEnvironment>(),
                provider.GetRequiredService<SeguridadServiceTokenProvider>()));

        return services;
    }
}
