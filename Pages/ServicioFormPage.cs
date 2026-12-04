
using FilaVirtual.ViewModels;

namespace FilaVirtual.Pages;

public class ServicioFormPage : ContentPage, IQueryAttributable
{
    private readonly ServicioViewModel _viewModel;

    public ServicioFormPage(ServicioViewModel viewModel)
    {
        _viewModel = viewModel;
        BindingContext = viewModel;

        BackgroundColor = Color.FromArgb("#F5F7FC");

        // Título de la pantalla: "Nuevo ..." o "Editar ..." según el modo.
        // 'this.' es obligatorio: la sobrecarga con texto es un método de extensión.
        this.SetBinding(TitleProperty, nameof(ServicioViewModel.TituloFormulario));

        var formulario = new VerticalStackLayout
        {
            Spacing = 8
        };

        var titulo = new Label
        {
            FontSize = 25,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#101828")
        };

        titulo.SetBinding(
            Label.TextProperty,
            nameof(ServicioViewModel.TituloFormulario));

        formulario.Children.Add(titulo);

        FormUi.CrearCampo(
            formulario,
            "Nombre del servicio",
            "Ej. Consulta general",
            nameof(viewModel.Nombre),
            nameof(viewModel.NombreError));

        FormUi.CrearCampo(
            formulario,
            "Descripción",
            "Describe el servicio",
            nameof(viewModel.Descripcion),
            nameof(viewModel.DescripcionError));

        FormUi.CrearCampo(
            formulario,
            "Duración en minutos",
            "Ej. 30",
            nameof(viewModel.DuracionMinutos),
            nameof(viewModel.DuracionMinutosError),
            Keyboard.Numeric);

        formulario.Children.Add(
            FormUi.CrearBoton(
                nameof(viewModel.GuardarCommand)));

        // Solo visible en modo edición; pide confirmación y vuelve a la lista.
        var eliminar = new Button
        {
            Text = "Eliminar",
            BackgroundColor = Color.FromArgb("#FEE4E2"),
            TextColor = Color.FromArgb("#B42318"),
            FontAttributes = FontAttributes.Bold,
            CornerRadius = 12,
            HeightRequest = 48
        };

        eliminar.SetBinding(
            VisualElement.IsVisibleProperty,
            nameof(ServicioViewModel.EstaEditando));

        eliminar.SetBinding(
            Button.CommandProperty,
            nameof(ServicioViewModel.EliminarActualCommand));

        formulario.Children.Add(eliminar);

        var cancelar = new Button
        {
            Text = "Cancelar",
            BackgroundColor = Color.FromArgb("#E5E7EB"),
            TextColor = Color.FromArgb("#344054"),
            CornerRadius = 12,
            HeightRequest = 48
        };

        cancelar.Clicked += OnCancelarClicked;
        formulario.Children.Add(cancelar);

        Content = FormUi.CrearFormulario(
            "Servicio",
            "Define un servicio que ofrece el negocio",
            formulario);
    }

    public async void ApplyQueryAttributes(
        IDictionary<string, object> query)
    {
        _viewModel.LimpiarFormularioCommand.Execute(null);

        if (query.TryGetValue("id", out var valor) &&
            int.TryParse(valor?.ToString(), out int id))
        {
            await _viewModel.CargarServicioAsync(id);
        }
    }

    private async void OnCancelarClicked(
        object? sender,
        EventArgs e)
    {
        _viewModel.LimpiarFormularioCommand.Execute(null);
        await Shell.Current.GoToAsync("..");
    }
}
