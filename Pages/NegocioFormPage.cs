
using FilaVirtual.ViewModels;

namespace FilaVirtual.Pages;

public class NegocioFormPage : ContentPage, IQueryAttributable
{
    private readonly NegocioViewModel _viewModel;

    public NegocioFormPage(NegocioViewModel viewModel)
    {
        _viewModel = viewModel;
        BindingContext = viewModel;

        BackgroundColor = Color.FromArgb("#F5F7FC");

        // Título de la pantalla: "Nuevo ..." o "Editar ..." según el modo.
        // 'this.' es obligatorio: la sobrecarga con texto es un método de extensión.
        this.SetBinding(TitleProperty, nameof(NegocioViewModel.TituloFormulario));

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
            nameof(NegocioViewModel.TituloFormulario));

        formulario.Children.Add(titulo);

        FormUi.CrearCampo(
            formulario,
            "Nombre del negocio",
            "Ej. Clínica Central",
            nameof(viewModel.Nombre),
            nameof(viewModel.NombreError));

        FormUi.CrearCampo(
            formulario,
            "Dirección",
            "Dirección del establecimiento",
            nameof(viewModel.Direccion),
            nameof(viewModel.DireccionError));

        FormUi.CrearCampo(
            formulario,
            "Teléfono",
            "809-555-0100",
            nameof(viewModel.Telefono),
            nameof(viewModel.TelefonoError),
            Keyboard.Telephone);

        var guardar = FormUi.CrearBoton(
            nameof(viewModel.GuardarCommand));

        formulario.Children.Add(guardar);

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
            nameof(NegocioViewModel.EstaEditando));

        eliminar.SetBinding(
            Button.CommandProperty,
            nameof(NegocioViewModel.EliminarActualCommand));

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
            "Negocio",
            "Registra los datos del establecimiento",
            formulario);
    }

    public async void ApplyQueryAttributes(
        IDictionary<string, object> query)
    {
        _viewModel.LimpiarFormularioCommand.Execute(null);

        if (query.TryGetValue("id", out var valor) &&
            int.TryParse(valor?.ToString(), out int id))
        {
            await _viewModel.CargarNegocioAsync(id);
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
