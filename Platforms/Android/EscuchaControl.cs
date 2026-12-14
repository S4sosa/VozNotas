using Android.Content;
using Android.OS;
using Android.Provider;
using AndroidX.Core.Content;
using VozNotas.Services;

namespace VozNotas;

public class EscuchaControl : IEscuchaControl
{
    public async Task<bool> IniciarAsync()
    {
        var micro = await Permissions.RequestAsync<Permissions.Microphone>();
        if (micro != PermissionStatus.Granted) return false;

        // Sin este permiso el servicio funciona, pero la notificación no se ve
        if (Build.VERSION.SdkInt >= BuildVersionCodes.Tiramisu)
            await Permissions.RequestAsync<Permissions.PostNotifications>();

        var contexto = Platform.AppContext;
        var intent = new Intent(contexto, typeof(EscuchaService));
        ContextCompat.StartForegroundService(contexto, intent);

        PedirIgnorarOptimizacionDeBateria(contexto);
        return true;
    }

    public void Detener()
    {
        var contexto = Platform.AppContext;
        contexto.StopService(new Intent(contexto, typeof(EscuchaService)));
    }

    private static void PedirIgnorarOptimizacionDeBateria(Context contexto)
    {
        var power = (PowerManager?)contexto.GetSystemService(Context.PowerService);
        if (power is null || power.IsIgnoringBatteryOptimizations(contexto.PackageName)) return;

        var intent = new Intent(Settings.ActionRequestIgnoreBatteryOptimizations,
            Android.Net.Uri.Parse($"package:{contexto.PackageName}"));
        intent.AddFlags(ActivityFlags.NewTask);
        contexto.StartActivity(intent);
    }
}