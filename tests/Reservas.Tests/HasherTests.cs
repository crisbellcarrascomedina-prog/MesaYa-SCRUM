using Reservas.Infrastructure.Seguridad;

namespace Reservas.Tests;

/// <summary>Hash de contraseñas: nunca se guarda la contraseña en claro.</summary>
public class HasherTests
{
    private readonly Pbkdf2PasswordHasher _hasher = new();

    [Fact]
    public void Hash_NoContieneLaContrasena_Y_Verifica()
    {
        var hash = _hasher.Hash("Admin123!");

        Assert.DoesNotContain("Admin123!", hash);
        Assert.True(_hasher.Verificar(hash, "Admin123!"));
        Assert.False(_hasher.Verificar(hash, "admin123!"));
    }

    [Fact]
    public void MismaContrasena_GeneraHashesDistintos_PorLaSal()
        => Assert.NotEqual(_hasher.Hash("Clave1234"), _hasher.Hash("Clave1234"));

    [Theory]
    [InlineData("")]
    [InlineData("texto-plano")]
    [InlineData("v1.100000.@@@.@@@")]
    public void HashMalFormado_NoVerifica(string almacenado)
        => Assert.False(_hasher.Verificar(almacenado, "x"));
}
