using Microsoft.Extensions.Options;
using Worker.Usmp.GesDepVol.Common;
using Worker.Usmp.GesDepVol.Notificaciones;
using Worker.Usmp.GesDepVol.Repository.Contrato;
using Worker.Usmp.GesDepVol.Service.Contrato;

namespace Worker.Usmp.GesDepVol.Service.Implementacion
{
    public class NotificacionWorkerService : INotificacionWorkerService
    {
        private readonly INotificacionWorkerRepository _repository;
        private readonly IEmailSender _emailSender;
        private readonly NotificacionesSettings _cfg;
        private readonly ILogger<NotificacionWorkerService> _logger;

        public NotificacionWorkerService(
            INotificacionWorkerRepository repository,
            IEmailSender emailSender,
            IOptions<NotificacionesSettings> cfg,
            ILogger<NotificacionWorkerService> logger)
        {
            _repository  = repository;
            _emailSender = emailSender;
            _cfg         = cfg.Value;
            _logger      = logger;
        }

        public async Task<int> ProcesarLoteAsync(CancellationToken ct)
        {
            var pendientes = await _repository.TomarPendientesAsync(_cfg.Lote, ct);

            foreach (var n in pendientes)
            {
                try
                {
                    var correo = EmailTemplates.Renderizar(n.CodTipo, n.Destinatario, n.DatosJson);
                    await _emailSender.SendAsync(n.Destinatario, correo.Asunto, correo.Html, ct);
                    await _repository.RegistrarResultadoAsync(n.IdNotificacion, true, null, _cfg.MaxIntentos, ct);

                    _logger.LogInformation("Notificación {Id} ({Tipo}) enviada a {Destinatario}.",
                        n.IdNotificacion, n.CodTipo, n.Destinatario);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    // Apagado del servicio: queda en PROCESANDO y se retoma tras el tiempo de toma colgada.
                    throw;
                }
                catch (Exception ex)
                {
                    // Tipo desconocido o datos inválidos no se arreglan reintentando: se agotan los intentos.
                    var definitivo = ex is NotSupportedException or ArgumentException or System.Text.Json.JsonException;
                    var maxIntentos = definitivo ? n.Intentos : _cfg.MaxIntentos;

                    _logger.LogError(ex, "Error enviando notificación {Id} ({Tipo}), intento {Intento}.",
                        n.IdNotificacion, n.CodTipo, n.Intentos);
                    await _repository.RegistrarResultadoAsync(n.IdNotificacion, false, ex.Message, maxIntentos, ct);
                }
            }

            return pendientes.Count;
        }
    }
}
