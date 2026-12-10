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
    }
}
