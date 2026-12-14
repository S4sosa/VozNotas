using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using AndroidX.Core.App;
using Microsoft.Extensions.DependencyInjection;
using CommunityToolkit.Mvvm.Messaging;
using VozNotas.Data;
using VozNotas.Models;
using VozNotas.Services;

namespace VozNotas;

[Service(Exported = false, ForegroundServiceType = ForegroundService.TypeMicrophone)]
public class EscuchaService : Service
{
    public const string AccionDetener = "voznotas.escucha.detener";
    private const string CanalId = "escucha_activa";
    private const int NotificacionId = 1001;

    private CancellationTokenSource? _cts;

    public override IBinder? OnBind(Intent? intent) => null;

    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        if (intent?.Action == AccionDetener)
        {
            StopSelf();
            return StartCommandResult.NotSticky;
        }

        // Android exige llamar a StartForeground enseguida, cada vez que se inicia
        CrearCanal();
        var notificacion = CrearNotificacion();
        if (Build.VERSION.SdkInt >= BuildVersionCodes.Q)
            StartForeground(NotificacionId, notificacion, ForegroundService.TypeMicrophone);
        else
            StartForeground(NotificacionId, notificacion);

        if (_cts is null)
        {
            _cts = new CancellationTokenSource();
            EscuchaEstado.Cambiar(true);
            var token = _cts.Token;
            _ = Task.Run(() => EscucharAsync(token));
        }

        return StartCommandResult.NotSticky;
    }

    private async Task EscucharAsync(CancellationToken ct)
    {
        try
        {
            var servicios = IPlatformApplication.Current!.Services;
            var voz = servicios.GetRequiredService<IVozService>();
            var repo = servicios.GetRequiredService<NotaRepository>();

            await voz.EscucharContinuoAsync(async frase =>
            {
                var nota = new Nota { Fecha = DateTime.Now, Texto = frase };
                await repo.GuardarAsync(nota);
                WeakReferenceMessenger.Default.Send(new NotaAgregadaMessage(nota));
            }, ct);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Escucha activa terminó con error: {ex}");
        }
        finally
        {
            StopSelf();
        }
    }

    public override void OnDestroy()
    {
        _cts?.Cancel();
        _cts = null;
        EscuchaEstado.Cambiar(false);
        base.OnDestroy();
    }

    private void CrearCanal()
    {
        if (Build.VERSION.SdkInt < BuildVersionCodes.O) return;

        var canal = new NotificationChannel(CanalId, "Escucha activa", NotificationImportance.Low)
        {
            Description = "Indica que VozNotas está escuchando"
        };
        var manager = (NotificationManager)GetSystemService(NotificationService)!;
        manager.CreateNotificationChannel(canal);
    }

    private Notification CrearNotificacion()
    {
        var flags = PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent;

        var detener = new Intent(this, typeof(EscuchaService));
        detener.SetAction(AccionDetener);
        var pendienteDetener = PendingIntent.GetService(this, 0, detener, flags);

        var abrir = new Intent(this, typeof(MainActivity));
        abrir.SetFlags(ActivityFlags.SingleTop);
        var pendienteAbrir = PendingIntent.GetActivity(this, 0, abrir, flags);

        return new NotificationCompat.Builder(this, CanalId)
            .SetContentTitle("VozNotas")!
            .SetContentText("Escucha activa: lo que oigo se guarda como nota")!
            .SetSmallIcon(ApplicationInfo!.Icon)!
            .SetContentIntent(pendienteAbrir)!
            .AddAction(0, "Detener", pendienteDetener)!
            .SetOngoing(true)!
            .Build()!;
    }
}