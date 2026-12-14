using System.IO.Compression;
using System.Text.Json;
using Org.Vosk;
using Org.Vosk.Android;

namespace VozNotas.Services;

public class VoskService : IVozService
{
    private const string ZipModelo = "vosk-model-small-es-0.42.zip";
    private const string CarpetaModelo = "vosk-model-small-es-0.42";
    private const float SampleRate = 16000f;
    private const int TimeoutMs = 10000;

    private readonly SemaphoreSlim _candado = new(1, 1);
    private Model? _modelo;

    public async Task PrepararAsync()
    {
        if (_modelo is not null) return;

        await _candado.WaitAsync();
        try
        {
            if (_modelo is not null) return;
            var ruta = await ExtraerModeloAsync();
            _modelo = await Task.Run(() => new Model(ruta));
        }
        finally
        {
            _candado.Release();
        }
    }

    public async Task<string?> EscucharAsync(CancellationToken ct = default)
    {
        var permiso = await Permissions.RequestAsync<Permissions.Microphone>();
        if (permiso != PermissionStatus.Granted)
            throw new UnauthorizedAccessException("Permiso de micrófono denegado");

        await PrepararAsync();

        var tcs = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var registro = ct.Register(() => tcs.TrySetResult(null));

        var reconocedor = new Recognizer(_modelo!, SampleRate);
        var servicio = new SpeechService(reconocedor, SampleRate);
        try
        {
            servicio.StartListening(new Oyente(tcs), TimeoutMs);
            return await tcs.Task;
        }
        finally
        {
            servicio.Cancel();
            servicio.Shutdown();
            reconocedor.Close();
        }
    }

    // Descomprime el modelo en el almacenamiento de la app (solo la primera vez)
    private static async Task<string> ExtraerModeloAsync()
    {
        var destino = Path.Combine(FileSystem.AppDataDirectory, CarpetaModelo);
        var marca = Path.Combine(destino, "listo.txt");
        if (File.Exists(marca)) return destino;

        var temporal = Path.Combine(FileSystem.CacheDirectory, ZipModelo);
        using (var origen = await FileSystem.OpenAppPackageFileAsync(ZipModelo))
        using (var copia = File.Create(temporal))
        {
            await origen.CopyToAsync(copia);
        }

        await Task.Run(() =>
        {
            if (Directory.Exists(destino)) Directory.Delete(destino, true);
            ZipFile.ExtractToDirectory(temporal, FileSystem.AppDataDirectory, true);
            File.WriteAllText(marca, "ok");
        });

        File.Delete(temporal);
        return destino;
    }

    private sealed class Oyente : Java.Lang.Object, IRecognitionListener
    {
        private readonly TaskCompletionSource<string?> _tcs;

        public Oyente(TaskCompletionSource<string?> tcs) => _tcs = tcs;

        public void OnResult(string? hypothesis) => Completar(hypothesis);
        public void OnFinalResult(string? hypothesis) => Completar(hypothesis);
        public void OnPartialResult(string? hypothesis) { }
        public void OnTimeout() => _tcs.TrySetResult(null);

        public void OnError(Java.Lang.Exception? exception) =>
            _tcs.TrySetException(new InvalidOperationException(exception?.Message ?? "Error de Vosk"));

        // Si el fragmento viene vacío (ruido), se ignora y se sigue esperando
        private void Completar(string? json)
        {
            var texto = ExtraerTexto(json);
            if (texto is not null) _tcs.TrySetResult(texto);
        }

        private static string? ExtraerTexto(string? json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;

            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("text", out var t)) return null;

            var texto = t.GetString();
            if (string.IsNullOrWhiteSpace(texto)) return null;

            // Vosk devuelve todo en minúsculas y sin signos
            return char.ToUpper(texto[0]) + texto[1..];
        }
    }
}