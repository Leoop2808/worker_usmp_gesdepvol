# CLAUDE.md — Worker USMP Gestión Deportiva Voley

Documento de contexto para Claude Code. Se lee automáticamente al abrir el proyecto.
Ver también el CLAUDE.md del API (`D:\GITHUB\api_usmp_gesdepvol\CLAUDE.md`) para contexto completo del sistema.

---

## Descripción

Worker background (.NET 8 Worker Service) con Hangfire para jobs recurrentes del sistema GDV. Comparte la misma base de datos Azure SQL que el API.

---

## Stack

- .NET 8 Worker Service
- Hangfire con SqlServerStorage
- Entity Framework Core (solo para DbContext, no para queries de negocio)
- `UseWindowsService()` — se despliega como servicio Windows

---

## Configuración

**`appsettings.json`:**
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=moanixx.database.windows.net; Database=bdleoqas; User Id=moanix; Password=<pwd>; TrustServerCertificate=True; Connection Timeout=30;"
  }
}
```

**Hangfire schema:** `HangFireGDV` — tablas aisladas en la misma BD, no interfieren con otras instancias Hangfire.

---

## Jobs registrados

| Job ID | Clase | Schedule | Descripción |
|--------|-------|----------|-------------|
| `gdv-verificar-inscripciones-vencidas` | `VerificarInscripcionesJob` | `Cron.Hourly` | Descalifica equipos con inscripción de campeonato vencida sin pagar |

### `VerificarInscripcionesJob`
Llama al SP `GDV_CAMPEONATO_INSCRIPCION_VERIFICAR_VENCIDAS` que hace:
```sql
UPDATE gdv_campeonato_inscripcion SET descalificado = 1
WHERE pagado = 0 AND descalificado = 0
  AND fecha_limite < GETDATE()
  AND el evento no está CANCELADO ni FINALIZADO
```

---

## Estructura

```
Worker.Usmp.GesDepVol/
  Program.cs                        # Entry point, registra jobs
  Jobs/
    VerificarInscripcionesJob.cs    # Job de inscripciones vencidas
  Service/
    Contrato/IInscripcionWorkerService.cs
    Implementacion/InscripcionWorkerService.cs
  Repository/
    Contrato/IInscripcionWorkerRepository.cs
    Implementacion/InscripcionWorkerRepository.cs
  Data/
    GesDepVolWorkerDbContext.cs     # DbContext compartido con la BD del API
```

---

## Despliegue como Windows Service

```powershell
sc create WorkerGDV binPath="C:\ruta\al\Worker.Usmp.GesDepVol.exe"
sc start WorkerGDV
```

---

## Pendiente

- **Notificaciones por email:** tabla `gdv_notificacion` aún no existe en BD. Cuando se diseñe, el worker tendrá un job adicional para enviar emails usando los registros de esa tabla (patrón: SP inserta en `gdv_notificacion`, worker lee y envía via SMTP Office365).
