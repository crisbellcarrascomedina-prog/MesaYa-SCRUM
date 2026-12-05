using Microsoft.EntityFrameworkCore;
using Reservas.Application.Abstractions;
using Reservas.Domain.Entities;
using Reservas.Infrastructure.Persistence;

namespace Reservas.Infrastructure.Repositorios;

public class UsuarioRepositorio : IUsuarioRepositorio
{
    private readonly AppDbContext _db;
    public UsuarioRepositorio(AppDbContext db) => _db = db;

    // Con seguimiento de cambios: el inicio de sesión guarda el conteo de intentos fallidos
    // y la administración de usuarios edita la entidad cargada.
    public Task<Usuario?> ObtenerPorEmailAsync(string email, CancellationToken ct = default)
        => _db.Usuarios.FirstOrDefaultAsync(u => u.Email == email, ct);

    public Task<Usuario?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
        => _db.Usuarios.FirstOrDefaultAsync(u => u.Id == id, ct);

    public async Task<IReadOnlyList<Usuario>> ListarUsuariosAsync(CancellationToken ct = default)
        => await _db.Usuarios.AsNoTracking().OrderBy(u => u.Email).ToListAsync(ct);

    public async Task AgregarAsync(Usuario usuario, CancellationToken ct = default)
        => await _db.Usuarios.AddAsync(usuario, ct);
}
