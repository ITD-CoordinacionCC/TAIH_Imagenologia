using Microsoft.EntityFrameworkCore;
using TAIH_Imagenologia.Application.Solicitudes;
using TAIH_Imagenologia.Domain.Solicitudes;
using TAIH_Imagenologia.Infraestructura.Context;

namespace TAIH_Imagenologia.Infraestructura.Repository;

public sealed class AtencionPacienteRepository(ImagenologiaDbContext dbContext) : IAtencionPacienteRepository
{
    public async Task<AtencionPacienteDatos?> ObtenerPorSolicitudAsync(
        long solicitudId,
        CancellationToken cancellationToken)
    {
        return await dbContext.AtencionesPaciente.AsNoTracking()
            .Where(atencion => atencion.SolicitudId == solicitudId)
            .Select(atencion => new AtencionPacienteDatos(
                atencion.IdentidadVerificada,
                atencion.PreparacionConfirmada,
                atencion.ExplicacionProporcionada,
                atencion.AsistenciaRequerida,
                atencion.AsistenciaProporcionada,
                atencion.Observaciones,
                atencion.ResponsableId,
                atencion.ActualizadaEn))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<ResultadoGuardarAtencionPaciente> GuardarAsync(
        string folioSolicitud,
        AtencionPacienteEntrada entrada,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var solicitud = await dbContext.Solicitudes
            .FromSqlInterpolated($"SELECT * FROM solicitudes WHERE folio_solicitud = {folioSolicitud} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken);
        if (solicitud is null)
            return new(EstadoGuardarAtencionPaciente.SolicitudNoEncontrada);
        if (!string.Equals(solicitud.Estado, "PROGRAMADA", StringComparison.OrdinalIgnoreCase))
            return new(EstadoGuardarAtencionPaciente.SolicitudNoProgramada);

        var atencion = await dbContext.AtencionesPaciente
            .SingleOrDefaultAsync(item => item.SolicitudId == solicitud.Id, cancellationToken);
        if (atencion is null)
        {
            atencion = new AtencionPacienteSolicitud(
                solicitud.Id,
                entrada.IdentidadVerificada,
                entrada.PreparacionConfirmada,
                entrada.ExplicacionProporcionada,
                entrada.AsistenciaRequerida,
                entrada.AsistenciaProporcionada,
                entrada.Observaciones,
                entrada.ResponsableId);
            dbContext.AtencionesPaciente.Add(atencion);
        }
        else
        {
            atencion.Actualizar(
                entrada.IdentidadVerificada,
                entrada.PreparacionConfirmada,
                entrada.ExplicacionProporcionada,
                entrada.AsistenciaRequerida,
                entrada.AsistenciaProporcionada,
                entrada.Observaciones,
                entrada.ResponsableId);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(EstadoGuardarAtencionPaciente.Guardada, new AtencionPacienteDatos(
            atencion.IdentidadVerificada,
            atencion.PreparacionConfirmada,
            atencion.ExplicacionProporcionada,
            atencion.AsistenciaRequerida,
            atencion.AsistenciaProporcionada,
            atencion.Observaciones,
            atencion.ResponsableId,
            atencion.ActualizadaEn));
    }
}
