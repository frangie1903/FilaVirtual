using FilaVirtual.Services;

namespace FilaVirtual.Pages;

public partial class LoginPage : ContentPage
{
    private readonly AuthService _auth;

    public LoginPage(AuthService auth)
    {
        InitializeComponent();

        _auth = auth;
    }

    private async void OnCrearCuentaTapped(object? sender, TappedEventArgs e)
        => await Shell.Current.GoToAsync(nameof(RegistroClientePage));

    private async void OnContinuarClicked(object sender, EventArgs e)
    {
        var correo = EmailEntry.Text?.Trim() ?? string.Empty;
        var contrasena = PasswordEntry.Text ?? string.Empty;

        if (string.IsNullOrWhiteSpace(correo) || string.IsNullOrWhiteSpace(contrasena))
        {
            await DisplayAlert("Campos obligatorios", "Escribe el correo y la contraseña para continuar.", "Aceptar");
            return;
        }

        try
        {
            // Valida contra la tabla Usuario y abre la sesión (con su rol).
            var usuario = await _auth.IniciarSesionAsync(correo, contrasena);

            if (usuario is null)
            {
                await DisplayAlert("Acceso denegado", "Las credenciales no son correctas. Verifica los datos e inténtalo de nuevo.", "Aceptar");
                PasswordEntry.Text = string.Empty;
                return;
            }

            PasswordEntry.Text = string.Empty;

            // AppShell decide qué menú mostrar según el rol de la sesión.
            if (Shell.Current is AppShell shell)
                await shell.MostrarAplicacionAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"No se pudo iniciar sesión: {ex.Message}", "Aceptar");
        }
    }
}
