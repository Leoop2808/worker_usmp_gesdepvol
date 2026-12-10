using Worker.Usmp.GesDepVol.Data;
using Worker.Usmp.GesDepVol.Repository.Contrato;

namespace Worker.Usmp.GesDepVol.Repository.Implementacion
{
    public class NotificacionWorkerRepository : INotificacionWorkerRepository
    {
        private readonly GesDepVolWorkerDbContext _db;

        public NotificacionWorkerRepository(GesDepVolWorkerDbContext db)
        {
            _db = db;
        }

        public Task<List<NotificacionPendiente>> TomarPendientesAsync(int lote, CancellationToken ct)
            => _db.NotificacionesTomarAsync(lote, ct);

        public Task RegistrarResultadoAsync(int idNotificacion, bool enviado, string? error, int maxIntentos, CancellationToken ct)
            => _db.NotificacionResultadoAsync(idNotificacion, enviado, error, maxIntentos, ct);
    }
}
