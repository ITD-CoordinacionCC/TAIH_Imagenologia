using System.Reflection;
using TAIH_Imagenologia.Domain.Solicitudes;

namespace TAIH_Imagenologia.Test;

internal static class TestData
{
    public static Solicitud CrearSolicitudPersistida(string estado = "SOLICITADA", string folio = "IMG-2026-000001")
    {
        var solicitud = new Solicitud(
            "urgencias", "11111111-1111-1111-1111-111111111111", "REF-1",
            "22222222-2222-2222-2222-222222222222",
            "33333333-3333-3333-3333-333333333333", 7, 2, "normal");
        Set(solicitud, nameof(TAIH_Imagenologia.Domain.Solicitudes.Solicitud.Id), 41L);
        Set(solicitud, nameof(TAIH_Imagenologia.Domain.Solicitudes.Solicitud.SolicitudUuid), Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"));
        Set(solicitud, nameof(TAIH_Imagenologia.Domain.Solicitudes.Solicitud.FolioSolicitud), folio);
        if (estado is "PROGRAMADA" or "REALIZADA" or "INFORMADA") solicitud.Programar();
        if (estado is "REALIZADA" or "INFORMADA") solicitud.MarcarRealizada();
        if (estado == "INFORMADA") solicitud.MarcarInformada(DateTime.UtcNow);
        if (estado == "RECHAZADA") solicitud.Rechazar("No procede");
        if (estado == "CANCELADA") solicitud.Cancelar("Cancelada");
        return solicitud;
    }

    public static void Set<T>(object target, string property, T value) =>
        target.GetType().GetProperty(property, BindingFlags.Instance | BindingFlags.Public)!
            .SetValue(target, value);

    public static DateTimeOffset Future(int minutes = 60) => DateTimeOffset.UtcNow.AddMinutes(minutes);
}
