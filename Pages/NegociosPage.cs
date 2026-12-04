
using FilaVirtual.Models;
using FilaVirtual.Services;
using FilaVirtual.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace FilaVirtual.Pages;

public class NegociosPage : ContentPage
{
    private readonly NegocioViewModel _viewModel;
    private readonly CollectionView _lista;

    public NegociosPage()
    {
        Title = "Negocios";
        BackgroundColor = Color.FromArgb("#F5F7FC");

        _viewModel = Application.Current!
            .Handler!
            .MauiContext!
            .Services
            .GetRequiredService<NegocioViewModel>();

        BindingContext = _viewModel;

        _lista = new CollectionView
        {
            SelectionMode = SelectionMode.None,
            Margin = new Thickness(20, 10),
            EmptyView = new Label
            {
                Text = "No hay negocios registrados.",
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center,
                TextColor = Colors.Gray
            }
        };

        _lista.SetBinding(
            ItemsView.ItemsSourceProperty,
            nameof(NegocioViewModel.Negocios));

        _lista.ItemTemplate = new DataTemplate(() =>
        {
            var nombre = new Label
            {
                FontSize = 17,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#1E293B")
            };
            nombre.SetBinding(
                Label.TextProperty,
                nameof(Negocio.Nombre));

            var direccion = new Label
            {
                FontSize = 14,
                TextColor = Colors.Gray
            };
            direccion.SetBinding(
                Label.TextProperty,
                nameof(Negocio.Direccion));

            var telefono = new Label
            {
                FontSize = 14,
                TextColor = Colors.Gray
            };
            telefono.SetBinding(
                Label.TextProperty,
                nameof(Negocio.Telefono));

            var eliminar = ListUi.BotonEliminarPequeno(OnEliminarClicked);

            var textos = new VerticalStackLayout
            {
                Spacing = 4,
                Children = { nombre, direccion, telefono }
            };

            var fila = new Grid
            {
                ColumnSpacing = 8,
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                }
            };

            fila.Add(textos, 0, 0);
            fila.Add(eliminar, 1, 0);

            var tarjeta = new Border
            {
                Padding = 15,
                Margin = new Thickness(0, 0, 0, 12),
                BackgroundColor = Colors.White,
                Stroke = Color.FromArgb("#E5EAF2"),
                StrokeShape =
                    new Microsoft.Maui.Controls.Shapes.RoundRectangle
                    {
                        CornerRadius = 12
                    },
                Content = fila
            };

            // Tocar la tarjeta abre el formulario en modo edición.
            ListUi.TocarParaEditar(tarjeta, OnNegocioTapped);

            return tarjeta;
        });

        var nuevo = new Button
        {
            Text = "+ Nuevo negocio",
            BackgroundColor = Color.FromArgb("#087BF5"),
            TextColor = Colors.White,
            CornerRadius = 12,
            HeightRequest = 50,
            Margin = new Thickness(20)
        };

        nuevo.Clicked += OnNuevoClicked;

        // Para probar y tomar capturas: negocios, sucursales y 6 días de historial.
        var ejemplo = new Button
        {
            Text = "Cargar datos de ejemplo",
            BackgroundColor = Color.FromArgb("#E0EDFF"),
            TextColor = Color.FromArgb("#087BF5"),
            CornerRadius = 12,
            HeightRequest = 46,
            Margin = new Thickness(20, 0, 20, 16)
        };

        ejemplo.Clicked += OnEjemploClicked;

        var acciones = new VerticalStackLayout
        {
            Spacing = 0,
            Children = { nuevo, ejemplo }
        };

        Content = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star),
                new RowDefinition(GridLength.Auto)
            },
            Children =
            {
                new Label
                {
                    Text = "Negocios registrados",
                    FontSize = 26,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb("#101828"),
                    Margin = new Thickness(20)
                },
                _lista,
                acciones
            }
        };

        Grid.SetRow(_lista, 1);
        Grid.SetRow(acciones, 2);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await _viewModel.CargarCommand.ExecuteAsync(null);
    }

    private async void OnEjemploClicked(object? sender, EventArgs e)
    {
        bool confirmar = await DisplayAlert(
            "Datos de ejemplo",
            "Se agregarán 3 negocios con sus sucursales, servicios y 6 días de historial de tickets. " +
            "Los negocios que ya existan no se duplican. ¿Continuar?",
            "Cargar",
            "Cancelar");

        if (!confirmar)
            return;

        try
        {
            var servicio = Application.Current!.Handler!.MauiContext!
                .Services.GetRequiredService<DatosEjemploService>();

            var (negocios, tickets) = await servicio.CargarAsync();

            await _viewModel.CargarCommand.ExecuteAsync(null);

            await DisplayAlert(
                "Datos de ejemplo",
                negocios == 0
                    ? "Los datos de ejemplo ya estaban cargados."
                    : $"Se crearon {negocios} negocios y {tickets} tickets de historial.",
                "Aceptar");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"No se pudieron cargar los datos: {ex.Message}", "Aceptar");
        }
    }

    private async void OnNuevoClicked(
        object? sender,
        EventArgs e)
    {
        // Alta completa: datos + sucursales + horarios + servicios.
        // (NegocioFormPage se sigue usando para EDITAR los datos básicos.)
        await Shell.Current.GoToAsync(
            nameof(RegistroNegocioPage));
    }

    private async void OnNegocioTapped(
        object? sender,
        TappedEventArgs e)
    {
        if (sender is BindableObject { BindingContext: Negocio negocio })
        {
            await Shell.Current.GoToAsync(
                $"{nameof(RegistroNegocioPage)}?id={negocio.Id}");
        }
    }

    private async void OnEliminarClicked(
        object? sender,
        EventArgs e)
    {
        if (sender is Button boton &&
            boton.BindingContext is Negocio negocio)
        {
            await _viewModel.EliminarCommand.ExecuteAsync(negocio);
        }
    }
}
