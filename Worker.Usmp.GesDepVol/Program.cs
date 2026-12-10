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
}

host.Run();
