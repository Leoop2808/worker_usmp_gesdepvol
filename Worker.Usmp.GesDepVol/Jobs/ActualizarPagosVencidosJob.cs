using Worker.Usmp.GesDepVol.Service.Contrato;

namespace Worker.Usmp.GesDepVol.Jobs
{
    /// <summary>
    /// Fase 4: una vez al día pasa a VENCIDO los cargos de jugadoras cuyo vencimiento ya pasó
    /// y encola el aviso por correo (lo envía EnviarNotificacionesWorker).
    /// </summary>
    public class ActualizarPagosVencidosJob
    {
        private readonly IPagoWorkerService _service;
        private readonly ILogger<ActualizarPagosVencidosJob> _logger;

        public ActualizarPagosVencidosJob(IPagoWorkerService service, ILogger<ActualizarPagosVencidosJob> logger)
        {
            _service = service;
            _logger  = logger;
        }

        public async Task EjecutarAsync()
        {
            _logger.LogDebug("Job ActualizarPagosVencidos iniciado.");
            await _service.ActualizarVencidosAsync();
            _logger.LogDebug("Job ActualizarPagosVencidos finalizado.");
        }
    }
}
