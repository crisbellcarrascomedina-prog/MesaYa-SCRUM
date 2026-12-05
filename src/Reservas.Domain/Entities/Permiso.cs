using Reservas.Domain.Common;

namespace Reservas.Domain.Entities;

/// <summary>Permiso con formato Modulo.Accion.</summary>
public class Permiso : EntidadBase
{
    private Permiso()
    {
        Nombre = string.Empty;
        Modulo = string.Empty;
    }

    public Permiso(string nombre, string modulo, string? descripcion = null)
    {
        if (string.IsNullOrWhiteSpace(nombre) || !nombre.Contains('.'))
            throw new DomainException("El permiso debe tener el formato Modulo.Accion.");
        if (string.IsNullOrWhiteSpace(modulo)) throw new DomainException("El módulo del permiso es obligatorio.");

        Nombre = nombre.Trim();
        Modulo = modulo.Trim();
        Descripcion = string.IsNullOrWhiteSpace(descripcion) ? null : descripcion.Trim();
    }

    public string Nombre { get; private set; }
    public string Modulo { get; private set; }
    public string? Descripcion { get; private set; }
}
