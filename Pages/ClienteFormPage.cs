using FilaVirtual.ViewModels;

namespace FilaVirtual.Pages;

public class ClienteFormPage :
    ContentPage,
    IQueryAttributable
{
    private readonly ClienteViewModel _viewModel;

    public ClienteFormPage(ClienteViewModel viewModel)
    {
        _viewModel = viewModel;
        BindingContext = viewModel;

        // Título de la pantalla: "Nuevo cliente" o "Editar cliente" según el modo.
        // 'this.' es obligatorio: la sobrecarga con texto es un método de extensión.
        this.SetBinding(TitleProperty, nameof(ClienteViewModel.TituloFormulario));
        BackgroundColor = Color.FromArgb("#F5F7FC");

        var titulo = new Label
        {
            FontSize = 26,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#101828")
        };

        titulo.SetBinding(
            Label.TextProperty,
            nameof(ClienteViewModel.TituloFormulario));

        var nombreLabel = new Label
        {
            Text = "Nombre",
            FontSize = 14,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#344054")
        };

        var nombreEntry = new Entry
        {
            Placeholder = "Nombre del cliente",
            BackgroundColor = Colors.White
        };

        nombreEntry.SetBinding(
            Entry.TextProperty,
            nameof(ClienteViewModel.Nombre));

        var nombreError = new Label
        {
            FontSize = 12,
            TextColor = Colors.Red
        };

        nombreError.SetBinding(
            Label.TextProperty,
            nameof(ClienteViewModel.NombreError));

        var correoLabel = new Label
        {
            Text = "Correo electrónico",
            FontSize = 14,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#344054")
        };

        var correoEntry = new Entry
        {
            Placeholder = "correo@ejemplo.com",
            Keyboard = Keyboard.Email,
            BackgroundColor = Colors.White
        };

        correoEntry.SetBinding(
            Entry.TextProperty,
            nameof(ClienteViewModel.Correo));

        var correoError = new Label
        {
            FontSize = 12,
            TextColor = Colors.Red
        };

        correoError.SetBinding(
            Label.TextProperty,
            nameof(ClienteViewModel.CorreoError));

        var telefonoLabel = new Label
        {
            Text = "Teléfono",
            FontSize = 14,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#344054")
        };

        var telefonoEntry = new Entry
        {
            Placeholder = "809-000-0000",
            Keyboard = Keyboard.Telephone,
            BackgroundColor = Colors.White
        };

        telefonoEntry.SetBinding(
            Entry.TextProperty,
            nameof(ClienteViewModel.Telefono));

        var telefonoError = new Label
        {
            FontSize = 12,
            TextColor = Colors.Red
        };

        telefonoError.SetBinding(
            Label.TextProperty,
            nameof(ClienteViewModel.TelefonoError));

        // Contraseña: solo al CREAR (es la de la cuenta con la que iniciará sesión).
        var contrasenaLabel = new Label
        {
            Text = "Contraseña",
            FontSize = 14,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#344054")
        };

        var contrasenaEntry = new Entry
        {
            Placeholder = "Mínimo 6 caracteres",
            IsPassword = true,
            BackgroundColor = Colors.White
        };

        contrasenaEntry.SetBinding(
            Entry.TextProperty,
            nameof(ClienteViewModel.Contrasena));

        var contrasenaError = new Label
        {
            FontSize = 12,
            TextColor = Colors.Red
        };

        contrasenaError.SetBinding(
            Label.TextProperty,
            nameof(ClienteViewModel.ContrasenaError));

        contrasenaLabel.SetBinding(
            VisualElement.IsVisibleProperty, nameof(ClienteViewModel.EsNuevo));
        contrasenaEntry.SetBinding(
            VisualElement.IsVisibleProperty, nameof(ClienteViewModel.EsNuevo));
        contrasenaError.SetBinding(
            VisualElement.IsVisibleProperty, nameof(ClienteViewModel.EsNuevo));

        var eliminarButton = new Button
        {
            Text = "Eliminar",
            BackgroundColor = Color.FromArgb("#FEE4E2"),
            TextColor = Color.FromArgb("#B42318"),
            FontAttributes = FontAttributes.Bold,
            CornerRadius = 12,
            HeightRequest = 50
        };

        // Solo visible en modo edición; pide confirmación y vuelve a la lista.
        eliminarButton.SetBinding(
            VisualElement.IsVisibleProperty,
            nameof(ClienteViewModel.EstaEditando));

        eliminarButton.SetBinding(
            Button.CommandProperty,
            nameof(ClienteViewModel.EliminarActualCommand));

        var guardarButton = new Button
        {
            Text = "Guardar",
            BackgroundColor = Color.FromArgb("#087BF5"),
            TextColor = Colors.White,
            CornerRadius = 12,
            HeightRequest = 50,
            Margin = new Thickness(0, 10, 0, 0)
        };

        guardarButton.SetBinding(
            Button.CommandProperty,
            nameof(ClienteViewModel.GuardarCommand));

        var cancelarButton = new Button
        {
            Text = "Cancelar",
            BackgroundColor = Color.FromArgb("#E5E7EB"),
            TextColor = Color.FromArgb("#344054"),
            CornerRadius = 12,
            HeightRequest = 50
        };

        cancelarButton.Clicked += OnCancelarClicked;

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = 25,
                Spacing = 10,
                Children =
                {
                    titulo,

                    nombreLabel,
                    nombreEntry,
                    nombreError,

                    correoLabel,
                    correoEntry,
                    correoError,

                    telefonoLabel,
                    telefonoEntry,
                    telefonoError,

                    contrasenaLabel,
                    contrasenaEntry,
                    contrasenaError,

                    guardarButton,
                    eliminarButton,
                    cancelarButton
                }
            }
        };
    }

    public async void ApplyQueryAttributes(
        IDictionary<string, object> query)
    {
        _viewModel.LimpiarCommand.Execute(null);

        if (query.TryGetValue("id", out object? valor) &&
            int.TryParse(valor?.ToString(), out int clienteId))
        {
            await _viewModel.CargarClienteAsync(clienteId);
        }
    }

    private async void OnCancelarClicked(
        object? sender,
        EventArgs e)
    {
        _viewModel.LimpiarCommand.Execute(null);

        await Shell.Current.GoToAsync("..");
    }
}