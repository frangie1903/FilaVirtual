using SQLite;

namespace FilaVirtual.Models;

public class Cliente
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public string Nombre { get; set; } = string.Empty;

    public string Correo { get; set; } = string.Empty;

    public string Telefono { get; set; } = string.Empty;

    // Cuenta (Usuario) con la que inicia sesión. 0 = cliente antiguo sin cuenta.
    [Indexed]
    public int UsuarioId { get; set; }
}