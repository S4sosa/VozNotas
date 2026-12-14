using VozNotas.Models;
using VozNotas.ViewModels;

namespace VozNotas;

public partial class MainPage : ContentPage
{
    private readonly MainViewModel _vm;

    public MainPage(MainViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.CargarAsync();
        await _vm.PrepararVozAsync();
    }

    private async void OnEliminarInvoked(object? sender, EventArgs e)
    {
        if (sender is SwipeItem { BindingContext: Nota nota })
            await _vm.EliminarCommand.ExecuteAsync(nota);
    }
}