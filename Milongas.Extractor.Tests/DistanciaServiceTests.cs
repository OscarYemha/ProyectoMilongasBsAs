using Milongas.Extractor.Models;
using Milongas.Extractor.Services;

namespace Milongas.Extractor.Tests;

public class DistanciaServiceTests
{
    private const double LatObelisco = -34.6037;
    private const double LonObelisco = -58.3816;

    private readonly DistanciaService servicio = new();

    private static Milonga ConUbicacion(string nombre, double? lat, double? lon) =>
        new() { Nombre = nombre, Latitud = lat, Longitud = lon };

    [Fact]
    public void CalcularDistancias_MismoPunto_DaCero()
    {
        var milongas = new List<Milonga> { ConUbicacion("Obelisco", LatObelisco, LonObelisco) };

        servicio.CalcularDistancias(milongas, LatObelisco, LonObelisco);

        Assert.Equal(0, milongas[0].DistanciaKm!.Value, precision: 6);
    }

    [Theory]
    [InlineData(-34.6083, -58.3712, 1.08)]  // Plaza de Mayo
    [InlineData(-34.9205, -57.9536, 52.63)] // La Plata
    public void CalcularDistancias_PuntosConocidos_DaLaDistanciaEnKm(
        double lat, double lon, double esperadoKm)
    {
        var milongas = new List<Milonga> { ConUbicacion("Destino", lat, lon) };

        servicio.CalcularDistancias(milongas, LatObelisco, LonObelisco);

        Assert.Equal(esperadoKm, milongas[0].DistanciaKm!.Value, precision: 2);
    }

    [Fact]
    public void CalcularDistancias_SinCoordenadas_DejaLaDistanciaEnNull()
    {
        var milongas = new List<Milonga>
        {
            ConUbicacion("Sin latitud", null, LonObelisco),
            ConUbicacion("Sin longitud", LatObelisco, null),
        };
        milongas[0].DistanciaKm = 5;

        servicio.CalcularDistancias(milongas, LatObelisco, LonObelisco);

        Assert.All(milongas, m => Assert.Null(m.DistanciaKm));
    }

    [Fact]
    public void OrdenarPorDistancia_OrdenaDeMenorAMayorYDejaLasSinDistanciaAlFinal()
    {
        var milongas = new List<Milonga>
        {
            new() { Nombre = "Lejos", DistanciaKm = 12.5 },
            new() { Nombre = "Sin datos", DistanciaKm = null },
            new() { Nombre = "Cerca", DistanciaKm = 0.8 },
            new() { Nombre = "Media", DistanciaKm = 4 },
        };

        List<Milonga> ordenadas = servicio.OrdenarPorDistancia(milongas);

        Assert.Equal(
            new[] { "Cerca", "Media", "Lejos", "Sin datos" },
            ordenadas.Select(m => m.Nombre));
    }
}
