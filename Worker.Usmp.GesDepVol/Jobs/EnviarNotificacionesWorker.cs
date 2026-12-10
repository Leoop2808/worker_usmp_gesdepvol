using Microsoft.Extensions.Options;
using Worker.Usmp.GesDepVol.Common;
using Worker.Usmp.GesDepVol.Service.Contrato;

namespace Worker.Usmp.GesDepVol.Jobs
{
    /// <summary>
    /// Envía los correos encolados en gdv_notificacion (la API y los SPs solo encolan).
    /// Es un BackgroundService con sondeo cada N segundos y no un job de Hangfire porque
    /// Hangfire no baja de 1 minuto y el OTP de recuperación de clave debe llegar en segundos.
    /// </summary>
    public class EnviarNotificacionesWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly NotificacionesSettings _cfg;
        private readonly ILogger<EnviarNotificacionesWorker> _logger;

        public EnviarNotificacionesWorker(
            IServiceScopeFactory scopeFactory,
            IOptions<NotificacionesSettings> cfg,
            ILogger<EnviarNotificacionesWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _cfg          = cfg.Value;
            _logger       = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var intervalo = TimeSpan.FromSeconds(Math.Max(1, _cfg.IntervaloSegundos));
            _logger.LogInformation("Envío de notificaciones iniciado (cada {Seg}s, lote {Lote}).", intervalo.TotalSeconds, _cfg.Lote);

            while (!stoppingToken.IsCancellationRequested)
            {
                var procesadas = 0;
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var service = scope.ServiceProvider.GetRequiredService<INotificacionWorkerService>();
                    procesadas = await service.ProcesarLoteAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    // P.ej. BD caída: se reintenta en el siguiente ciclo sin tumbar el servicio.
                    _logger.LogError(ex, "Error procesando la cola de notificaciones.");
                }

                // Si el lote vino lleno puede haber más: seguir sin esperar.
                if (procesadas < _cfg.Lote)
                {
                    try { await Task.Delay(intervalo, stoppingToken); }
                    catch (OperationCanceledException) { break; }
                }
            }
        }
    }
}
