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

    // El permiso de micrófono lo pide la app antes de iniciar el servicio
    public async Task EscucharContinuoAsync(Func<string, Task> alRecibirFrase, CancellationToken ct)
    {
        await PrepararAsync();

        var terminado = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var registro = ct.Register(() => terminado.TrySetResult());

        var reconocedor = new Recognizer(_modelo!, SampleRate);
        var servicio = new SpeechService(reconocedor, SampleRate);
        try
        {
            servicio.StartListening(new OyenteContinuo(alRecibirFrase, terminado));
            await terminado.Task;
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

    // Vosk devuelve JSON como {"text": "hola mundo"}, todo en minúsculas y sin signos
    private static string? ExtraerTexto(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;

        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("text", out var t)) return null;

        var texto = t.GetString();
        if (string.IsNullOrWhiteSpace(texto)) return null;

        return char.ToUpper(texto[0]) + texto[1..];
    }

    // Una sola frase (botón de dictar)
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
    }

    // Todas las frases (escucha activa)
    private sealed class OyenteContinuo : Java.Lang.Object, IRecognitionListener
    {
        private readonly Func<string, Task> _alRecibirFrase;
        private readonly TaskCompletionSource _terminado;

        public OyenteContinuo(Func<string, Task> alRecibirFrase, TaskCompletionSource terminado)
        {
            _alRecibirFrase = alRecibirFrase;
            _terminado = terminado;
        }

        public void OnResult(string? hypothesis)
        {
            var texto = ExtraerTexto(hypothesis);
            if (texto is null) return;

            // Vosk llama en el hilo principal: el guardado va aparte
            _ = Task.Run(async () =>
            {
                try { await _alRecibirFrase(texto); }
                catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"Error al procesar frase: {ex}"); }
            });
        }

        public void OnFinalResult(string? hypothesis) { }
        public void OnPartialResult(string? hypothesis) { }
        public void OnTimeout() { }

        public void OnError(Java.Lang.Exception? exception) =>
            _terminado.TrySetException(new InvalidOperationException(exception?.Message ?? "Error de Vosk"));
    }
}