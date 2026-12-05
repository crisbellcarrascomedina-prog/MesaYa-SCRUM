using System.Xml.Linq;

namespace Reservas.Tests;

/// <summary>Dependencias entre capas de la Arquitectura Limpia: el dominio no depende de nada y las capas externas apuntan hacia adentro.</summary>
public class ArquitecturaTests
{
    private static readonly string Raiz = BuscarRaiz();

    private static string BuscarRaiz()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !dir.GetFiles("*.sln").Any()) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("No se encontró la raíz de la solución (.sln).");
    }

    private static string[] Referencias(string proyecto)
    {
        var ruta = Path.Combine(Raiz, "src", proyecto, proyecto + ".csproj");
        return XDocument.Load(ruta)
            .Descendants("ProjectReference")
            .Select(e => Path.GetFileNameWithoutExtension(((string)e.Attribute("Include")!).Replace('\\', '/')))
            .OrderBy(x => x)
            .ToArray();
    }

    [Fact]
    public void Domain_NoDependeDeNingunaCapa()
        => Assert.Empty(Referencias("Reservas.Domain"));

    [Fact]
    public void Application_DependeSoloDeDomain()
        => Assert.Equal(new[] { "Reservas.Domain" }, Referencias("Reservas.Application"));

    [Fact]
    public void Infrastructure_DependeDeApplication()
        => Assert.Equal(new[] { "Reservas.Application" }, Referencias("Reservas.Infrastructure"));

    [Fact]
    public void Web_DependeDeApplicationEInfrastructure()
        => Assert.Equal(new[] { "Reservas.Application", "Reservas.Infrastructure" }, Referencias("Reservas.Web"));

    [Fact]
    public void Api_DependeDeApplicationEInfrastructure()
        => Assert.Equal(new[] { "Reservas.Application", "Reservas.Infrastructure" }, Referencias("Reservas.Api"));
}
