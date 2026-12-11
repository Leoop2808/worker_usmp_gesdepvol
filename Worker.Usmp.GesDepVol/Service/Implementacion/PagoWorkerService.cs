using Worker.Usmp.GesDepVol.Repository.Contrato;
using Worker.Usmp.GesDepVol.Service.Contrato;

namespace Worker.Usmp.GesDepVol.Service.Implementacion
{
    public class PagoWorkerService : IPagoWorkerService
    {
        private readonly IPagoWorkerRepository _repository;
        private readonly ILogger<PagoWorkerService> _logger;

        public PagoWorkerService(IPagoWorkerRepository repository, ILogger<PagoWorkerService> logger)
        {
            _repository = repository;
            _logger     = logger;
        }

        public Task ActualizarVencidosAsync()
        {
            var vencidos = _repository.ActualizarVencidos();
            if (vencidos > 0)
                _logger.LogInformation("Cargos vencidos: {Vencidos} pasaron a VENCIDO (aviso por correo encolado).", vencidos);
            return Task.CompletedTask;
        }
    }
}
