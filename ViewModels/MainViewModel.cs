using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using VozNotas.Data;
using VozNotas.Models;
using VozNotas.Services;

namespace VozNotas.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly NotaRepository _repo;
    private readonly IVozService _voz;
    private readonly IEscuchaControl _escucha;

    public ObservableCollection<Nota> Notas { get; } = new();

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DictarCommand))]
    private bool _estaEscuchando;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DictarCommand))]
    private bool _estaPreparando;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DictarCommand))]
    private bool _escuchaActiva;

    public MainViewModel(NotaRepository repo, IVozService voz, IEscuchaControl escucha)
    {
        _repo = repo;
        _voz = voz;
        _escucha = escucha;

        EscuchaActiva = EscuchaEstado.Activo;

        // Notas que guarda el servicio en segundo plano
        WeakReferenceMessenger.Default.Register<MainViewModel, NotaAgregadaMessage>(this, (r, m) =>
            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (!r.Notas.Any(n => n.Id == m.Value.Id))
                    r.Notas.Insert(0, m.Value);
            }));

        WeakReferenceMessenger.Default.Register<MainViewModel, EscuchaEstadoMessage>(this, (r, m) =>
            MainThread.BeginInvokeOnMainThread(() => r.EscuchaActiva = m.Value));
    }

    public async Task CargarAsync()
    {
        Notas.Clear();
        foreach (var n in await _repo.ListarAsync())
            Notas.Add(n);
    }

    public async Task PrepararVozAsync()
    {
        EstaPreparando = true;
        try
        {
            await _voz.PrepararAsync();
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync("Voz",
                $"No se pudo preparar el modelo de voz: {ex.Message}", "OK");
        }
        finally
        {
            EstaPreparando = false;
        }
    }

    public async Task AgregarNotaAsync(string texto)
    {
        var nota = new Nota { Fecha = DateTime.Now, Texto = texto };
        await _repo.GuardarAsync(nota);
        Notas.Insert(0, nota);
    }

    [RelayCommand]
    private async Task EliminarAsync(Nota nota)
    {
        await _repo.EliminarAsync(nota);
        Notas.Remove(nota);
    }

    [RelayCommand]
    private async Task AlternarEscuchaAsync()
    {
        if (EscuchaActiva)
        {
            _escucha.Detener();
            return;
        }

        if (EstaEscuchando) return;

        var iniciado = await _escucha.IniciarAsync();
        if (!iniciado)
        {
            await Shell.Current.DisplayAlertAsync("Micrófono",
                "Activa el permiso de micrófono en Ajustes para usar la escucha activa.", "OK");
        }
    }

    [RelayCommand(CanExecute = nameof(PuedeDictar))]
    private async Task DictarAsync()
    {
        EstaEscuchando = true;
        try
        {
            var texto = await _voz.EscucharAsync();

            if (string.IsNullOrWhiteSpace(texto))
            {
                await Shell.Current.DisplayAlertAsync("Dictado",
                    "No se entendió nada, intenta de nuevo.", "OK");
                return;
            }

            await AgregarNotaAsync(texto);
        }
        catch (UnauthorizedAccessException)
        {
            await Shell.Current.DisplayAlertAsync("Micrófono",
                "Activa el permiso de micrófono en Ajustes para dictar notas.", "OK");
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync("Dictado", $"Error: {ex.Message}", "OK");
        }
        finally
        {
            EstaEscuchando = false;
        }
    }

    // El micrófono no se comparte: con la escucha activa, el botón de dictar se desactiva
    private bool PuedeDictar() => !EstaEscuchando && !EstaPreparando && !EscuchaActiva;
}