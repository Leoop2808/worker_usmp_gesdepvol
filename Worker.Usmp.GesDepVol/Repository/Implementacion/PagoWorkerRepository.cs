using Worker.Usmp.GesDepVol.Data;
using Worker.Usmp.GesDepVol.Repository.Contrato;

namespace Worker.Usmp.GesDepVol.Repository.Implementacion
{
    public class PagoWorkerRepository : IPagoWorkerRepository
    {
        private readonly GesDepVolWorkerDbContext _db;

        public PagoWorkerRepository(GesDepVolWorkerDbContext db)
        {
            _db = db;
        }

        public int ActualizarVencidos() => _db.PagosVencidosActualizar();
    }
}
