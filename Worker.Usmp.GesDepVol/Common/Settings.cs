namespace Worker.Usmp.GesDepVol.Common
{
    /// <summary>Sección "Email" de appsettings: cuenta SMTP desde la que salen todos los correos del sistema.</summary>
    public class EmailSettings
    {
        public string FromName { get; set; } = default!;
        public string FromAddress { get; set; } = default!;
        public string SmtpHost { get; set; } = default!;
        public int SmtpPort { get; set; }
        public bool EnableSsl { get; set; }
        public string User { get; set; } = default!;
        public string Password { get; set; } = default!;
        public string? BccAudit { get; set; }
    }

    /// <summary>Sección "Notificaciones" de appsettings: cómo se procesa la cola gdv_notificacion.</summary>
    public class NotificacionesSettings
    {
        /// <summary>Cada cuántos segundos se revisa la cola (el OTP de recuperación debe llegar rápido).</summary>
        public int IntervaloSegundos { get; set; } = 10;
        /// <summary>Máximo de notificaciones tomadas por ciclo.</summary>
        public int Lote { get; set; } = 20;
        /// <summary>Intentos antes de marcar la notificación como ERROR.</summary>
        public int MaxIntentos { get; set; } = 3;
    }

    /// <summary>Tipos de notificación (cod_tipo en gdv_notificacion). Deben coincidir con los que encola la API / los SPs.</summary>
    public static class NotificacionTipos
    {
        public const string RECUPERACION_CLAVE = "RECUPERACION_CLAVE";
        /// <summary>Fase 4: cargo de jugadora vencido (lo encola GDV_PAGO_VENCIDOS_ACTUALIZAR).</summary>
        public const string PAGO_VENCIDO = "PAGO_VENCIDO";
    }
}
