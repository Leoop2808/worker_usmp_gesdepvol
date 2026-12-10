namespace Worker.Usmp.GesDepVol.Service.Contrato
{
    public interface INotificacionWorkerService
    {
        /// <summary>Toma un lote de gdv_notificacion, envía cada correo y registra el resultado. Devuelve cuántas procesó.</summary>
        Task<int> ProcesarLoteAsync(CancellationToken ct);
    }
}
