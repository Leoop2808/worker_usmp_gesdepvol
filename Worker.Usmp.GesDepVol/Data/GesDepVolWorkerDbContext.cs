using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Worker.Usmp.GesDepVol.Data
{
    public class GesDepVolWorkerDbContext : DbContext
    {
        public GesDepVolWorkerDbContext(DbContextOptions<GesDepVolWorkerDbContext> options)
            : base(options) { }

        /// <summary>
        /// Descalifica equipos cuya inscripción de campeonato venció sin pagar.
        /// Devuelve el número de equipos descalificados.
        /// </summary>
        public int InscripcionesVencidasProcesar()
        {
            var param = new SqlParameter("@afectados", System.Data.SqlDbType.Int)
            {
                Direction = System.Data.ParameterDirection.Output
            };

            Database.ExecuteSqlRaw(
                "EXEC GDV_CAMPEONATO_INSCRIPCION_VERIFICAR_VENCIDAS @afectados OUTPUT",
                param
            );

            return param.Value is DBNull ? 0 : (int)param.Value;
        }

        /// <summary>
        /// Fase 4: pasa a VENCIDO los cargos de jugadoras PENDIENTES cuyo vencimiento ya pasó
        /// y encola el aviso por correo (PAGO_VENCIDO). Devuelve cuántos cargos vencieron.
        /// </summary>
        public int PagosVencidosActualizar()
        {
            var param = new SqlParameter("@afectados", SqlDbType.Int) { Direction = ParameterDirection.Output };
            Database.ExecuteSqlRaw("EXEC dbo.GDV_PAGO_VENCIDOS_ACTUALIZAR @afectados OUTPUT", param);
            return param.Value is DBNull ? 0 : (int)param.Value;
        }

        /// <summary>
        /// Marca como EXPIRADO lo vencido y toma un lote de notificaciones pendientes
        /// (quedan en PROCESANDO hasta que se reporte el resultado).
        /// </summary>
        public async Task<List<NotificacionPendiente>> NotificacionesTomarAsync(int lote, CancellationToken ct)
        {
            var lista = new List<NotificacionPendiente>();
            var cn = Database.GetDbConnection();
            await cn.OpenAsync(ct);
            try
            {
                using var cmd = cn.CreateCommand();
                cmd.CommandText = "dbo.GDV_NOTIFICACION_PENDIENTES_TOMAR";
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.Add(new SqlParameter("@lote", SqlDbType.Int) { Value = lote });

                using var rd = await cmd.ExecuteReaderAsync(ct);
                while (await rd.ReadAsync(ct))
                {
                    lista.Add(new NotificacionPendiente(
                        rd.GetInt32(rd.GetOrdinal("id_notificacion")),
                        rd.GetString(rd.GetOrdinal("cod_tipo")),
                        rd.GetString(rd.GetOrdinal("destinatario")),
                        rd.IsDBNull(rd.GetOrdinal("datos_json")) ? null : rd.GetString(rd.GetOrdinal("datos_json")),
                        rd.GetInt32(rd.GetOrdinal("intentos"))));
                }
            }
            finally
            {
                await cn.CloseAsync();
            }
            return lista;
        }

        /// <summary>Registra el resultado del envío (ENVIADO, o reintento / ERROR si falló).</summary>
        public Task NotificacionResultadoAsync(int idNotificacion, bool enviado, string? error, int maxIntentos, CancellationToken ct)
        {
            return Database.ExecuteSqlRawAsync(
                "EXEC dbo.GDV_NOTIFICACION_RESULTADO @id_notificacion, @enviado, @error, @max_intentos",
                new object[]
                {
                    new SqlParameter("@id_notificacion", SqlDbType.Int) { Value = idNotificacion },
                    new SqlParameter("@enviado", SqlDbType.Bit) { Value = enviado },
                    new SqlParameter("@error", SqlDbType.NVarChar, 1000) { Value = (object?)error ?? DBNull.Value },
                    new SqlParameter("@max_intentos", SqlDbType.Int) { Value = maxIntentos },
                },
                ct);
        }
    }

    public sealed record NotificacionPendiente(int IdNotificacion, string CodTipo, string Destinatario, string? DatosJson, int Intentos);
}
