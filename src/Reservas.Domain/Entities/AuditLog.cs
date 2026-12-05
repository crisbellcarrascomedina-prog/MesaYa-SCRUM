using Reservas.Domain.Common;

namespace Reservas.Domain.Entities;

/// <summary>Registro de auditoría: quién hizo qué, cuándo y qué valor cambió (HU-23).</summary>
public class AuditLog : EntidadBase
{
    private AuditLog()
    {
        UsuarioNombre = string.Empty;
        Accion = string.Empty;
        Entidad = string.Empty;
    }

    public static AuditLog Crear(DateTime fechaUtc, int? usuarioId, string usuarioNombre, string accion, string entidad,
        string? entidadId = null, string? campo = null, string? valorAnterior = null, string? valorNuevo = null)
    {
        if (string.IsNullOrWhiteSpace(accion)) throw new DomainException("La acción de auditoría es obligatoria.");
        if (string.IsNullOrWhiteSpace(entidad)) throw new DomainException("La entidad de auditoría es obligatoria.");

        return new AuditLog
        {
            FechaUtc = fechaUtc,
            UsuarioId = usuarioId,
            UsuarioNombre = Recortar(string.IsNullOrWhiteSpace(usuarioNombre) ? "Sistema" : usuarioNombre, 120)!,
            Accion = Recortar(accion, 40)!,
            Entidad = Recortar(entidad, 60)!,
            EntidadId = Recortar(entidadId, 40),
            Campo = Recortar(campo, 80),
            ValorAnterior = Recortar(valorAnterior, 2000),
            ValorNuevo = Recortar(valorNuevo, 2000)
        };
    }

    public DateTime FechaUtc { get; private set; }
    public int? UsuarioId { get; private set; }
    public string UsuarioNombre { get; private set; }
    public string Accion { get; private set; }
    public string Entidad { get; private set; }
    public string? EntidadId { get; private set; }
    public string? Campo { get; private set; }
    public string? ValorAnterior { get; private set; }
    public string? ValorNuevo { get; private set; }

    /// <summary>Evita errores de SQL por textos más largos que la columna.</summary>
    private static string? Recortar(string? valor, int maximo)
        => valor is null ? null : valor.Length <= maximo ? valor : valor[..maximo];
}
