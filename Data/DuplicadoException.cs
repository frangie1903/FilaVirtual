namespace FilaVirtual.Data;

/// <summary>
/// Se lanza cuando se intenta guardar un valor que ya existe en un campo [Unique]
/// (por ejemplo, el correo de un cliente). Los ViewModels la capturan y muestran
/// el mensaje junto al campo, sin ventanas emergentes.
/// </summary>
public class DuplicadoException : Exception
{
    public string Campo { get; }

    public DuplicadoException(
        string campo,
        string? mensaje = null,
        Exception? interna = null)
        : base(mensaje ?? $"Ya existe un registro con ese valor en \"{campo}\".", interna)
    {
        Campo = campo;
    }
}
