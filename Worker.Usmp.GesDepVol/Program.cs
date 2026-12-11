using Hangfire;
using Hangfire.SqlServer;
using Worker.Usmp.GesDepVol.Common;
using Worker.Usmp.GesDepVol.Notificaciones;
using Microsoft.EntityFrameworkCore;
using Worker.Usmp.GesDepVol.Data;
using Worker.Usmp.GesDepVol.Jobs;
using Worker.Usmp.GesDepVol.Repository.Contrato;
using Worker.Usmp.GesDepVol.Repository.Implementacion;
using Worker.Usmp.GesDepVol.Service.Contrato;
using Worker.Usmp.GesDepVol.Service.Implementacion;

var host = Host.CreateDefaultBuilder(args)
    .UseWindowsService()
    .ConfigureServices((hostContext, services) =>
    {
        var connStr = hostContext.Configuration.GetConnectionString("DefaultConnection");

        services.AddDbContext<GesDepVolWorkerDbContext>(options =>
            options.UseSqlServer(connStr)
        );

        services.AddScoped<IInscripcionWorkerRepository, InscripcionWorkerRepository>();
        services.AddScoped<IInscripcionWorkerService,    InscripcionWorkerService>();
        services.AddScoped<VerificarInscripcionesJob>();

        // Fase 4: cargos vencidos (estado VENCIDO + aviso por correo)
        services.AddScoped<IPagoWorkerRepository, PagoWorkerRepository>();
        services.AddScoped<IPagoWorkerService,    PagoWorkerService>();
        services.AddScoped<ActualizarPagosVencidosJob>();

        // Notificaciones por email: la API/SPs encolan en gdv_notificacion y este worker las envía.
        services.Configure<EmailSettings>(hostContext.Configuration.GetSection("Email"));
        services.Configure<NotificacionesSettings>(hostContext.Configuration.GetSection("Notificaciones"));
        services.AddSingleton<IEmailSender, SmtpEmailSender>();
        services.AddScoped<INotificacionWorkerRepository, NotificacionWorkerRepository>();
        services.AddScoped<INotificacionWorkerService,    NotificacionWorkerService>();
        services.AddHostedService<EnviarNotificacionesWorker>();

        services.AddHangfire(config =>
            config
                .UseSimpleAssemblyNameTypeSerializer()
                .UseRecommendedSerializerSettings()
                .UseSqlServerStorage(connStr, new SqlServerStorageOptions
                {
                    SchemaName                   = "HangFireGDV",
                    CommandBatchMaxTimeout        = TimeSpan.FromMinutes(5),
                    SlidingInvisibilityTimeout    = TimeSpan.FromMinutes(5),
                    QueuePollInterval             = TimeSpan.FromSeconds(15),
                    UseRecommendedIsolationLevel  = true,
                    DisableGlobalLocks            = true,
                })
        );

        services.AddHangfireServer();
    })
    .Build();

using (var scope = host.Services.CreateScope())
{
    var recurringJobManager = scope.ServiceProvider.GetRequiredService<IRecurringJobManager>();

    // Revisa cada hora si hay inscripciones de campeonato vencidas sin pagar
    recurringJobManager.AddOrUpdate<VerificarInscripcionesJob>(
        "gdv-verificar-inscripciones-vencidas",
        job => job.EjecutarAsync(),
        Cron.Hourly
    );

    // Fase 4: cada día a las 00:05 (hora de Lima) los cargos vencidos pasan a VENCIDO y se avisa
    recurringJobManager.AddOrUpdate<ActualizarPagosVencidosJob>(
        "gdv-actualizar-pagos-vencidos",
        job => job.EjecutarAsync(),
        "5 0 * * *",
        new RecurringJobOptions { TimeZone = LimaTimeZone() }
    );
}

static TimeZoneInfo LimaTimeZone()
{
    // "SA Pacific Standard Time" en Windows (servicio), "America/Lima" en Linux/macOS
    try { return TimeZoneInfo.FindSystemTimeZoneById("America/Lima"); }
    catch { return TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time"); }
}

host.Run();
