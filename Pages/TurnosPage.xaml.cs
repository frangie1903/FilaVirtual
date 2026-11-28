using FilaVirtual.Models;
using FilaVirtual.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace FilaVirtual.Pages;

public partial class TurnosPage : ContentPage
{
    private readonly TurnoViewModel _viewModel;

    public TurnosPage()
    {
        InitializeComponent();

        _viewModel = Application.Current!
            .Handler!
            .MauiContext!
            .Services
            .GetRequiredService<TurnoViewModel>();

        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await _viewModel.CargarCommand.ExecuteAsync(null);
    }

    private async void OnNuevoTurnoClicked(
        object? sender,
        EventArgs e)
    {
        // Este ViewModel se comparte con el formulario: se limpia antes de
        // abrir "Nuevo" para que los campos aparezcan vacíos.
        _viewModel.LimpiarFormularioCommand.Execute(null);

        // Admin: formulario manual de siempre. Cliente: flujo de ticket automático.
        await Shell.Current.GoToAsync(
            _viewModel.EsAdmin
                ? nameof(TurnoFormPage)
                : "//ClienteMenu/NuevoTicketPage");
    }

    private async void OnTurnoTapped(
        object? sender,
        TappedEventArgs e)
    {
        // Solo el Admin edita turnos; el Cliente usa "Nuevo ticket".
        if (!_viewModel.EsAdmin ||
            sender is not BindableObject { BindingContext: Turno turno })
        {
            return;
        }

        await Shell.Current.GoToAsync(
            $"{nameof(TurnoFormPage)}?id={turno.Id}");
    }

    private async void OnEliminarTurnoClicked(
        object? sender,
        EventArgs e)
    {
        if (sender is not Button boton ||
            boton.BindingContext is not Turno turno)
        {
            return;
        }

        await _viewModel
            .EliminarCommand
            .ExecuteAsync(turno);
    }
}