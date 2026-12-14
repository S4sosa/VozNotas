using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using VozNotas.Data;
using VozNotas.Models;

namespace VozNotas.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly NotaRepository _repo;
    public ObservableCollection<Nota> Notas { get; } = new();

    public MainViewModel(NotaRepository repo) => _repo = repo;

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
}