using Reservas.Domain.Common;

namespace Reservas.Domain.Entities;

public class Mesa : EntidadBase
{
    public const int CapacidadMaxima = 50;

    private Mesa() { Numero = string.Empty; }

    public Mesa(string numero, int capacidad)
    {
        Numero = string.Empty;
        Actualizar(numero, capacidad);
    }

    public int RestauranteId { get; private set; }
    public string Numero { get; private set; }
    public int Capacidad { get; private set; }
    public bool Activa { get; private set; } = true;

    public void Actualizar(string numero, int capacidad)
    {
        if (string.IsNullOrWhiteSpace(numero)) throw new DomainException("El número o nombre de la mesa es obligatorio.");
        if (numero.Trim().Length > 20) throw new DomainException("El número de la mesa no puede superar 20 caracteres.");
        if (capacidad < 1 || capacidad > CapacidadMaxima)
            throw new DomainException($"La capacidad debe estar entre 1 y {CapacidadMaxima} personas.");

        Numero = numero.Trim();
        Capacidad = capacidad;
    }

    public void Activar() => Activa = true;

    public void Desactivar() => Activa = false;
}
