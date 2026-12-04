using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FilaVirtual.Data;
using FilaVirtual.Services;
using System.ComponentModel.DataAnnotations;

namespace FilaVirtual.ViewModels;

/// <summary>
/// "Crear cuenta": el cliente se registra solo (datos + contraseña).
/// Crea el usuario (rol Cliente) y su ficha de cliente, e inicia sesión.
/// </summary>
public partial class RegistroClienteViewModel : BaseViewModel
{
    private readonly AuthService _auth;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre no puede superar los 100 caracteres.")]
    private string nombre = string.Empty;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo no es válido.")]
    private string correo = string.Empty;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "El teléfono es obligatorio.")]
    [RegularExpression(@"^[0-9+\-\s]{7,15}$",
        ErrorMessage = "El teléfono debe contener entre 7 y 15 caracteres.")]
    private string telefono = string.Empty;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    [MinLength(6, ErrorMessage = "La contraseña debe tener al menos 6 caracteres.")]
    [NotifyPropertyChangedFor(nameof(ConfirmarContrasenaError))]
    private string contrasena = string.Empty;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Confirma la contraseña.")]
    [NotifyPropertyChangedFor(nameof(ConfirmarContrasenaError))]
    private string confirmarContrasena = string.Empty;

    public string NombreError => ObtenerError(nameof(Nombre));
    // Aviso INLINE cuando el correo ya tiene cuenta (campo único).
    [ObservableProperty]
    private string correoDuplicado = string.Empty;

    public string CorreoError =>
        string.IsNullOrEmpty(CorreoDuplicado)
            ? ObtenerError(nameof(Correo))
            : CorreoDuplicado;

    partial void OnCorreoDuplicadoChanged(string value) =>
        OnPropertyChanged(nameof(CorreoError));

    partial void OnCorreoChanged(string value)
    {
        if (CorreoDuplicado.Length > 0)
            CorreoDuplicado = string.Empty;
    }
    public string TelefonoError => ObtenerError(nameof(Telefono));
    public string ContrasenaError => ObtenerError(nameof(Contrasena));

    // [Compare] solo existe para propiedades (no para campos), así que la
    // coincidencia se comprueba aquí y se actualiza al escribir en cualquiera de las dos.
    public string ConfirmarContrasenaError
    {
        get
        {
            string error = ObtenerError(nameof(ConfirmarContrasena));

            if (!string.IsNullOrEmpty(error))
                return error;

            return ConfirmarContrasena.Length > 0 && ConfirmarContrasena != Contrasena
                ? "Las contraseñas no coinciden."
                : string.Empty;
        }
    }

    public RegistroClienteViewModel(AuthService auth)
    {
        _auth = auth;
    }

    [RelayCommand]
    private async Task CrearCuentaAsync()
    {
        ValidateAllProperties();

        if (HasErrors || Contrasena != ConfirmarContrasena)
            return;

        try
        {
            await _auth.RegistrarClienteAsync(
                Nombre, Correo, Telefono, Contrasena);

            Contrasena = string.Empty;
            ConfirmarContrasena = string.Empty;

            // La sesión ya está iniciada: entra directo a su menú de Cliente.
            if (Shell.Current is AppShell shell)
                await shell.MostrarAplicacionAsync();
        }
        catch (DuplicadoException ex) when (ex.Campo == "Correo")
        {
            // Mensaje inline junto al campo, sin ventana emergente.
            CorreoDuplicado = "Ya existe una cuenta con ese correo.";
        }
        catch (InvalidOperationException ex)
        {
            await Shell.Current.DisplayAlert("No se pudo crear la cuenta", ex.Message, "Aceptar");
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert(
                "Error", $"No se pudo crear la cuenta: {ex.Message}", "Aceptar");
        }
    }
}
