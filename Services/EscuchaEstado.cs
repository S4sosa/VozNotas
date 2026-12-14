using CommunityToolkit.Mvvm.Messaging;
using CommunityToolkit.Mvvm.Messaging.Messages;
using VozNotas.Models;

namespace VozNotas.Services;

public class NotaAgregadaMessage(Nota nota) : ValueChangedMessage<Nota>(nota);

public class EscuchaEstadoMessage(bool activa) : ValueChangedMessage<bool>(activa);

public static class EscuchaEstado
{
    public static bool Activo { get; private set; }

    public static void Cambiar(bool activo)
    {
        Activo = activo;
        WeakReferenceMessenger.Default.Send(new EscuchaEstadoMessage(activo));
    }
}