using System.Text.Json;
using Worker.Usmp.GesDepVol.Common;

namespace Worker.Usmp.GesDepVol.Notificaciones
{
    /// <summary>Correo ya armado: asunto + cuerpo HTML.</summary>
    public sealed record EmailRenderizado(string Asunto, string Html);

    /// <summary>
    /// Plantillas HTML de los correos del sistema. Cada cod_tipo de gdv_notificacion
    /// tiene su plantilla; los datos vienen en datos_json.
    /// Para agregar un tipo: constante en NotificacionTipos + case en Renderizar + método Build*.
    /// </summary>
    public static class EmailTemplates
    {
        private const string Primary = "#d7182a";
        private const string Soft = "#f9d6da";
        private const string Muted = "#7a4a50";

        /// <summary>Arma el correo para un tipo de notificación. Lanza excepción si el tipo no existe o faltan datos.</summary>
        public static EmailRenderizado Renderizar(string codTipo, string destinatario, string? datosJson)
        {
            using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(datosJson) ? "{}" : datosJson);
            var datos = doc.RootElement;

            return codTipo switch
            {
                NotificacionTipos.RECUPERACION_CLAVE => new EmailRenderizado(
                    "Código para restablecer tu contraseña",
                    BuildPasswordResetHtml(
                        destinatario,
                        Requerido(datos, "codigo_otp"),
                        datos.TryGetProperty("ttl_minutos", out var ttl) ? ttl.GetInt32() : 1440)),

                NotificacionTipos.PAGO_VENCIDO => new EmailRenderizado(
                    $"Tienes un pago vencido: {Requerido(datos, "concepto")}",
                    BuildPagoVencidoHtml(
                        Requerido(datos, "nombre"),
                        Requerido(datos, "concepto"),
                        datos.TryGetProperty("simbolo", out var sim) ? sim.GetString() ?? "S/" : "S/",
                        datos.TryGetProperty("monto", out var mon) ? mon.GetDecimal() : 0m,
                        Requerido(datos, "fecha_vencimiento"))),

                _ => throw new NotSupportedException($"Tipo de notificación no soportado: {codTipo}")
            };
        }

        private static string Requerido(JsonElement datos, string campo)
        {
            if (!datos.TryGetProperty(campo, out var v) || string.IsNullOrWhiteSpace(v.GetString()))
                throw new ArgumentException($"Falta el dato '{campo}' en datos_json.");
            return v.GetString()!;
        }

        private static string FormatearDuracion(int minutos) =>
            minutos % 1440 == 0 ? $"{minutos / 1440} {(minutos / 1440 == 1 ? "día" : "días")}"
            : minutos % 60 == 0 ? $"{minutos / 60} {(minutos / 60 == 1 ? "hora" : "horas")}"
            : $"{minutos} minutos";

        public static string BuildPasswordResetHtml(string correo, string codigoOtp, int ttlMin)
        {
            string correoMask = MaskEmail(correo);
            string vigencia = FormatearDuracion(ttlMin);

            return $@"
                <!DOCTYPE html>
                <html lang=""es"">
                <head>
                  <meta charset=""UTF-8"">
                  <meta name=""viewport"" content=""width=device-width, initial-scale=1.0"">
                  <title>Restablecer contraseña</title>
                </head>
                <body style=""margin:0;padding:0;background:#f6f7fb;font-family:Segoe UI,Arial,sans-serif;color:#222;"">
                  <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" style=""background:#f6f7fb;padding:24px 0;"">
                    <tr>
                      <td align=""center"">
                        <table role=""presentation"" width=""100%"" style=""max-width:560px;background:#fff;border-radius:12px;box-shadow:0 2px 10px rgba(0,0,0,.06);overflow:hidden"">
                          <tr>
                            <td style=""padding:24px 24px 8px 24px;text-align:center"">
                              <img src=""https://img.icons8.com/fluency/96/lock-2.png"" alt=""Seguridad"" width=""64"" height=""64"" style=""display:block;margin:0 auto 8px;""/>
                              <h2 style=""margin:8px 0 0;font-weight:700;font-size:22px;color:#111;"">Restablecer contraseña</h2>
                            </td>
                          </tr>

                          <tr>
                            <td style=""padding:8px 24px 0 24px;font-size:15px;line-height:1.6;color:#333"">
                              <p>Hemos recibido una solicitud para restablecer la contraseña de la cuenta asociada a <strong>{correoMask}</strong>.</p>
                              <p>Usa el siguiente código de verificación para continuar. Este código expira en <strong>{vigencia}</strong>.</p>
                            </td>
                          </tr>

                          <tr>
                            <td style=""padding:16px 24px;"">
                              <div style=""text-align:center;background:#f4f7ff;border:1px solid {Soft};border-radius:10px;padding:20px 16px;"">
                                <div style=""font-size:28px;letter-spacing:6px;font-weight:800;color:{Primary};font-family:Consolas, 'Courier New', monospace;"">{codigoOtp}</div>
                                <div style=""margin-top:6px;font-size:12px;color:{Muted};"">Código de 6 dígitos</div>
                              </div>
                            </td>
                          </tr>

                          <tr>
                            <td style=""padding:0 24px 8px 24px;font-size:13px;color:#666;line-height:1.6"">
                              <p>Si no solicitaste este cambio, puedes ignorar este mensaje. Tu contraseña actual permanecerá sin cambios.</p>
                            </td>
                          </tr>

                          <tr>
                            <td style=""padding:0 24px 24px 24px;font-size:12px;color:#9aa0a6;border-top:1px solid #eee"">
                              <p style=""margin-top:16px"">Este es un mensaje automático. Por favor no respondas a este correo.</p>
                            </td>
                          </tr>
                        </table>

                        <div style=""margin-top:16px;font-size:11px;color:#98a0a6"">
                          © {DateTime.UtcNow.Year} USMP. Todos los derechos reservados.
                        </div>
                      </td>
                    </tr>
                  </table>
                </body>
                </html>";
        }

