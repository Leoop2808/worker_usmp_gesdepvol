using Worker.Usmp.GesDepVol.Data;
using Worker.Usmp.GesDepVol.Repository.Contrato;

namespace Worker.Usmp.GesDepVol.Repository.Implementacion
{
    public class InscripcionWorkerRepository : IInscripcionWorkerRepository
    {
        private readonly GesDepVolWorkerDbContext _db;

        public InscripcionWorkerRepository(GesDepVolWorkerDbContext db)
        {
            _db = db;
        }

        public int ProcesarVencidas() => _db.InscripcionesVencidasProcesar();
    }
}
