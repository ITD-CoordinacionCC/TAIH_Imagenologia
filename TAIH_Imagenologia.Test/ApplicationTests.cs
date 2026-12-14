using System.Runtime.CompilerServices;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using TAIH_Imagenologia.Application;
using TAIH_Imagenologia.Application.Equipos;
using TAIH_Imagenologia.Application.Health;
using TAIH_Imagenologia.Application.Integracion.Expediente;
using TAIH_Imagenologia.Application.Pacientes;
using TAIH_Imagenologia.Application.Personal;
using TAIH_Imagenologia.Application.Solicitudes;
using TAIH_Imagenologia.Domain.Entidades.Pacientes;
using TAIH_Imagenologia.Domain.Entidades.Personal;
using TAIH_Imagenologia.Domain.Solicitudes;

namespace TAIH_Imagenologia.Test;

public sealed class ApplicationTests
{
    private static readonly CancellationToken Ct = CancellationToken.None;

    private static EstudioCatalogo Estudio(long id = 7, long modalidad = 2)
    {
        var estudio = (EstudioCatalogo)RuntimeHelpers.GetUninitializedObject(typeof(EstudioCatalogo));
        TestData.Set(estudio, nameof(EstudioCatalogo.Id), id);
        TestData.Set(estudio, nameof(EstudioCatalogo.ModalidadId), modalidad);
        return estudio;
    }
    private async Task CrearSolicitud_GuardaNormalizaYRecuperaIdempotencia()
    {
        var repo = new Mock<ISolicitudRepository>();
        repo.Setup(r => r.ObtenerPorOrigenAsync(It.IsAny<string>(), It.IsAny<string>(), Ct)).ReturnsAsync((Solicitud?)null);
        repo.Setup(r => r.ObtenerEstudioActivoAsync("RADIOGRAFIA", Ct)).ReturnsAsync(Estudio());
        repo.Setup(r => r.InsertarAsync(It.IsAny<Solicitud>(), Ct)).ReturnsAsync(true);
        var handler = new CrearSolicitudEstudioHandler(repo.Object);
        var cmd = new CrearSolicitudEstudioCommand(" urg ", "11111111-1111-1111-1111-111111111111", " REF ",
            "22222222-2222-2222-2222-222222222222", " radiografia ", " urgente ",
            "33333333-3333-3333-3333-333333333333", " indicaciones ");
        var creada = await handler.Handle(cmd, Ct);
        Assert.True(creada.Nueva);
        Assert.Equal("SOLICITADA", creada.Estado);
        repo.Verify(r => r.ObtenerPorOrigenAsync("urgencias", "11111111-1111-1111-1111-111111111111", Ct), Times.Once);
        repo.Verify(r => r.InsertarAsync(It.Is<Solicitud>(s => s.Prioridad == "urgente" && s.Indicaciones == "indicaciones"), Ct), Times.Once);

        var existente = TestData.CrearSolicitudPersistida("PROGRAMADA");
        repo.Setup(r => r.ObtenerPorOrigenAsync("quirofano", It.IsAny<string>(), Ct)).ReturnsAsync(existente);
        var repetida = await handler.Handle(cmd with { ModuloOrigen = "QX" }, Ct);
        Assert.False(repetida.Nueva);
        Assert.Equal("PROGRAMADA", repetida.Estado);
    }
    private async Task CrearSolicitud_RechazaEntradasInvalidas(string campo, string mensaje)
    {
        var repo = new Mock<ISolicitudRepository>();
        var handler = new CrearSolicitudEstudioHandler(repo.Object);
        var cmd = CrearCommand() with
        {
            ModuloOrigen = campo == "modulo" ? "XXX" : "URG",
            ClaveOrigen = campo == "guid" ? "mal" : "11111111-1111-1111-1111-111111111111",
            Prioridad = campo == "prioridad" ? "BAJA" : "NORMAL"
        };
        var ex = await Assert.ThrowsAsync<SolicitudInvalidaException>(() => handler.Handle(cmd, Ct));
        Assert.Equal(mensaje, ex.Message);
        repo.VerifyNoOtherCalls();
    }
    private async Task CrearSolicitud_CubreEstudioDuplicadoYCarreraConcurrente()
    {
        var repo = new Mock<ISolicitudRepository>();
        repo.Setup(r => r.ObtenerPorOrigenAsync(It.IsAny<string>(), It.IsAny<string>(), Ct)).ReturnsAsync((Solicitud?)null);
        repo.Setup(r => r.ObtenerEstudioActivoAsync(It.IsAny<string>(), Ct)).ReturnsAsync((EstudioCatalogo?)null);
        var handler = new CrearSolicitudEstudioHandler(repo.Object);
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => handler.Handle(CrearCommand(), Ct));

