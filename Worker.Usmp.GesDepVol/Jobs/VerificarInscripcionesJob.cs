using Worker.Usmp.GesDepVol.Service.Contrato;

namespace Worker.Usmp.GesDepVol.Jobs
{
    public class VerificarInscripcionesJob
    {
        private readonly IInscripcionWorkerService _service;
        private readonly ILogger<VerificarInscripcionesJob> _logger;

        public VerificarInscripcionesJob(
            IInscripcionWorkerService service,
            ILogger<VerificarInscripcionesJob> logger)
        {
            _service = service;
            _logger  = logger;
        }

        public async Task EjecutarAsync()
        {
            _logger.LogDebug("Job VerificarInscripciones iniciado.");
            await _service.ProcesarVencidasAsync();
            _logger.LogDebug("Job VerificarInscripciones finalizado.");
        }
    }
}
