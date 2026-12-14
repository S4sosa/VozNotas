using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using VozNotas.Data;
using VozNotas.Models;
using VozNotas.Services;

namespace VozNotas.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly NotaRepository _repo;
    private readonly VozService _voz;

    public ObservableCollection<Nota> Notas { get; } = new();

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DictarCommand))]
    private bool _estaEscuchando;

    public MainViewModel(NotaRepository repo, VozService voz)
    {
        _repo = repo;
        _voz = voz;
    }

    public async Task CargarAsync()
    {
        Notas.Clear();
        foreach (var n in await _repo.ListarAsync())
            Notas.Add(n);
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
        finally
        {
            EstaEscuchando = false;
        }
    }

    private bool PuedeDictar() => !EstaEscuchando;
}