        repo.Setup(r => r.ObtenerEstudioActivoAsync(It.IsAny<string>(), Ct)).ReturnsAsync(Estudio());
        repo.Setup(r => r.InsertarAsync(It.IsAny<Solicitud>(), Ct)).ReturnsAsync(false);
        var solicitud = TestData.CrearSolicitudPersistida();
        repo.SetupSequence(r => r.ObtenerPorOrigenAsync(It.IsAny<string>(), It.IsAny<string>(), Ct))
            .ReturnsAsync((Solicitud?)null).ReturnsAsync(solicitud);
        var repetida = await handler.Handle(CrearCommand(), Ct);
        Assert.False(repetida.Nueva);
        repo.SetupSequence(r => r.ObtenerPorOrigenAsync(It.IsAny<string>(), It.IsAny<string>(), Ct))
            .ReturnsAsync((Solicitud?)null).ReturnsAsync((Solicitud?)null);
        await Assert.ThrowsAsync<InvalidOperationException>(() => handler.Handle(CrearCommand(), Ct));
    }
    private async Task CrearSolicitudRechazaFolioReferenciaDemasiadoLargo()
    {
        var repo = new Mock<ISolicitudRepository>();
        repo.Setup(r => r.ObtenerPorOrigenAsync(It.IsAny<string>(), It.IsAny<string>(), Ct)).ReturnsAsync((Solicitud?)null);
        repo.Setup(r => r.ObtenerEstudioActivoAsync("RX", Ct)).ReturnsAsync(Estudio());
        var cmd = CrearCommand() with { FolioReferencia = new string('F', 101) };
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => new CrearSolicitudEstudioHandler(repo.Object).Handle(cmd, Ct));
    }
    private async Task CrearSolicitud_ValidaCamposObligatorios(string? modulo, string mensaje)
    {
        var handler = new CrearSolicitudEstudioHandler(new Mock<ISolicitudRepository>().Object);
        var cmd = CrearCommand() with { ModuloOrigen = modulo, ClaveOrigen = modulo is null ? CrearCommand().ClaveOrigen : "bad" };
        Assert.Equal(mensaje, (await Assert.ThrowsAsync<SolicitudInvalidaException>(() => handler.Handle(cmd, Ct))).Message);
    }
    private async Task ProgramarSolicitud_ReservaYCalculaFin()
    {
        var repo = new Mock<ISolicitudRepository>();
        var solicitud = TestData.CrearSolicitudPersistida();
        repo.Setup(r => r.ObtenerPorFolioAsync("IMG-2026-000001", Ct)).ReturnsAsync(solicitud);
        repo.Setup(r => r.ObtenerDuracionEstudioAsync(7, Ct)).ReturnsAsync(30);
        repo.Setup(r => r.ReservarEquipoAsync(41, 1, It.IsAny<DateTime>(), It.IsAny<DateTime>(), Ct))
            .ReturnsAsync(new ResultadoReservarEquipo(EstadoReservaEquipo.Reservada, 5, "RX-1", "A"));
        var start = TestData.Future();
        var result = await new ProgramarSolicitudEstudioHandler(repo.Object)
            .Handle(new(" IMG-2026-000001 ", 1, start), Ct);
        Assert.Equal(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"), result.SolicitudId);
        Assert.Equal("IMG-2026-000001", result.FolioSolicitud);
        Assert.Equal("PROGRAMADA", result.Estado);
        Assert.Equal(5, result.AgendaId);
        Assert.Equal(1, result.EquipoId);
        Assert.Equal("RX-1", result.Equipo);
        Assert.Equal("A", result.Sala);
        Assert.Equal(start.UtcDateTime, result.Inicio.UtcDateTime);
        Assert.Equal(start.UtcDateTime.AddMinutes(30), result.Fin.UtcDateTime);
    }
    private async Task ProgramarSolicitud_MapeaConflictos(EstadoReservaEquipo estado, Type exceptionType)
    {
        var repo = new Mock<ISolicitudRepository>();
        repo.Setup(r => r.ObtenerPorFolioAsync(It.IsAny<string>(), Ct)).ReturnsAsync(TestData.CrearSolicitudPersistida());
        repo.Setup(r => r.ObtenerDuracionEstudioAsync(7, Ct)).ReturnsAsync(30);
        repo.Setup(r => r.ReservarEquipoAsync(41, 1, It.IsAny<DateTime>(), It.IsAny<DateTime>(), Ct))
            .ReturnsAsync(new ResultadoReservarEquipo(estado));
        var handler = new ProgramarSolicitudEstudioHandler(repo.Object);
        var act = () => handler.Handle(new("IMG-2026-000001", 1, TestData.Future()), Ct);
        var ex = await Record.ExceptionAsync(act);
        Assert.NotNull(ex);
        Assert.Equal(exceptionType, ex.GetType());
    }
    private async Task ProgramarSolicitud_ValidaCampos(string? folio, long equipoId, string mensaje)
    {
        var handler = new ProgramarSolicitudEstudioHandler(new Mock<ISolicitudRepository>().Object);
        Assert.Equal(mensaje, (await Assert.ThrowsAsync<SolicitudInvalidaException>(() =>
            handler.Handle(new(folio, equipoId, TestData.Future()), Ct))).Message);
    }
    private async Task ProgramarSolicitud_RechazaFechaVaciaPasadaEstadoYDuracion()
    {
        var handler = new ProgramarSolicitudEstudioHandler(new Mock<ISolicitudRepository>().Object);
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => handler.Handle(new("F", 1, default), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => handler.Handle(new("F", 1, DateTimeOffset.UtcNow.AddMinutes(-1)), Ct));
        var repo = new Mock<ISolicitudRepository>();
        repo.Setup(r => r.ObtenerPorFolioAsync("F", Ct)).ReturnsAsync((Solicitud?)null);
        await Assert.ThrowsAsync<SolicitudNoEncontradaException>(() => new ProgramarSolicitudEstudioHandler(repo.Object).Handle(new("F", 1, TestData.Future()), Ct));
        repo.Setup(r => r.ObtenerPorFolioAsync("F", Ct)).ReturnsAsync(TestData.CrearSolicitudPersistida("PROGRAMADA"));
        await Assert.ThrowsAsync<ProgramacionConflictException>(() => new ProgramarSolicitudEstudioHandler(repo.Object).Handle(new("F", 1, TestData.Future()), Ct));
        repo.Setup(r => r.ObtenerPorFolioAsync("F", Ct)).ReturnsAsync(TestData.CrearSolicitudPersistida());
        repo.Setup(r => r.ObtenerDuracionEstudioAsync(7, Ct)).ReturnsAsync((int?)null);
        await Assert.ThrowsAsync<InvalidOperationException>(() => new ProgramarSolicitudEstudioHandler(repo.Object).Handle(new("F", 1, TestData.Future()), Ct));
    }
    private async Task CatalogosNormalizanYValidanModalidad()
    {
        var repo = new Mock<ISolicitudRepository>();
        repo.Setup(r => r.ExisteModalidadActivaAsync("RX", Ct)).ReturnsAsync(true);
        repo.Setup(r => r.ListarEstudiosActivosAsync("RX", Ct)).ReturnsAsync(Array.Empty<EstudioProgramacionItem>());
        var estudios = await new ListarEstudiosActivosHandler(repo.Object).Handle(new(" rx "), Ct);
        Assert.Empty(estudios);
        repo.Setup(r => r.ExisteModalidadActivaAsync("CT", Ct)).ReturnsAsync(false);
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => new ListarEstudiosActivosHandler(repo.Object).Handle(new("CT"), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => new ListarEquiposPorModalidadHandler(repo.Object).Handle(new(" "), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => new ListarEquiposPorModalidadHandler(repo.Object).Handle(new("CT"), Ct));
        repo.Setup(r => r.ListarEquiposAsync("RX", true, Ct)).ReturnsAsync(Array.Empty<EquipoProgramacionItem>());
        Assert.Empty(await new ListarEquiposPorModalidadHandler(repo.Object).Handle(new("rx", true), Ct));
        repo.Setup(r => r.ListarEstudiosActivosAsync(null, Ct)).ReturnsAsync(Array.Empty<EstudioProgramacionItem>());
        Assert.Empty(await new ListarEstudiosActivosHandler(repo.Object).Handle(new(null), Ct));
    }
    private async Task ListarSolicitudesNormalizaFiltrosYPagina()
    {
        var repo = new Mock<ISolicitudRepository>();
        repo.Setup(r => r.ContarSolicitudesAsync("PROGRAMADA", "quirofano", "CRITICA", Ct)).ReturnsAsync(26);
        repo.Setup(r => r.ListarSolicitudesAsync("PROGRAMADA", "quirofano", "CRITICA", 25, 25, Ct))
            .ReturnsAsync(new[] { new SolicitudListadoDatos(Guid.NewGuid(), "F", "quirofano", "K", null, "p", "m", "RX", "critica", "programada", null, null, null, DateTime.UtcNow) });
        var result = await new ListarSolicitudesHandler(repo.Object).Handle(new(" programada ", " qx ", " critica ", 2, 25), Ct);
        Assert.Equal(2, result.TotalPaginas);
        Assert.Equal("QX", result.Solicitudes[0].ModuloOrigen);
        Assert.Equal("PROGRAMADA", result.Solicitudes[0].Estado);
        Assert.Equal("CRITICA", result.Solicitudes[0].Prioridad);
        repo.Setup(r => r.ContarSolicitudesAsync(null, null, null, Ct)).ReturnsAsync(0);
        repo.Setup(r => r.ListarSolicitudesAsync(null, null, null, 0, 25, Ct)).ReturnsAsync(Array.Empty<SolicitudListadoDatos>());
        Assert.Equal(0, (await new ListarSolicitudesHandler(repo.Object).Handle(new(null, null, null), Ct)).TotalPaginas);
    }
    private async Task ListarSolicitudesRechazaFiltrosInvalidos(int pagina, int tamano, string? estado, string? modulo, string? prioridad)
    {
        var handler = new ListarSolicitudesHandler(new Mock<ISolicitudRepository>().Object);
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => handler.Handle(new(estado, modulo, prioridad, pagina, tamano), Ct));
    }
    private async Task ConsultarSolicitudComponeReferenciasYFechaLocal()
    {
        var repo = new Mock<ISolicitudRepository>();
        var solicitud = TestData.CrearSolicitudPersistida("PROGRAMADA");
        repo.Setup(r => r.ObtenerPorFolioAsync("F", Ct)).ReturnsAsync(solicitud);
        repo.Setup(r => r.ObtenerPacienteReferenciaAsync(It.IsAny<Guid>(), Ct)).ReturnsAsync(new PacienteReferencia(Guid.NewGuid(), "EXP", "Paciente"));
        repo.Setup(r => r.ObtenerPersonalReferenciaAsync(It.IsAny<Guid>(), Ct)).ReturnsAsync(new PersonalReferencia(Guid.NewGuid(), "Medico"));
        repo.Setup(r => r.ObtenerCodigoEstudioAsync(7, Ct)).ReturnsAsync("RADIOGRAFIA");
        var atenciones = new Mock<IAtencionPacienteRepository>();
        atenciones.Setup(r => r.ObtenerPorSolicitudAsync(41, Ct)).ReturnsAsync((AtencionPacienteDatos?)null);
        var result = await new ConsultarSolicitudEstudioHandler(repo.Object, atenciones.Object).Handle(new("F"), Ct);
        Assert.Equal("URG", result!.ModuloOrigen);
        Assert.Equal("EXP", result.Paciente!.NumeroExpediente);
        Assert.Equal("Medico", result.MedicoSolicitanteNombre);
        Assert.Equal("RADIOGRAFIA", result.Estudio);
        Assert.Null(result.AtencionPaciente);
        Assert.Null(await new ConsultarSolicitudEstudioHandler(repo.Object, atenciones.Object).Handle(new("missing"), Ct));
        Assert.Equal("2026-01-01T06:00:00", FechaImagenologia.FormatearLocal(new DateTime(2026, 1, 1, 12, 0, 0)));
    }
    private async Task CancelarSolicitudDevuelveResultado(EstadoCancelacionSolicitud estado)
    {
        var repo = new Mock<ISolicitudRepository>();
        repo.Setup(r => r.CancelarSolicitudAsync("F", "Motivo", Ct)).ReturnsAsync(
            new ResultadoCancelarSolicitud(estado, Guid.Empty, "F", "Motivo", DateTime.UtcNow));
        var result = await new CancelarSolicitudEstudioHandler(repo.Object).Handle(new(" F ", " Motivo "), Ct);
        Assert.Equal(Guid.Empty, result.SolicitudId);
        Assert.Equal("F", result.FolioSolicitud);
        Assert.Equal("CANCELADA", result.Estado);
        Assert.Equal("Motivo", result.MotivoCancelacion);
        Assert.Equal(DateTimeKind.Utc, result.FechaActualizacion.UtcDateTime.Kind);
    }
    private async Task CancelarSolicitudMapeaErrores(EstadoCancelacionSolicitud estado, Type tipo)
    {
        var repo = new Mock<ISolicitudRepository>();
        repo.Setup(r => r.CancelarSolicitudAsync(It.IsAny<string>(), It.IsAny<string>(), Ct))
            .ReturnsAsync(new ResultadoCancelarSolicitud(estado));
        var ex = await Record.ExceptionAsync(() => new CancelarSolicitudEstudioHandler(repo.Object)
            .Handle(new("F", "Motivo"), Ct));
        Assert.Equal(tipo, ex!.GetType());
    }
    private async Task CancelarSolicitudValidaLongitudes()
    {
        var handler = new CancelarSolicitudEstudioHandler(new Mock<ISolicitudRepository>().Object);
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => handler.Handle(new(" ", "x"), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => handler.Handle(new("F", " "), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => handler.Handle(new(new string('f', 33), "x"), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => handler.Handle(new("F", new string('x', 2001)), Ct));
    }
    private async Task CambiarEstadoSolicitudRechazaYMapeaResultados()
    {
        var repo = new Mock<ISolicitudRepository>();
        var handler = new CambiarEstadoSolicitudHandler(repo.Object);
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => handler.Handle(new("F", "CANCELADA", "x"), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => handler.Handle(new("F", "RECHAZADA", " "), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => handler.Handle(new("F", "RECHAZADA", new string('x', 2001)), Ct));
        repo.Setup(r => r.CambiarEstadoSolicitudAsync("F", "RECHAZADA", "Duplicada", Ct)).ReturnsAsync(
            new ResultadoCambiarEstadoSolicitud(EstadoCambioSolicitud.Cambiada, Guid.Empty, "F", "RECHAZADA", "Duplicada", DateTime.UtcNow));
        var result = await handler.Handle(new(" F ", " rechazada ", " Duplicada "), Ct);
        Assert.Equal(Guid.Empty, result.SolicitudId);
        Assert.Equal("F", result.FolioSolicitud);
        Assert.Equal("RECHAZADA", result.Estado);
        Assert.Equal("Duplicada", result.MotivoRechazo);
        Assert.Equal(DateTimeKind.Utc, result.FechaActualizacion.UtcDateTime.Kind);
    }
    private async Task CambiarEstadoSolicitudRetornaIdempotente(EstadoCambioSolicitud estado)
    {
        var repo = new Mock<ISolicitudRepository>();
        repo.Setup(r => r.CambiarEstadoSolicitudAsync("F", "RECHAZADA", "x", Ct)).ReturnsAsync(
            new ResultadoCambiarEstadoSolicitud(estado, Guid.Empty, "F", "RECHAZADA", "x", DateTime.UtcNow));
        Assert.Equal("RECHAZADA", (await new CambiarEstadoSolicitudHandler(repo.Object).Handle(new("F", "RECHAZADA", "x"), Ct)).Estado);
    }
    private async Task CambiarEstadoSolicitudMapeaConflicto(EstadoCambioSolicitud estado, Type tipo)
    {
        var repo = new Mock<ISolicitudRepository>();
        repo.Setup(r => r.CambiarEstadoSolicitudAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), Ct))
            .ReturnsAsync(new ResultadoCambiarEstadoSolicitud(estado));
        var ex = await Record.ExceptionAsync(() => new CambiarEstadoSolicitudHandler(repo.Object).Handle(new("F", "RECHAZADA", "x"), Ct));
        Assert.Equal(tipo, ex!.GetType());
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => new CambiarEstadoSolicitudHandler(repo.Object).Handle(new(new string('x', 33), "RECHAZADA", "x"), Ct));
    }
    private async Task RegistrarRealizacionPersisteDatosYValidaEstado()
    {
        var repo = new Mock<ISolicitudRepository>();
        var solicitud = TestData.CrearSolicitudPersistida("PROGRAMADA");
        repo.Setup(r => r.ObtenerPorFolioAsync("F", Ct)).ReturnsAsync(solicitud);
        repo.Setup(r => r.RegistrarRealizacionAsync("F", "ACC", "1.2", "PACS", null, Ct)).ReturnsAsync(
            new ResultadoRegistrarRealizacion(EstadoRegistroRealizacion.Registrada, 6, DateTime.UtcNow));
        var result = await new RegistrarRealizacionEstudioHandler(repo.Object).Handle(new("F", " ACC ", " 1.2 ", " PACS ", "  "), Ct);
        Assert.Equal("REALIZADA", result.Estado);
        Assert.Equal(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"), result.SolicitudId);
        Assert.Equal("IMG-2026-000001", result.FolioSolicitud);
        Assert.Equal(6, result.EstudioRealizadoId);
        Assert.Equal("ACC", result.AccessionNumber);
        Assert.Equal("1.2", result.DicomStudyInstanceUid);
        Assert.Equal("PACS", result.PacsStudyId);
        repo.Setup(r => r.ObtenerPorFolioAsync("F", Ct)).ReturnsAsync(TestData.CrearSolicitudPersistida("REALIZADA"));
        await Assert.ThrowsAsync<RealizacionConflictException>(() => new RegistrarRealizacionEstudioHandler(repo.Object)
            .Handle(new("F", "ACC", "1.2", "PACS", null), Ct));
        await Assert.ThrowsAsync<SolicitudNoEncontradaException>(() => new RegistrarRealizacionEstudioHandler(repo.Object)
            .Handle(new("MISS", "ACC", "1.2", "PACS", null), Ct));
    }
    private async Task RegistrarRealizacionMapeaConflictos(EstadoRegistroRealizacion estado)
    {
        var repo = new Mock<ISolicitudRepository>();
        repo.Setup(r => r.ObtenerPorFolioAsync("F", Ct)).ReturnsAsync(TestData.CrearSolicitudPersistida("PROGRAMADA"));
        repo.Setup(r => r.RegistrarRealizacionAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), Ct))
            .ReturnsAsync(new ResultadoRegistrarRealizacion(estado));
        await Assert.ThrowsAnyAsync<Exception>(() => new RegistrarRealizacionEstudioHandler(repo.Object)
            .Handle(new("F", "A", "1.2", "P", null), Ct));
    }
    private async Task RegistrarInformeCreaInformeFirmadoYValidaDatos()
    {
        var repo = new Mock<ISolicitudRepository>();
        repo.Setup(r => r.ObtenerPorFolioAsync("F", Ct)).ReturnsAsync(TestData.CrearSolicitudPersistida("REALIZADA"));
        repo.Setup(r => r.RegistrarInformeAsync("F", It.IsAny<string>(), "hallazgos", "impresion", Ct))
            .ReturnsAsync(new ResultadoRegistrarInforme(EstadoRegistroInforme.Registrado, 3, 2, DateTime.UtcNow));
        var result = await new RegistrarInformeRadiologicoHandler(repo.Object).Handle(new("F", "33333333-3333-3333-3333-333333333333", " hallazgos ", " impresion "), Ct);
        Assert.Equal("INFORMADA", result.EstadoSolicitud);
        Assert.Equal(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"), result.SolicitudId);
        Assert.Equal("IMG-2026-000001", result.FolioSolicitud);
        Assert.Equal(3, result.InformeId);
        Assert.Equal("33333333-3333-3333-3333-333333333333", result.RadiologoUuid);
        Assert.Equal("hallazgos", result.Hallazgos);
        Assert.Equal("impresion", result.Impresion);
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => new RegistrarInformeRadiologicoHandler(repo.Object).Handle(new("F", "no-guid", "h", "i"), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => new RegistrarInformeRadiologicoHandler(repo.Object).Handle(new("F", "", "h", "i"), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => new RegistrarInformeRadiologicoHandler(repo.Object).Handle(new("F", "33333333-3333-3333-3333-333333333333", "", "i"), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => new RegistrarInformeRadiologicoHandler(repo.Object).Handle(new("F", "33333333-3333-3333-3333-333333333333", "h", ""), Ct));
    }
    private async Task RegistrarInformeMapeaErrores(EstadoRegistroInforme estado)
    {
        var repo = new Mock<ISolicitudRepository>();
        repo.Setup(r => r.ObtenerPorFolioAsync("F", Ct)).ReturnsAsync(TestData.CrearSolicitudPersistida("REALIZADA"));
        repo.Setup(r => r.RegistrarInformeAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), Ct))
            .ReturnsAsync(new ResultadoRegistrarInforme(estado));
        var ex = await Record.ExceptionAsync(() => new RegistrarInformeRadiologicoHandler(repo.Object)
            .Handle(new("F", "33333333-3333-3333-3333-333333333333", "h", "i"), Ct));
        Assert.Equal(estado == EstadoRegistroInforme.SolicitudNoEncontrada
            ? typeof(SolicitudNoEncontradaException)
            : typeof(InformeConflictException), ex!.GetType());
    }
    private async Task RegistrarAtencionGuardaMarcasYNormalizaOpcionales()
    {
        var repo = new Mock<IAtencionPacienteRepository>();
        var datos = new AtencionPacienteDatos(true, true, true, false, false, null, null, DateTime.UtcNow);
        repo.Setup(r => r.GuardarAsync("F", It.IsAny<AtencionPacienteEntrada>(), Ct))
            .ReturnsAsync(new ResultadoGuardarAtencionPaciente(EstadoGuardarAtencionPaciente.Guardada, datos));
        var result = await new RegistrarAtencionPacienteHandler(repo.Object).Handle(new(" F ", true, true, true, false, false, " ", null), Ct);
        Assert.True(result.IdentidadVerificada);
        Assert.True(result.PreparacionConfirmada);
        Assert.True(result.ExplicacionProporcionada);
        Assert.False(result.AsistenciaRequerida);
        Assert.False(result.AsistenciaProporcionada);
        Assert.Equal("F", result.FolioSolicitud);
        Assert.Null(result.Observaciones);
        Assert.Null(result.ResponsableId);
        Assert.Equal(DateTimeKind.Utc, result.ActualizadaEn.UtcDateTime.Kind);
        repo.Verify(r => r.GuardarAsync("F", It.Is<AtencionPacienteEntrada>(a => a.ResponsableId == null), Ct), Times.Once);
        repo.Setup(r => r.GuardarAsync(It.IsAny<string>(), It.IsAny<AtencionPacienteEntrada>(), Ct))
            .ReturnsAsync(new ResultadoGuardarAtencionPaciente(EstadoGuardarAtencionPaciente.SolicitudNoEncontrada));
        await Assert.ThrowsAsync<SolicitudNoEncontradaException>(() => new RegistrarAtencionPacienteHandler(repo.Object).Handle(new("F", false, false, false, false, false, null, null), Ct));
        repo.Setup(r => r.GuardarAsync(It.IsAny<string>(), It.IsAny<AtencionPacienteEntrada>(), Ct))
            .ReturnsAsync(new ResultadoGuardarAtencionPaciente(EstadoGuardarAtencionPaciente.SolicitudNoProgramada));
        await Assert.ThrowsAsync<AtencionPacienteConflictException>(() => new RegistrarAtencionPacienteHandler(repo.Object).Handle(new("F", false, false, false, false, false, null, null), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => new RegistrarAtencionPacienteHandler(repo.Object).Handle(new(" ", false, false, false, false, false, null, null), Ct));
    }
    private async Task CrearYActualizarEquipoValidanYMapeanEstados()
    {
        var repo = new Mock<IEquipoRepository>();
        var equipo = new EquipoGestionItem(1, "RX1", "Rayos X", "RX", "Radiografía", "A", "operativo");
        repo.Setup(r => r.ListarModalidadesAsync(Ct)).ReturnsAsync(new[] { new ModalidadEquipoItem("RX", "Radiografía") });
        Assert.Single(await new ListarModalidadesEquipoHandler(repo.Object).Handle(new(), Ct));
        repo.Setup(r => r.CrearAsync(It.IsAny<EquipoEdicion>(), Ct)).ReturnsAsync(new ResultadoEquipo(EstadoResultadoEquipo.Guardado, equipo));
        var created = await new CrearEquipoHandler(repo.Object).Handle(new(" rx1 ", " Rayos X ", " rx ", " A ", null), Ct);
        Assert.Equal("operativo", created.Estado);
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => new CrearEquipoHandler(repo.Object).Handle(new("", "n", "RX", null, null), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => new CrearEquipoHandler(repo.Object).Handle(new("x", "", "RX", null, null), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => new CrearEquipoHandler(repo.Object).Handle(new("x", "n", "", null, null), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => new CrearEquipoHandler(repo.Object).Handle(new("x", "n", "RX", new string('s', 81), null), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => new CrearEquipoHandler(repo.Object).Handle(new("x", "n", "RX", null, "desconocido"), Ct));
        repo.Setup(r => r.CrearAsync(It.IsAny<EquipoEdicion>(), Ct)).ReturnsAsync(new ResultadoEquipo(EstadoResultadoEquipo.ModalidadNoEncontrada));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => new CrearEquipoHandler(repo.Object).Handle(new("x", "n", "RX", null, null), Ct));
        repo.Setup(r => r.CrearAsync(It.IsAny<EquipoEdicion>(), Ct)).ReturnsAsync(new ResultadoEquipo(EstadoResultadoEquipo.CodigoDuplicado));
        await Assert.ThrowsAsync<EquipoConflictException>(() => new CrearEquipoHandler(repo.Object).Handle(new("x", "n", "RX", null, null), Ct));
        repo.Setup(r => r.ActualizarAsync(0, It.IsAny<EquipoEdicion>(), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => new ActualizarEquipoHandler(repo.Object).Handle(new(0, "x", "n", "RX", null, null), Ct));
        repo.Setup(r => r.ActualizarAsync(1, It.IsAny<EquipoEdicion>(), Ct)).ReturnsAsync(new ResultadoEquipo(EstadoResultadoEquipo.NoEncontrado));
        await Assert.ThrowsAsync<EquipoGestionNoEncontradoException>(() => new ActualizarEquipoHandler(repo.Object).Handle(new(1, "x", "n", "RX", null, null), Ct));
        repo.Setup(r => r.ActualizarAsync(1, It.IsAny<EquipoEdicion>(), Ct)).ReturnsAsync(new ResultadoEquipo(EstadoResultadoEquipo.Guardado, equipo));
        Assert.Equal(equipo.Codigo, (await new ActualizarEquipoHandler(repo.Object).Handle(new(1, "x", "n", "RX", null, null), Ct)).Codigo);
    }
    private async Task MantenimientoEquipoCubreCrearListarYActualizar()
    {
        var repo = new Mock<IMantenimientoEquipoRepository>();
        var item = new MantenimientoProgramado(1, 2, "RX", "preventivo", "programado", DateTime.UtcNow, DateTime.UtcNow.AddHours(1), null, null);
        var inicio = TestData.Future();
        repo.Setup(r => r.CrearAsync(2, "preventivo", It.IsAny<DateTime>(), It.IsAny<DateTime>(), null, null, Ct))
            .ReturnsAsync(new ResultadoCrearMantenimiento(EstadoCrearMantenimiento.Creado, item));
        Assert.Equal(item, await new CrearMantenimientoEquipoHandler(repo.Object).Handle(new(2, " PREVENTIVO ", inicio, inicio.AddHours(1), " ", null), Ct));
        var crear = new CrearMantenimientoEquipoHandler(repo.Object);
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => crear.Handle(new(0, "preventivo", inicio, inicio.AddHours(1), null, null), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => crear.Handle(new(1, "otro", inicio, inicio.AddHours(1), null, null), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => crear.Handle(new(1, "preventivo", default, inicio, null, null), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => crear.Handle(new(1, "preventivo", DateTimeOffset.UtcNow.AddMinutes(-1), inicio, null, null), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => crear.Handle(new(1, "preventivo", inicio, inicio, null, null), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => crear.Handle(new(1, "preventivo", inicio, inicio.AddHours(1), new string('x', 4001), null), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => crear.Handle(new(1, "preventivo", inicio, inicio.AddHours(1), null, new string('x', 101)), Ct));
        foreach (var state in new[] { EstadoCrearMantenimiento.EquipoNoEncontrado, EstadoCrearMantenimiento.EquipoNoOperativo, EstadoCrearMantenimiento.PeriodoOcupado })
        {
            repo.Setup(r => r.CrearAsync(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<string>(), It.IsAny<string>(), Ct))
                .ReturnsAsync(new ResultadoCrearMantenimiento(state));
            await Assert.ThrowsAnyAsync<Exception>(() => crear.Handle(new(1, "revision", TestData.Future(), TestData.Future(90), null, null), Ct));
        }

        var listar = new ListarMantenimientosEquipoHandler(repo.Object);
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => listar.Handle(new(0), Ct));
        repo.Setup(r => r.ListarAsync(1, Ct)).ReturnsAsync(new ResultadoConsultarMantenimientos(EstadoConsultarMantenimientos.EquipoNoEncontrado, Array.Empty<MantenimientoProgramado>()));
        await Assert.ThrowsAsync<EquipoNoEncontradoException>(() => listar.Handle(new(1), Ct));
        repo.Setup(r => r.ListarAsync(1, Ct)).ReturnsAsync(new ResultadoConsultarMantenimientos(EstadoConsultarMantenimientos.EquipoEncontrado, new[] { item }));
        Assert.Single(await listar.Handle(new(1), Ct));

        var cambiar = new CambiarEstadoMantenimientoHandler(repo.Object);
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => cambiar.Handle(new(0, 1, "cancelado"), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => cambiar.Handle(new(1, 0, "cancelado"), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => cambiar.Handle(new(1, 1, "iniciado"), Ct));
        foreach (var state in new[] { EstadoActualizarMantenimiento.EquipoNoEncontrado, EstadoActualizarMantenimiento.MantenimientoNoEncontrado, EstadoActualizarMantenimiento.EstadoNoPermitido })
        {
            repo.Setup(r => r.CambiarEstadoAsync(1, 1, "cancelado", Ct)).ReturnsAsync(new ResultadoActualizarMantenimiento(state));
            await Assert.ThrowsAnyAsync<Exception>(() => cambiar.Handle(new(1, 1, "cancelado"), Ct));
        }
        repo.Setup(r => r.CambiarEstadoAsync(1, 1, "completado", Ct)).ReturnsAsync(new ResultadoActualizarMantenimiento(EstadoActualizarMantenimiento.Actualizado, item));
        Assert.Equal(item, await cambiar.Handle(new(1, 1, " COMPLETADO "), Ct));
    }
    private async Task EnviarResultadoAExpedienteValidaYConstruyeDocumento()
    {
        var repo = new Mock<ISolicitudRepository>();
        var solicitud = TestData.CrearSolicitudPersistida("INFORMADA");
        repo.Setup(r => r.ObtenerPorFolioAsync("F", Ct)).ReturnsAsync(solicitud);
        repo.Setup(r => r.ObtenerInformeAsync(41, Ct)).ReturnsAsync(new InformeConsultado(4, "33333333-3333-3333-3333-333333333333", "hallazgos", "impresion", "2026-01-01T12:00:00Z", true));
        repo.Setup(r => r.ObtenerRealizacionAsync(41, Ct)).ReturnsAsync(new RealizacionConsultada("ACC", "1.2", "PACS", "2026-01-01"));
        repo.Setup(r => r.ObtenerNombreEstudioAsync(7, Ct)).ReturnsAsync("Radiografía");
        var client = new Mock<IExpedienteDocumentosClient>();
        client.Setup(c => c.EnviarAsync(It.IsAny<DocumentoAdjuntoExpediente>(), Ct)).ReturnsAsync(new RespuestaDocumentoExpediente("DOC-1", "RECIBIDO", false));
        var result = await new EnviarResultadoExpedienteHandler(repo.Object, client.Object).Handle(new(" F "), Ct);
        Assert.Equal("DOC-1", result.FolioDocumento);
        client.Verify(c => c.EnviarAsync(It.Is<DocumentoAdjuntoExpediente>(d => d.Titulo == "Radiografía" && d.ReferenciaImagenes.DicomStudyInstanceUid == "1.2"), Ct), Times.Once);
        var handler = new EnviarResultadoExpedienteHandler(repo.Object, client.Object);
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => handler.Handle(new(" "), Ct));
        repo.Setup(r => r.ObtenerPorFolioAsync("M", Ct)).ReturnsAsync((Solicitud?)null);
        await Assert.ThrowsAsync<SolicitudNoEncontradaException>(() => handler.Handle(new("M"), Ct));
        repo.Setup(r => r.ObtenerPorFolioAsync("S", Ct)).ReturnsAsync(TestData.CrearSolicitudPersistida("REALIZADA", "S"));
        await Assert.ThrowsAsync<EnvioExpedienteConflictException>(() => handler.Handle(new("S"), Ct));
        repo.Setup(r => r.ObtenerPorFolioAsync("F", Ct)).ReturnsAsync(solicitud);
        repo.Setup(r => r.ObtenerInformeAsync(41, Ct)).ReturnsAsync((InformeConsultado?)null);
        await Assert.ThrowsAsync<EnvioExpedienteConflictException>(() => handler.Handle(new("F"), Ct));
        repo.Setup(r => r.ObtenerInformeAsync(41, Ct)).ReturnsAsync(new InformeConsultado(4, "invalid", "h", "i", "not-a-date", true));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => handler.Handle(new("F"), Ct));
        repo.Setup(r => r.ObtenerInformeAsync(41, Ct)).ReturnsAsync(new InformeConsultado(4, "33333333-3333-3333-3333-333333333333", "h", "i", "not-a-date", true));
        var invalidPatient = TestData.CrearSolicitudPersistida("INFORMADA", "P");
        TestData.Set(invalidPatient, nameof(Solicitud.PacienteIdExterno), "invalid");
        repo.Setup(r => r.ObtenerPorFolioAsync("P", Ct)).ReturnsAsync(invalidPatient);
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => handler.Handle(new("P"), Ct));
    }
    private async Task ListarReferenciasYHealthDeleganAlRepositorio()
    {
        var repo = new Mock<ISolicitudRepository>();
        repo.Setup(r => r.ListarPacientesReferenciaAsync(Ct)).ReturnsAsync(new[] { new PacienteReferencia(Guid.Empty, "E", "Paciente") });
        repo.Setup(r => r.ListarPersonalReferenciaAsync(Ct)).ReturnsAsync(new[] { new PersonalReferencia(Guid.Empty, "Personal") });
        Assert.Equal("Paciente", Assert.Single(await new ListarPacientesReferenciaHandler(repo.Object).Handle(new(), Ct)).NombreCompleto);
        Assert.Equal("Personal", Assert.Single(await new ListarPersonalReferenciaHandler(repo.Object).Handle(new(), Ct)).NombreCompleto);
        var health = new Mock<IDatabaseHealthRepository>();
        health.Setup(h => h.CanConnectAsync(Ct)).ReturnsAsync(true);
        Assert.True(await new ConsultarEstadoBaseDatosHandler(health.Object).Handle(new(), Ct));
    }
    private void AddApplicationRegistraMediatr()
    {
        var services = new ServiceCollection();
        Assert.Same(services, services.AddApplication());
        Assert.NotEmpty(services);
    }
    private async Task ListarSolicitudesMapeaTodosLosEstadosYModulos()
    {
        var states = new[] { "recibida", "solicitada", "devuelta", "rechazada", "programada", "en_proceso", "en_sala", "realizada", "resultado_disponible", "informada", "cancelada", "nuevo" };
        var modules = new[] { "urgencias", "piso_hospitalario", "quirofano", "consulta_externa", "externo" };
        var rows = states.Select((state, i) => new SolicitudListadoDatos(Guid.NewGuid(), $"F{i}", modules[i % modules.Length], "K", null,
            "p", "m", "RX", "normal", state, null, null, null, DateTime.UtcNow)).ToArray();
        var repo = new Mock<ISolicitudRepository>();
        repo.Setup(r => r.ContarSolicitudesAsync(null, null, null, Ct)).ReturnsAsync(rows.Length);
        repo.Setup(r => r.ListarSolicitudesAsync(null, null, null, 0, 25, Ct)).ReturnsAsync(rows);
        var result = await new ListarSolicitudesHandler(repo.Object).Handle(new(null, null, null), Ct);
        Assert.Equal("SOLICITADA", result.Solicitudes[0].Estado);
        Assert.Equal("RECHAZADA", result.Solicitudes[2].Estado);
        Assert.Equal("EN_SALA", result.Solicitudes[5].Estado);
        Assert.Equal("REALIZADA", result.Solicitudes[7].Estado);
        Assert.Equal("INFORMADA", result.Solicitudes[8].Estado);
        Assert.Equal("NUEVO", result.Solicitudes[^1].Estado);
        Assert.Equal(new[] { "URG", "HOS", "QX", "CE", "EXTERNO" }, result.Solicitudes.Take(5).Select(s => s.ModuloOrigen));
    }
    private async Task ConsultarSolicitudManejaReferenciasInvalidasYDatosOpcionalesAusentes()
    {
        var repo = new Mock<ISolicitudRepository>();
        var solicitud = TestData.CrearSolicitudPersistida();
        TestData.Set(solicitud, nameof(Solicitud.PacienteIdExterno), "sin-uuid");
        TestData.Set(solicitud, nameof(Solicitud.MedicoSolicitanteId), "sin-uuid");
        repo.Setup(r => r.ObtenerPorFolioAsync("F", Ct)).ReturnsAsync(solicitud);
        repo.Setup(r => r.ObtenerCodigoEstudioAsync(7, Ct)).ReturnsAsync((string?)null);
        var atencion = new AtencionPacienteDatos(true, false, false, false, false, "nota", "responsable", DateTime.UtcNow);
        var atenciones = new Mock<IAtencionPacienteRepository>();
        atenciones.Setup(r => r.ObtenerPorSolicitudAsync(41, Ct)).ReturnsAsync(atencion);
        var result = await new ConsultarSolicitudEstudioHandler(repo.Object, atenciones.Object).Handle(new("F"), Ct);
        Assert.Null(result!.Paciente);
        Assert.Null(result.MedicoSolicitanteNombre);
        Assert.Equal(string.Empty, result.Estudio);
        Assert.Equal(atencion, result.AtencionPaciente);
        Assert.Equal("URG", result.ModuloOrigen);
    }
    private async Task ValidacionesDeCancelacionYRechazoCubrenObligatoriosYLimites()
    {
        var cancel = new CancelarSolicitudEstudioHandler(new Mock<ISolicitudRepository>().Object);
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => cancel.Handle(new(new string('x', 33), "x"), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => cancel.Handle(new("F", new string('x', 2001)), Ct));
        var reject = new CambiarEstadoSolicitudHandler(new Mock<ISolicitudRepository>().Object);
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => reject.Handle(new(" ", "RECHAZADA", "x"), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => reject.Handle(new(new string('x', 33), "RECHAZADA", "x"), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => reject.Handle(new("F", "RECHAZADA", new string('x', 2001)), Ct));
    }
    private async Task DatosObligatoriosDeRealizacionEInformeRechazanEspaciosYLargos()
    {
        var repo = new Mock<ISolicitudRepository>();
        var realizar = new RegistrarRealizacionEstudioHandler(repo.Object);
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => realizar.Handle(new(" ", "A", "1.2", "P", null), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => realizar.Handle(new("F", " ", "1.2", "P", null), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => realizar.Handle(new("F", new string('A', 81), "1.2", "P", null), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => realizar.Handle(new("F", "A", " ", "P", null), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => realizar.Handle(new("F", "A", new string('1', 129), "P", null), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => realizar.Handle(new("F", "A", "1.2", " ", null), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => realizar.Handle(new("F", "A", "1.2", new string('P', 129), null), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => realizar.Handle(new("F", "A", "1.2", "P", new string('o', 4001)), Ct));
        var informe = new RegistrarInformeRadiologicoHandler(repo.Object);
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => informe.Handle(new(new string('f', 33), "33333333-3333-3333-3333-333333333333", "h", "i"), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => informe.Handle(new("F", "33333333-3333-3333-3333-333333333333", new string('h', 20001), "i"), Ct));
        await Assert.ThrowsAsync<SolicitudInvalidaException>(() => informe.Handle(new("F", "33333333-3333-3333-3333-333333333333", "h", new string('i', 10001)), Ct));
    }

    [Fact]
    public async Task CrearSolicitud_CubreAltaIdempotenciaYValidaciones()
    {
        await CrearSolicitud_GuardaNormalizaYRecuperaIdempotencia();
        await CrearSolicitud_CubreEstudioDuplicadoYCarreraConcurrente();
        await CrearSolicitudRechazaFolioReferenciaDemasiadoLargo();
        foreach (var (campo, mensaje) in new[]
        {
            ("modulo", "moduloOrigen debe ser URG, HOS, QX o CE."),
            ("guid", "claveOrigen debe ser un UUID válido."),
            ("prioridad", "prioridad debe ser NORMAL, URGENTE o CRITICA.")
        }) await CrearSolicitud_RechazaEntradasInvalidas(campo, mensaje);
        await CrearSolicitud_ValidaCamposObligatorios(null, "moduloOrigen es obligatorio.");
        await CrearSolicitud_ValidaCamposObligatorios("URG", "claveOrigen debe ser un UUID válido.");
    }

    [Fact]
    public async Task ProgramarSolicitud_CubreReservaValidacionesYConflictos()
    {
        await ProgramarSolicitud_ReservaYCalculaFin();
        foreach (var (estado, tipo) in new[]
        {
            (EstadoReservaEquipo.SolicitudNoEncontrada, typeof(SolicitudNoEncontradaException)),
            (EstadoReservaEquipo.EquipoNoEncontrado, typeof(EquipoNoEncontradoException)),
            (EstadoReservaEquipo.SolicitudNoProgramable, typeof(ProgramacionConflictException)),
            (EstadoReservaEquipo.EquipoNoOperativo, typeof(ProgramacionConflictException)),
            (EstadoReservaEquipo.ModalidadIncompatible, typeof(ProgramacionConflictException)),
            (EstadoReservaEquipo.EquipoEnMantenimiento, typeof(ProgramacionConflictException)),
            (EstadoReservaEquipo.HorarioOcupado, typeof(ProgramacionConflictException))
        }) await ProgramarSolicitud_MapeaConflictos(estado, tipo);
        await ProgramarSolicitud_ValidaCampos(null, 1, "folioSolicitud es obligatorio.");
        await ProgramarSolicitud_ValidaCampos("IMG-1", 0, "equipoId debe ser mayor que cero.");
        await ProgramarSolicitud_RechazaFechaVaciaPasadaEstadoYDuracion();
    }

    [Fact]
    public async Task ConsultasYCatalogos_CubrenFiltrosYMapeos()
    {
        await CatalogosNormalizanYValidanModalidad();
        await ListarSolicitudesNormalizaFiltrosYPagina();
        foreach (var args in new (int Pagina, int Tamano, string? Estado, string? Modulo, string? Prioridad)[]
        {
            (0, 25, null, null, null), (1000001, 25, null, null, null),
            (1, 0, null, null, null), (1, 101, null, null, null),
            (1, 25, "MAL", null, null), (1, 25, null, "MAL", null),
            (1, 25, null, null, "MAL")
        }) await ListarSolicitudesRechazaFiltrosInvalidos(args.Pagina, args.Tamano, args.Estado, args.Modulo, args.Prioridad);
        await ListarSolicitudesMapeaTodosLosEstadosYModulos();
    }

    [Fact]
    public async Task ConsultarSolicitud_ComponeDetalleYReferenciasOpcionales()
    {
        await ConsultarSolicitudComponeReferenciasYFechaLocal();
        await ConsultarSolicitudManejaReferenciasInvalidasYDatosOpcionalesAusentes();
    }

    [Fact]
    public async Task CancelarSolicitud_CubreResultadosYValidaciones()
    {
        await CancelarSolicitudDevuelveResultado(EstadoCancelacionSolicitud.Cancelada);
        await CancelarSolicitudDevuelveResultado(EstadoCancelacionSolicitud.YaCancelada);
        foreach (var (estado, tipo) in new[]
        {
            (EstadoCancelacionSolicitud.SolicitudNoEncontrada, typeof(SolicitudNoEncontradaException)),
            (EstadoCancelacionSolicitud.EstadoNoCancelable, typeof(CancelacionConflictException)),
            (EstadoCancelacionSolicitud.AgendaNoEncontrada, typeof(CancelacionConflictException))
        }) await CancelarSolicitudMapeaErrores(estado, tipo);
        await CancelarSolicitudValidaLongitudes();
        await ValidacionesDeCancelacionYRechazoCubrenObligatoriosYLimites();
    }

    [Fact]
    public async Task CambiarEstado_CubreRechazoYConflictos()
    {
        await CambiarEstadoSolicitudRechazaYMapeaResultados();
        await CambiarEstadoSolicitudRetornaIdempotente(EstadoCambioSolicitud.Cambiada);
        await CambiarEstadoSolicitudRetornaIdempotente(EstadoCambioSolicitud.YaEstabaEnEseEstado);
        await CambiarEstadoSolicitudMapeaConflicto(EstadoCambioSolicitud.SolicitudNoEncontrada, typeof(SolicitudNoEncontradaException));
        await CambiarEstadoSolicitudMapeaConflicto(EstadoCambioSolicitud.TransicionNoPermitida, typeof(CambioEstadoSolicitudConflictException));
    }

    [Fact]
    public async Task RealizacionEInforme_CubrenRegistroYErrores()
    {
        await RegistrarRealizacionPersisteDatosYValidaEstado();
        foreach (var estado in new[] { EstadoRegistroRealizacion.SolicitudNoEncontrada, EstadoRegistroRealizacion.SolicitudNoProgramada,
                     EstadoRegistroRealizacion.YaRealizada, EstadoRegistroRealizacion.ReferenciaDuplicada,
                     EstadoRegistroRealizacion.AgendaNoEncontrada })
            await RegistrarRealizacionMapeaConflictos(estado);
        await RegistrarInformeCreaInformeFirmadoYValidaDatos();
        foreach (var estado in new[] { EstadoRegistroInforme.SolicitudNoEncontrada, EstadoRegistroInforme.EstadoNoRealizado,
                     EstadoRegistroInforme.RealizacionNoEncontrada, EstadoRegistroInforme.YaInformada })
            await RegistrarInformeMapeaErrores(estado);
        await DatosObligatoriosDeRealizacionEInformeRechazanEspaciosYLargos();
    }

    [Fact]
    public async Task AtencionPaciente_CubreGuardadoYEstadosDeError()
    {
        await RegistrarAtencionGuardaMarcasYNormalizaOpcionales();
    }

    [Fact]
    public async Task EquiposYMantenimientos_CubrenGestionYValidaciones()
    {
        await CrearYActualizarEquipoValidanYMapeanEstados();
        await MantenimientoEquipoCubreCrearListarYActualizar();
    }

    [Fact]
    public async Task Expediente_ConstruyeDocumentoYValidaPrecondiciones()
    {
        await EnviarResultadoAExpedienteValidaYConstruyeDocumento();
    }

    [Fact]
    public async Task Dependencias_ListasReferenciasYRegistraMediatr()
    {
        await ListarReferenciasYHealthDeleganAlRepositorio();
        AddApplicationRegistraMediatr();
    }

    private static CrearSolicitudEstudioCommand CrearCommand() => new("URG", "11111111-1111-1111-1111-111111111111", "REF",
        "22222222-2222-2222-2222-222222222222", "RX", "NORMAL", "33333333-3333-3333-3333-333333333333", null);
}





