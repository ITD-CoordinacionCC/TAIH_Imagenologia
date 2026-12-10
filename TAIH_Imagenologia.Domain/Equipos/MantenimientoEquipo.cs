namespace TAIH_Imagenologia.Domain.Equipos;

public sealed class MantenimientoEquipo
{
    public long Id { get; private set; }
    public long EquipoId { get; private set; }
    public string Tipo { get; private set; } = string.Empty;
    public string Estado { get; private set; } = "programado";
    public DateTime InicioProgramado { get; private set; }
    public DateTime FinProgramado { get; private set; }
    public string? Observaciones { get; private set; }
    public string? ResponsableId { get; private set; }
    public DateTime CreadoEn { get; private set; }

    private MantenimientoEquipo() { }

    public MantenimientoEquipo(
        long equipoId,
        string tipo,
        DateTime inicioUtc,
        DateTime finUtc,
        string? observaciones,
        string? responsableId)
    {
        if (equipoId <= 0) throw new ArgumentOutOfRangeException(nameof(equipoId));
        if (finUtc <= inicioUtc) throw new ArgumentException("La fecha final debe ser posterior a la inicial.");

        EquipoId = equipoId;
        Tipo = tipo;
        InicioProgramado = DateTime.SpecifyKind(inicioUtc, DateTimeKind.Utc);
        FinProgramado = DateTime.SpecifyKind(finUtc, DateTimeKind.Utc);
        Observaciones = observaciones;
        ResponsableId = responsableId;
    }

    public void Completar() => CambiarEstado("completado");

    public void Cancelar() => CambiarEstado("cancelado");

    private void CambiarEstado(string nuevoEstado)
    {
        if (Estado is not ("programado" or "en_proceso"))
            throw new InvalidOperationException("Solo un mantenimiento programado o en proceso puede finalizarse.");
        Estado = nuevoEstado;
    }
}
