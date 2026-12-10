using Worker.Usmp.GesDepVol.Repository.Contrato;
using Worker.Usmp.GesDepVol.Service.Contrato;

namespace Worker.Usmp.GesDepVol.Service.Implementacion
{
    public class InscripcionWorkerService : IInscripcionWorkerService
    {
        private readonly IInscripcionWorkerRepository _repository;
        private readonly ILogger<InscripcionWorkerService> _logger;

        public InscripcionWorkerService(
            IInscripcionWorkerRepository repository,
            ILogger<InscripcionWorkerService> logger)
        {
            _repository = repository;
            _logger     = logger;
        }

        public Task ProcesarVencidasAsync()
        {
            var afectados = _repository.ProcesarVencidas();

            if (afectados > 0)
                _logger.LogInformation(
                    "Inscripciones vencidas procesadas: {Afectados} equipo(s) descalificado(s).",
                    afectados);

            return Task.CompletedTask;
        }
    }
}