        public static string BuildPagoVencidoHtml(string nombre, string concepto, string simbolo, decimal monto, string fechaVencimiento)
        {
            string H(string s) => System.Net.WebUtility.HtmlEncode(s);
            return $@"
                <!DOCTYPE html>
                <html lang=""es"">
                <head><meta charset=""UTF-8""><meta name=""viewport"" content=""width=device-width, initial-scale=1.0""><title>Pago vencido</title></head>
                <body style=""margin:0;padding:0;background:#f6f7fb;font-family:Segoe UI,Arial,sans-serif;color:#222;"">
                  <table role=""presentation"" width=""100%"" cellspacing=""0"" cellpadding=""0"" style=""background:#f6f7fb;padding:24px 0;"">
                    <tr><td align=""center"">
                      <table role=""presentation"" width=""100%"" style=""max-width:560px;background:#fff;border-radius:12px;box-shadow:0 2px 10px rgba(0,0,0,.06);overflow:hidden"">
                        <tr><td style=""padding:24px 24px 8px 24px;text-align:center"">
                          <h2 style=""margin:8px 0 0;font-weight:700;font-size:22px;color:#111;"">Tienes un pago vencido</h2>
                        </td></tr>
                        <tr><td style=""padding:8px 24px 0 24px;font-size:15px;line-height:1.6;color:#333"">
                          <p>Hola {H(nombre)}:</p>
                          <p>El siguiente cargo venció y aún figura como pendiente de pago:</p>
                        </td></tr>
                        <tr><td style=""padding:16px 24px;"">
                          <div style=""background:#fff7f7;border:1px solid {Soft};border-radius:10px;padding:16px;"">
                            <div style=""font-size:16px;font-weight:700;color:#111;"">{H(concepto)}</div>
                            <div style=""margin-top:6px;font-size:24px;font-weight:800;color:{Primary};"">{H(simbolo)} {monto:N2}</div>
                            <div style=""margin-top:6px;font-size:13px;color:{Muted};"">Venció el {H(fechaVencimiento)}</div>
                          </div>
                        </td></tr>
                        <tr><td style=""padding:0 24px 8px 24px;font-size:14px;color:#444;line-height:1.6"">
                          <p>Puedes pagarlo en línea desde el portal, en <strong>Pagos</strong>. Si ya lo pagaste, avisa a la gerencia para que lo registre.</p>
                        </td></tr>
                        <tr><td style=""padding:0 24px 24px 24px;font-size:12px;color:#9aa0a6;border-top:1px solid #eee"">
                          <p style=""margin-top:16px"">Este es un mensaje automático. Por favor no respondas a este correo.</p>
                        </td></tr>
                      </table>
                      <div style=""margin-top:16px;font-size:11px;color:#98a0a6"">© {DateTime.UtcNow.Year} USMP. Todos los derechos reservados.</div>
                    </td></tr>
                  </table>
                </body>
                </html>";
        }

        private static string MaskEmail(string email)
        {
            var parts = email.Split('@');
            if (parts.Length != 2) return email;

            static string Mask(string s) =>
                s.Length <= 2 ? new string('*', s.Length)
                              : $"{s[0]}{new string('*', Math.Max(1, s.Length - 2))}{s[^1]}";

            return $"{Mask(parts[0])}@{parts[1]}";
        }
    }
}
