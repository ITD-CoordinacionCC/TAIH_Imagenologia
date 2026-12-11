namespace TAIH_Imagenologia.Application.Health;

public interface IDatabaseHealthRepository
{
    Task<bool> CanConnectAsync(CancellationToken cancellationToken);
}
