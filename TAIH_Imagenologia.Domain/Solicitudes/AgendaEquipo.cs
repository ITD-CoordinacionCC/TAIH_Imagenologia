namespace TAIH_Imagenologia.Domain.Solicitudes;

public sealed class AgendaEquipo
{
    public long Id { get; private set; }
    public long SolicitudId { get; private set; }
    public long EquipoId { get; private set; }
    public long ModalidadId { get; private set; }
    public DateTime Inicio { get; private set; }
    public DateTime Fin { get; private set; }
    public string Estado { get; private set; } = "programada";
    public DateTime CreadaEn { get; private set; }

    private AgendaEquipo() { }

    public AgendaEquipo(long solicitudId, long equipoId, long modalidadId, DateTime inicioUtc, DateTime finUtc)
    {
        if (finUtc <= inicioUtc)
            throw new ArgumentException("La hora de fin debe ser posterior a la hora de inicio.", nameof(finUtc));

        SolicitudId = solicitudId;
        EquipoId = equipoId;
        ModalidadId = modalidadId;
        Inicio = DateTime.SpecifyKind(inicioUtc, DateTimeKind.Utc);
        Fin = DateTime.SpecifyKind(finUtc, DateTimeKind.Utc);
    }

    public void MarcarRealizada()
    {
        if (!string.Equals(Estado, "programada", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Solo una agenda programada puede marcarse como realizada.");

        Estado = "realizada";
    }

    public void Cancelar()
    {
        if (!string.Equals(Estado, "programada", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Solo se pueden cancelar agendas programadas.");

        Estado = "cancelada";
    }
}
