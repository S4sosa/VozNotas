namespace VozNotas.Services;

public interface IVozService
{
    // Prepara el motor (carga de modelos, etc.). Por defecto no hace nada.
    Task PrepararAsync() => Task.CompletedTask;

    // Una frase y termina (botón de dictar)
    Task<string?> EscucharAsync(CancellationToken ct = default);

    // Escucha sin parar y avisa por cada frase, hasta que se cancele el token
    Task EscucharContinuoAsync(Func<string, Task> alRecibirFrase, CancellationToken ct) =>
        throw new NotSupportedException("Este motor no soporta escucha continua.");
}