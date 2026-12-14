using TAIH_Imagenologia.Domain.Equipos;
using TAIH_Imagenologia.Domain.Solicitudes;
using System.Runtime.CompilerServices;

namespace TAIH_Imagenologia.Test;

public sealed class DomainTests
{
    private void Solicitud_RecorreEstadosValidosYGuardaMotivos()
    {
        var solicitud = TestData.CrearSolicitudPersistida();
        Assert.Equal("SOLICITADA", solicitud.Estado);
        solicitud.AgregarIndicaciones("  Ayuno  ");
        Assert.Equal("  Ayuno  ", solicitud.Indicaciones);
        solicitud.Programar();
        solicitud.MarcarRealizada();
        solicitud.MarcarInformada(DateTime.UtcNow.AddMinutes(1));
        Assert.Equal("INFORMADA", solicitud.Estado);
        Assert.Throws<InvalidOperationException>(() => solicitud.Programar());
        Assert.Throws<InvalidOperationException>(() => solicitud.MarcarRealizada());
        Assert.Throws<InvalidOperationException>(() => solicitud.MarcarInformada(DateTime.UtcNow));

        var rechazada = TestData.CrearSolicitudPersistida();
        rechazada.Rechazar("  Duplicada  ");
        Assert.Equal("RECHAZADA", rechazada.Estado);
        Assert.Equal("  Duplicada  ", rechazada.MotivoDevolucion);
        Assert.Throws<InvalidOperationException>(() => rechazada.Rechazar("otro"));
        Assert.Throws<InvalidOperationException>(() => rechazada.Cancelar("otro"));

        var cancelada = TestData.CrearSolicitudPersistida();
        cancelada.Cancelar("Paciente no disponible");
        Assert.Equal("CANCELADA", cancelada.Estado);
        Assert.Equal("Paciente no disponible", cancelada.MotivoCancelacion);
        Assert.Throws<InvalidOperationException>(() => cancelada.Cancelar("otra vez"));

        var programada = TestData.CrearSolicitudPersistida("PROGRAMADA");
        programada.Cancelar("Cambio de fecha");
        Assert.Equal("CANCELADA", programada.Estado);
        var realizada = TestData.CrearSolicitudPersistida("REALIZADA");
        Assert.Throws<InvalidOperationException>(() => realizada.Cancelar("no"));
    }
    private void AgendaEquipo_ValidaIntervaloYPermiteCerrarUnaSolaVez()
    {
        var inicio = DateTime.UtcNow.AddHours(1);
        Assert.Throws<ArgumentException>(() => new AgendaEquipo(1, 2, 3, inicio, inicio));
        var agenda = new AgendaEquipo(1, 2, 3, inicio, inicio.AddMinutes(30));
        Assert.Equal(DateTimeKind.Utc, agenda.Inicio.Kind);
        agenda.MarcarRealizada();
        Assert.Equal("realizada", agenda.Estado);
        Assert.Throws<InvalidOperationException>(() => agenda.MarcarRealizada());
        Assert.Throws<InvalidOperationException>(() => agenda.Cancelar());

        var cancelable = new AgendaEquipo(1, 2, 3, inicio, inicio.AddMinutes(30));
        cancelable.Cancelar();
        Assert.Equal("cancelada", cancelable.Estado);
        Assert.Throws<InvalidOperationException>(() => cancelable.Cancelar());
    }
    private void MantenimientoEquipo_ValidaFechasYTransiciones()
    {
        var inicio = DateTime.UtcNow.AddDays(1);
        Assert.Throws<ArgumentOutOfRangeException>(() => new MantenimientoEquipo(0, "revision", inicio, inicio.AddHours(1), null, null));
        Assert.Throws<ArgumentException>(() => new MantenimientoEquipo(1, "revision", inicio, inicio, null, null));
        var mantenimiento = new MantenimientoEquipo(1, "preventivo", inicio, inicio.AddHours(1), "nota", "responsable");
        mantenimiento.Completar();
        Assert.Equal("completado", mantenimiento.Estado);
        Assert.Throws<InvalidOperationException>(() => mantenimiento.Cancelar());
        var cancelado = new MantenimientoEquipo(2, "correctivo", inicio, inicio.AddHours(1), null, null);
        cancelado.Cancelar();
        Assert.Equal("cancelado", cancelado.Estado);
        Assert.Throws<InvalidOperationException>(() => cancelado.Completar());
    }
    private void Equipo_ActualizaDatos()
    {
        var equipo = new Equipo("RX-1", "Rayos X", 1, "Sala 1", "operativo");
        equipo.Actualizar("CT-1", "Tomógrafo", 3, null, "mantenimiento");
        Assert.Equal("CT-1", equipo.Codigo);
        Assert.Equal("Tomógrafo", equipo.Nombre);
        Assert.Equal(3, equipo.ModalidadId);
        Assert.Null(equipo.Sala);
        Assert.Equal("mantenimiento", equipo.Estado);
    }
    private void AtencionPaciente_ActualizaTodasLasMarcas()
    {
        var atencion = new AtencionPacienteSolicitud(4, true, false, true, true, false, "obs", "r1");
        atencion.Actualizar(false, true, false, false, true, null, null);
        Assert.False(atencion.IdentidadVerificada);
        Assert.True(atencion.PreparacionConfirmada);
        Assert.False(atencion.ExplicacionProporcionada);
        Assert.False(atencion.AsistenciaRequerida);
        Assert.True(atencion.AsistenciaProporcionada);
        Assert.Null(atencion.Observaciones);
        Assert.Null(atencion.ResponsableId);
        Assert.Equal(DateTimeKind.Utc, atencion.ActualizadaEn.Kind);
    }
    private void ReferenciasDePacienteYPersonalConservanIdentificadores()
    {
        var uuid = Guid.NewGuid();
        var paciente = new TAIH_Imagenologia.Domain.Entidades.Pacientes.PacienteReferencia(uuid, "EXP-1", "Paciente Uno");
        var personal = new TAIH_Imagenologia.Domain.Entidades.Personal.PersonalReferencia(uuid, "Dra. Uno");
        Assert.Equal(uuid, paciente.PacienteUuid);
        Assert.Equal("EXP-1", paciente.NumeroExpediente);
        Assert.Equal("Paciente Uno", paciente.NombreCompleto);
        Assert.Equal(uuid, personal.PersonalUuid);
        Assert.Equal("Dra. Uno", personal.NombreCompleto);
    }
    private void EstudioRealizadoEInformeConservanReferenciasPacs()
    {
        var realizado = new EstudioRealizado(1, 2, "ACC-1", "1.2.3", "PACS-1", "obs");
        Assert.Equal("realizado", realizado.Estado);
        Assert.Equal("ACC-1", realizado.AccessionNumber);
        Assert.Equal("1.2.3", realizado.DicomStudyInstanceUid);
        Assert.Equal("PACS-1", realizado.PacsStudyId);
        Assert.Equal("obs", realizado.Observaciones);
        Assert.Equal(DateTimeKind.Utc, realizado.RealizadoEn.Kind);
        var firma = DateTime.UtcNow;
        var informe = new InformeRadiologico(7, "rad", "hallazgos", "impresion", firma);
        Assert.Equal("firmado", informe.Estado);
        Assert.Equal(firma, informe.FirmadoEn);
        Assert.Equal("rad", informe.RadiologoId);
        Assert.Equal("hallazgos", informe.Hallazgos);
        Assert.Equal("impresion", informe.Impresion);
    }
    private void EstudioCatalogoExponePropiedadesPersistidas()
    {
        var estudio = (EstudioCatalogo)RuntimeHelpers.GetUninitializedObject(typeof(EstudioCatalogo));
        TestData.Set(estudio, nameof(EstudioCatalogo.Id), 9L);
        TestData.Set(estudio, nameof(EstudioCatalogo.Codigo), "RX");
        TestData.Set(estudio, nameof(EstudioCatalogo.Nombre), "Radiografía");
        TestData.Set(estudio, nameof(EstudioCatalogo.ModalidadId), 2L);
        TestData.Set(estudio, nameof(EstudioCatalogo.DuracionMinutos), 30);
        TestData.Set(estudio, nameof(EstudioCatalogo.Indicaciones), "Ayuno");
        TestData.Set(estudio, nameof(EstudioCatalogo.RequiereContraste), false);
        TestData.Set(estudio, nameof(EstudioCatalogo.Activo), true);
        Assert.Equal(9, estudio.Id);
        Assert.Equal("RX", estudio.Codigo);
        Assert.Equal("Radiografía", estudio.Nombre);
        Assert.Equal(2, estudio.ModalidadId);
        Assert.Equal(30, estudio.DuracionMinutos);
        Assert.Equal("Ayuno", estudio.Indicaciones);
        Assert.False(estudio.RequiereContraste);
        Assert.True(estudio.Activo);
    }

    [Fact]
    public void EntidadesDominio_CubrenCiclosYReferencias()
    {
        Solicitud_RecorreEstadosValidosYGuardaMotivos();
        AgendaEquipo_ValidaIntervaloYPermiteCerrarUnaSolaVez();
        MantenimientoEquipo_ValidaFechasYTransiciones();
        Equipo_ActualizaDatos();
        AtencionPaciente_ActualizaTodasLasMarcas();
        ReferenciasDePacienteYPersonalConservanIdentificadores();
        EstudioRealizadoEInformeConservanReferenciasPacs();
        EstudioCatalogoExponePropiedadesPersistidas();
    }
}



