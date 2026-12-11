using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TAIH_Imagenologia.Infraestructura.Persistence;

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
            Persistence.SolicitudRepository>();
        services.AddScoped<TAIH_Imagenologia.Application.Solicitudes.IAtencionPacienteRepository,
            Persistence.AtencionPacienteRepository>();
        services.AddScoped<TAIH_Imagenologia.Application.Equipos.IMantenimientoEquipoRepository,
            Persistence.MantenimientoEquipoRepository>();

        return services;
    }
}
