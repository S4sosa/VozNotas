using VozNotas.ViewModels;

namespace VozNotas.ViewModels;
{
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
        }

        private async void OnProbarClicked(object? sender, EventArgs e)
            => await _vm.AgregarNotaAsync("Nota de prueba");
    }
}