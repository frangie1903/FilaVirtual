using FilaVirtual.Models;
using FilaVirtual.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace FilaVirtual.Pages;

public class ClientesPage : ContentPage
{
    private readonly ClienteViewModel _viewModel;
    private readonly CollectionView _lista;

    public ClientesPage()
    {
        Title = "Clientes";
        BackgroundColor = Color.FromArgb("#F5F7FC");

        _viewModel = Application.Current!
            .Handler!
            .MauiContext!
            .Services
            .GetRequiredService<ClienteViewModel>();

        BindingContext = _viewModel;

        _lista = new CollectionView
        {
            SelectionMode = SelectionMode.None,
            Margin = new Thickness(20, 10),
            EmptyView = new Label
            {
                Text = "No hay clientes registrados.",
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center,
                TextColor = Colors.Gray
            }
        };

        _lista.SetBinding(
            ItemsView.ItemsSourceProperty,
            nameof(ClienteViewModel.Clientes));

        _lista.ItemTemplate = new DataTemplate(() =>
        {
            var nombre = new Label
            {
                FontSize = 17,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#1E293B")
            };
            nombre.SetBinding(Label.TextProperty, nameof(Cliente.Nombre));

            var correo = new Label
            {
                FontSize = 13,
                TextColor = Colors.Gray
            };
            correo.SetBinding(Label.TextProperty, nameof(Cliente.Correo));

            var telefono = new Label
            {
                FontSize = 13,
                TextColor = Colors.Gray
            };
            telefono.SetBinding(Label.TextProperty, nameof(Cliente.Telefono));

            var eliminar = ListUi.BotonEliminarPequeno(OnEliminarClicked);

            var textos = new VerticalStackLayout
            {
                Spacing = 4,
                Children = { nombre, correo, telefono }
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
            ListUi.TocarParaEditar(tarjeta, OnClienteTapped);

            return tarjeta;
        });

        var nuevo = new Button
        {
            Text = "+ Nuevo cliente",
            Margin = new Thickness(20),
            BackgroundColor = Color.FromArgb("#087BF5"),
            TextColor = Colors.White,
            CornerRadius = 12,
            HeightRequest = 50
        };

        nuevo.Clicked += async (_, _) =>
            await Shell.Current.GoToAsync(nameof(ClienteFormPage));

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
                    Text = "Clientes registrados",
                    FontSize = 26,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb("#101828"),
                    Margin = new Thickness(20, 20, 20, 10)
                },
                _lista,
                nuevo
            }
        };

        Grid.SetRow(_lista, 1);
        Grid.SetRow(nuevo, 2);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.CargarCommand.ExecuteAsync(null);
    }

    private async void OnClienteTapped(object? sender, TappedEventArgs e)
    {
        if (sender is BindableObject { BindingContext: Cliente cliente })
        {
            await Shell.Current.GoToAsync(
                $"{nameof(ClienteFormPage)}?id={cliente.Id}");
        }
    }

    private async void OnEliminarClicked(object? sender, EventArgs e)
    {
        if (sender is Button { BindingContext: Cliente cliente })
            await _viewModel.EliminarCommand.ExecuteAsync(cliente);
    }
}
