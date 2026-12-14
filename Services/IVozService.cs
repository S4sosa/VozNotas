namespace VozNotas.Services;

public interface IVozService
{
    // Prepara el motor (carga de modelos, etc.). Por defecto no hace nada.
    Task PrepararAsync() => Task.CompletedTask;

    Task<string?> EscucharAsync(CancellationToken ct = default);
}