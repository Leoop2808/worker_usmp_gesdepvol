using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;
using Worker.Usmp.GesDepVol.Common;

namespace Worker.Usmp.GesDepVol.Notificaciones
{
    public interface IEmailSender
    {
        /// <summary>Envía un correo HTML. Lanza excepción si falla (el llamador registra el error y reintenta).</summary>
        Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct);
    }

    public sealed class SmtpEmailSender : IEmailSender
    {
        private readonly EmailSettings _cfg;

        public SmtpEmailSender(IOptions<EmailSettings> cfg)
        {
            _cfg = cfg.Value;
        }

        public async Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct)
        {
            using var client = new SmtpClient(_cfg.SmtpHost, _cfg.SmtpPort)
            {
                EnableSsl = _cfg.EnableSsl,
                Credentials = new NetworkCredential(_cfg.User, _cfg.Password),
                DeliveryMethod = SmtpDeliveryMethod.Network
            };

            using var msg = new MailMessage
            {
                From = new MailAddress(_cfg.FromAddress, _cfg.FromName),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };

            msg.To.Add(to);
            if (!string.IsNullOrWhiteSpace(_cfg.BccAudit)) msg.Bcc.Add(_cfg.BccAudit);

            await client.SendMailAsync(msg, ct);
        }
    }
}
