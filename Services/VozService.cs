using System.Globalization;
using CommunityToolkit.Maui.Media;

namespace VozNotas.Services;

public class VozService : IVozService
{
    private readonly ISpeechToText _stt;

    public VozService(ISpeechToText stt) => _stt = stt;

    public async Task<string?> EscucharAsync(CancellationToken ct = default)
    {
        if (!await _stt.RequestPermissions(ct))
            throw new UnauthorizedAccessException("Permiso de micrófono denegado");

        var tcs = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);

        void OnCompleted(object? sender, SpeechToTextRecognitionResultCompletedEventArgs e) =>
            tcs.TrySetResult(e.RecognitionResult.IsSuccessful ? e.RecognitionResult.Text : null);

        _stt.RecognitionResultCompleted += OnCompleted;
        try
        {
            await _stt.StartListenAsync(new SpeechToTextOptions
            {
                Culture = new CultureInfo("es-CO"),
                ShouldReportPartialResults = false
            }, ct);

            return await tcs.Task;
        }
        finally
        {
            _stt.RecognitionResultCompleted -= OnCompleted;
            try { await _stt.StopListenAsync(CancellationToken.None); }
            catch { /* ya estaba detenido */ }
        }
    }
}