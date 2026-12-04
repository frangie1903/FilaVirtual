using SQLite;

namespace FilaVirtual.Models;

[Table("Cliente")]
public class Cliente
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public string Nombre { get; set; } = string.Empty;

    // Campo ÚNICO: dos clientes no pueden tener el mismo correo (sin distinguir
    // mayúsculas). SQLite lanza una excepción de unicidad si se intenta repetir.
    [Unique, Collation("NOCASE")]
    public string Correo { get; set; } = string.Empty;

    public string Telefono { get; set; } = string.Empty;

    // Cuenta (Usuario) con la que inicia sesión. 0 = cliente antiguo sin cuenta.
    [Indexed]
    public int UsuarioId { get; set; }
}