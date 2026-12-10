using Worker.Usmp.GesDepVol.Data;

namespace Worker.Usmp.GesDepVol.Repository.Contrato
{
    public interface INotificacionWorkerRepository
    {
        Task<List<NotificacionPendiente>> TomarPendientesAsync(int lote, CancellationToken ct);
        Task RegistrarResultadoAsync(int idNotificacion, bool enviado, string? error, int maxIntentos, CancellationToken ct);
    }
}
