using Reservas.Application.Abstractions;

namespace Reservas.Infrastructure.Persistence;

/// <summary>Usuario por defecto cuando no hay sesión (inicialización, procesos internos o pruebas).</summary>
public sealed class UsuarioSistema : IUsuarioActual
{
    public int? Id => null;
    public string Nombre => "Sistema";
}
