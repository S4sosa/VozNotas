namespace VozNotas.Services;

public interface IEscuchaControl
{
    // Pide permisos e inicia el servicio. Devuelve false si falta el micrófono.
    Task<bool> IniciarAsync();

    void Detener();
}