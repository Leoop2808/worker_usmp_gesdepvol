# CLAUDE.md — Worker USMP Gestión Deportiva Voley

Documento de contexto para Claude Code. Se lee automáticamente al abrir el proyecto.
Ver también el CLAUDE.md del API (`D:\GITHUB\api_usmp_gesdepvol\CLAUDE.md`) para contexto completo del sistema.

> **Estado del proyecto y próximos pasos:** `api_usmp_gesdepvol/docs/ESTADO_Y_ALCANCE.md` (fuente única para los 3 repos).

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
  },
  "Email": { "FromName": "...", "FromAddress": "...", "SmtpHost": "smtp.office365.com", "SmtpPort": 587, "EnableSsl": true, "User": "...", "Password": "...", "BccAudit": "" },
  "Notificaciones": { "IntervaloSegundos": 10, "Lote": 20, "MaxIntentos": 3 }
}
```

La cuenta SMTP vive **solo en el worker**: la API ya no envía correos.

**Hangfire schema:** `HangFireGDV` — tablas aisladas en la misma BD, no interfieren con otras instancias Hangfire.

---

## Jobs registrados

| Job ID | Clase | Schedule | Descripción |
|--------|-------|----------|-------------|
| `gdv-verificar-inscripciones-vencidas` | `VerificarInscripcionesJob` | `Cron.Hourly` | Descalifica equipos con inscripción de campeonato vencida sin pagar |
| `gdv-actualizar-pagos-vencidos` | `ActualizarPagosVencidosJob` | diario 00:05 (hora de Lima) | Fase 4: pasa a VENCIDO los cargos de jugadoras vencidos (`GDV_PAGO_VENCIDOS_ACTUALIZAR`) y encola el correo `PAGO_VENCIDO` |
| — (BackgroundService) | `EnviarNotificacionesWorker` | cada `Notificaciones:IntervaloSegundos` (10 s) | Envía los correos encolados en `gdv_notificacion` |

### `EnviarNotificacionesWorker` — único punto que envía correos del sistema
- **Regla:** la API y los SPs **nunca envían correo**; solo encolan con `GDV_NOTIFICACION_REGISTRAR` (cod_tipo, destinatario, datos_json, fecha_expira).
- El worker toma lotes con `GDV_NOTIFICACION_PENDIENTES_TOMAR` (READPAST, admite varias instancias), arma el HTML en `Notificaciones/EmailTemplates.cs` según `cod_tipo`, envía con `SmtpEmailSender` y reporta con `GDV_NOTIFICACION_RESULTADO`.
- Estados: `PENDIENTE → PROCESANDO → ENVIADO`; si falla, vuelve a `PENDIENTE` con espera creciente hasta `MaxIntentos` → `ERROR`. Lo que vence antes de enviarse (`fecha_expira`, p.ej. un OTP) pasa a `EXPIRADO`. Tipo desconocido o datos inválidos → `ERROR` sin reintentos.
- No es job de Hangfire porque Hangfire no baja de 1 minuto y el OTP debe llegar en segundos.
- Script de BD: `api_usmp_gesdepvol/SQL/10_DDL_SP_GDV_NOTIFICACION.sql`.

**Tipos soportados (`Common/Settings.cs → NotificacionTipos`):**
| cod_tipo | datos_json | Quién lo encola |
|---|---|---|
| `RECUPERACION_CLAVE` | `{"codigo_otp":"123456","ttl_minutos":1440}` | API `EmailService.SolicitarRecuperacionClave` |

**Agregar un tipo nuevo:** constante en `NotificacionTipos` (worker y API si la API lo encola) + `case` en `EmailTemplates.Renderizar` + método `Build*Html`.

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
  Common/
    Constants.cs
    Settings.cs                     # EmailSettings, NotificacionesSettings, NotificacionTipos
  Jobs/
    VerificarInscripcionesJob.cs    # Job de inscripciones vencidas
    ActualizarPagosVencidosJob.cs   # Fase 4: cargos vencidos → VENCIDO + correo
    EnviarNotificacionesWorker.cs   # BackgroundService que envía la cola de correos
  Notificaciones/
    EmailTemplates.cs               # Plantillas HTML por cod_tipo
    SmtpEmailSender.cs              # IEmailSender (SMTP Office365)
  Service/
    Contrato/IInscripcionWorkerService.cs, INotificacionWorkerService.cs, IPagoWorkerService.cs
    Implementacion/InscripcionWorkerService.cs, NotificacionWorkerService.cs, PagoWorkerService.cs
  Repository/
    Contrato/IInscripcionWorkerRepository.cs, INotificacionWorkerRepository.cs, IPagoWorkerRepository.cs
    Implementacion/InscripcionWorkerRepository.cs, NotificacionWorkerRepository.cs, PagoWorkerRepository.cs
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

- Fase 6 (API `SQL/17_FASE6_MI_PERFIL.sql`): `GDV_NOTIFICACION_PENDIENTES_TOMAR` marca `OMITIDO` los correos de tipos opcionales que el destinatario desactivó en Mi perfil (no llegan al worker). Un tipo nuevo se registra también en `gdv_notificacion_tipo`.

- `SQL/10_DDL_SP_GDV_NOTIFICACION.sql` ya se ejecutó en `bdleoqas` (2026-12-10). Falta probar un envío real con la API y el worker corriendo. En una BD nueva hay que ejecutarlo antes de desplegar.
- Nuevos tipos de notificación (vencimiento de pagos, inscripciones por vencer, nuevo evento) cuando se defina el alcance.
