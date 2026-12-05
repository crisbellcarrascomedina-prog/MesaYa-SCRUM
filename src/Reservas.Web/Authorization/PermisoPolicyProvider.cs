using System.Collections.Concurrent;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace Reservas.Web.Authorization;

/// <summary>
/// Crea al vuelo una política por cada permiso Modulo.Accion, de modo que basta escribir
/// [Authorize(Policy = Permisos.ProductosEditar)] sin registrar políticas una por una (igual que VETCLINIC).
/// </summary>
public sealed class PermisoPolicyProvider : IAuthorizationPolicyProvider
{
    private readonly DefaultAuthorizationPolicyProvider _respaldo;
    private readonly ConcurrentDictionary<string, AuthorizationPolicy> _politicas = new(StringComparer.OrdinalIgnoreCase);

    public PermisoPolicyProvider(IOptions<AuthorizationOptions> opciones)
        => _respaldo = new DefaultAuthorizationPolicyProvider(opciones);

    public Task<AuthorizationPolicy> GetDefaultPolicyAsync() => _respaldo.GetDefaultPolicyAsync();

    public Task<AuthorizationPolicy?> GetFallbackPolicyAsync() => _respaldo.GetFallbackPolicyAsync();

    public async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        var registrada = await _respaldo.GetPolicyAsync(policyName);
        if (registrada is not null) return registrada;

        // Solo los nombres con formato Modulo.Accion se tratan como permisos.
        if (string.IsNullOrWhiteSpace(policyName) || !policyName.Contains('.')) return null;

        return _politicas.GetOrAdd(policyName, nombre => new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .AddRequirements(new PermisoRequirement(nombre))
            .Build());
    }
}
