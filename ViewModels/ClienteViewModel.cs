using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FilaVirtual.Data;
using FilaVirtual.Models;
using FilaVirtual.Services;
using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;

namespace FilaVirtual.ViewModels;

public partial class ClienteViewModel : BaseViewModel
{
    private readonly SQLiteDataService _data;
    private readonly IAppDialogService _dialog;

    [ObservableProperty]
    private ObservableCollection<Cliente> clientes = new();

    [ObservableProperty]
    private int id;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(
        100,
        ErrorMessage = "El nombre no puede superar los 100 caracteres.")]
    private string nombre = string.Empty;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo no es válido.")]
    private string correo = string.Empty;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "El teléfono es obligatorio.")]
    [RegularExpression(
        @"^[0-9+\-\s]{7,15}$",
        ErrorMessage = "El teléfono debe contener entre 7 y 15 caracteres.")]
    private string telefono = string.Empty;

    public bool EstaEditando => Id > 0;

    public bool EsNuevo => !EstaEditando;

    // Solo se pide al CREAR: es la contraseña de la cuenta con la que iniciará sesión.
    [ObservableProperty]
    private string contrasena = string.Empty;

    [ObservableProperty]
    private string contrasenaError = string.Empty;

    public string TituloFormulario =>
        EstaEditando
            ? "Editar cliente"
            : "Nuevo cliente";

    public string NombreError =>
        ObtenerError(nameof(Nombre));

    // Aviso INLINE cuando el correo ya existe (excepción de unicidad de SQLite).
    [ObservableProperty]
    private string correoDuplicado = string.Empty;

    public string CorreoError =>
        string.IsNullOrEmpty(CorreoDuplicado)
            ? ObtenerError(nameof(Correo))
            : CorreoDuplicado;

    partial void OnCorreoDuplicadoChanged(string value) =>
        OnPropertyChanged(nameof(CorreoError));

    // Al corregir el correo, el aviso de duplicado desaparece.
    partial void OnCorreoChanged(string value)
    {
        if (CorreoDuplicado.Length > 0)
            CorreoDuplicado = string.Empty;
    }

    public string TelefonoError =>
        ObtenerError(nameof(Telefono));

    public ClienteViewModel(
        SQLiteDataService data,
        IAppDialogService dialog)
    {
        _data = data;
        _dialog = dialog;
    }

    partial void OnIdChanged(int value)
    {
        OnPropertyChanged(nameof(EstaEditando));
        OnPropertyChanged(nameof(EsNuevo));
        OnPropertyChanged(nameof(TituloFormulario));
    }

    [RelayCommand]
    private async Task CargarAsync()
    {
        try
        {
            await _data.InitializeAsync();

            var registros =
                await _data.ObtenerTodosAsync<Cliente>();

            Clientes.Clear();

            foreach (var cliente in registros.OrderBy(c => c.Nombre))
            {
                Clientes.Add(cliente);
            }
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert(
                "Error",
                $"No se pudieron cargar los clientes: {ex.Message}",
                "Aceptar");
        }
    }

    public async Task CargarClienteAsync(int clienteId)
    {
        try
        {
            await _data.InitializeAsync();

            var cliente =
                await _data.ObtenerPorIdAsync<Cliente>(clienteId);

            if (cliente is null)
            {
                await Shell.Current.DisplayAlert(
                    "Cliente no encontrado",
                    "No se encontró el cliente seleccionado.",
                    "Aceptar");

                return;
            }

            Id = cliente.Id;
            Nombre = cliente.Nombre;
            Correo = cliente.Correo;
            Telefono = cliente.Telefono;

            ClearErrors();
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert(
                "Error",
                $"No se pudo cargar el cliente: {ex.Message}",
                "Aceptar");
        }
    }

    [RelayCommand]
    private async Task GuardarAsync()
    {
        ValidateAllProperties();

        if (HasErrors)
        {
            return;
        }

        if (EsNuevo && Contrasena.Length < 6)
        {
            ContrasenaError = "La contraseña debe tener al menos 6 caracteres.";
            return;
        }

        ContrasenaError = string.Empty;

        try
        {
            await _data.InitializeAsync();

            string nombreN = Nombre.Trim();
            string correoN = Correo.Trim().ToLowerInvariant();
            string telefonoN = Telefono.Trim();
            int clienteId = Id;

            // Aviso amable ANTES de tocar la base (sin distinguir mayúsculas).
            // Si aun así se cuela un duplicado, SQLite lanza la excepción de unicidad
            // y se captura abajo (DuplicadoException).
            CorreoDuplicado = string.Empty;

            bool correoRepetido = await _data.ExisteAsync<Cliente>(c =>
                c.Id != clienteId &&
                string.Equals(c.Correo, correoN, StringComparison.OrdinalIgnoreCase));

            if (correoRepetido)
            {
                CorreoDuplicado = "Ya existe un cliente con ese correo.";
                return;
            }

            if (EstaEditando)
            {
                await _data.EjecutarEnTransaccionAsync(db =>
                {
                    // Se parte del registro guardado para no perder UsuarioId
                    // (el vínculo con la cuenta con la que inicia sesión).
                    var existente = db.Find<Cliente>(clienteId)
                        ?? throw new InvalidOperationException("No se encontró el cliente.");

                    existente.Nombre = nombreN;
                    existente.Correo = correoN;
                    existente.Telefono = telefonoN;
                    db.Update(existente);

                    // El correo es también el usuario de acceso: se mantiene sincronizado.
                    if (existente.UsuarioId > 0)
                    {
                        var cuenta = db.Find<Usuario>(existente.UsuarioId);

                        if (cuenta is not null)
                        {
                            var otro = db.Table<Usuario>().FirstOrDefault(u => u.Correo == correoN);

                            if (otro is not null && otro.Id != cuenta.Id)
                                throw new DuplicadoException("Correo", "Ya existe una cuenta con ese correo.");

                            cuenta.Correo = correoN;
                            cuenta.Nombre = nombreN;
                            db.Update(cuenta);
                        }
                    }
                });

                await _dialog.MostrarExitoAsync(
                    "El cliente fue actualizado correctamente.");
            }
            else
            {
                // Alta desde el admin: se crea también la cuenta (con contraseña)
                // para que el cliente pueda iniciar sesión.
                string pass = Contrasena;

                await _data.EjecutarEnTransaccionAsync(db =>
                {
                    if (db.Table<Usuario>().FirstOrDefault(u => u.Correo == correoN) is not null)
                        throw new DuplicadoException("Correo", "Ya existe una cuenta con ese correo.");

                    var cuenta = AuthService.CrearUsuario(
                        nombreN, correoN, pass, RolUsuario.Cliente);

                    db.Insert(cuenta);

                    db.Insert(new Cliente
                    {
                        UsuarioId = cuenta.Id,
                        Nombre = nombreN,
                        Correo = correoN,
                        Telefono = telefonoN
                    });
                });

                await _dialog.MostrarExitoAsync(
                    "El cliente fue registrado correctamente.");
            }

            Limpiar();

            await Shell.Current.GoToAsync("..");
        }
        catch (DuplicadoException ex) when (ex.Campo == "Correo")
        {
            // Mensaje inline junto al campo, sin ventana emergente.
            CorreoDuplicado = ex.Message;
        }
        catch (InvalidOperationException ex)
        {
            await Shell.Current.DisplayAlert(
                "No se pudo guardar", ex.Message, "Aceptar");
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert(
                "Error",
                $"No se pudo guardar el cliente: {ex.Message}",
                "Aceptar");
        }
    }

    [RelayCommand]
    private async Task EliminarAsync(Cliente? cliente)
    {
        if (cliente is null)
            return;

        bool confirmar =
            await Shell.Current.DisplayAlert(
                "Eliminar cliente",
                $"¿Deseas eliminar a {cliente.Nombre}? También se eliminará su cuenta de acceso.",
                "Eliminar",
                "Cancelar");

        if (!confirmar)
            return;

        try
        {
            int clienteId = cliente.Id;
            int usuarioId = cliente.UsuarioId;

            await _data.EjecutarEnTransaccionAsync(db =>
            {
                // Sin su cuenta, la persona ya no puede iniciar sesión.
                if (usuarioId > 0)
                    db.Delete<Usuario>(usuarioId);

                db.Delete<Cliente>(clienteId);
            });

            Clientes.Remove(cliente);

            await _dialog.MostrarExitoAsync(
                "El cliente fue eliminado correctamente.");
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert(
                "Error",
                $"No se pudo eliminar el cliente: {ex.Message}",
                "Aceptar");
        }
    }

    [RelayCommand]
    private void Limpiar()
    {
        Id = 0;
        Nombre = string.Empty;
        Correo = string.Empty;
        Telefono = string.Empty;
        Contrasena = string.Empty;
        ContrasenaError = string.Empty;

        ClearErrors();
    }

    // Botón "Eliminar" del formulario (solo en modo edición).
    [RelayCommand]
    private async Task EliminarActualAsync()
    {
        if (!EstaEditando)
            return;

        int clienteId = Id;
        var actual = await _data.ObtenerPorIdAsync<Cliente>(clienteId);

        if (actual is null)
            return;

        await EliminarAsync(actual);

        if (await _data.ObtenerPorIdAsync<Cliente>(clienteId) is null)
        {
            Limpiar();
            await Shell.Current.GoToAsync("..");
        }
    }
}