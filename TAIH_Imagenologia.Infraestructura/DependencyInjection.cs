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
        services.AddScoped<IDatabaseHealthRepository, DatabaseHealthRepository>();
        var expedienteHttpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
        services.AddSingleton<TAIH_Imagenologia.Application.Integracion.Expediente.IExpedienteDocumentosClient>(
            _ => new ExpedienteDocumentosClient(expedienteHttpClient, configuration));

        return services;
    }
}
