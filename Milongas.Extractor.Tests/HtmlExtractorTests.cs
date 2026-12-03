using Milongas.Extractor.Models;
using Milongas.Extractor.Services;

namespace Milongas.Extractor.Tests;

public class HtmlExtractorTests
{
    private readonly HtmlExtractor extractor = new();

    private static string LeerFixture(string nombre) =>
        File.ReadAllText(
            Path.Combine(AppContext.BaseDirectory, "Fixtures", nombre));

    // El sitio separa la hora de "p. m." con espacios no separables
    // (U+202F y U+00A0). Para comparar, se normalizan a espacios comunes.
    private static string Normalizar(string texto) =>
        texto.Replace(' ', ' ').Replace(' ', ' ');

    private List<Milonga> ExtraerAgenda() =>
        extractor.ObtenerMilongas(LeerFixture("agenda-hoy-milonga.html"));

    private static string Agenda(params string[] tarjetas) =>
        "<div id=\"event-list\">" + string.Concat(tarjetas) + "</div>";

    // Tarjeta mínima con la misma estructura que usa el sitio.
    private static string Tarjeta(string extra = "", string clases = "") =>
        $"<a href=\"/buenos-aires/es/milonga/123/Prueba\" class=\"event-list-item {clases}\">" +
        "<small class=\"text-uppercase\">milonga</small>" +
        $"{extra}" +
        "<h4 class=\"font-weight-bold\">Milonga de prueba</h4>" +
        "</a>";

    [Fact]
    public void ObtenerMilongas_AgendaReal_DevuelveTodasLasTarjetas()
    {
        List<Milonga> milongas = ExtraerAgenda();

        Assert.Equal(3, milongas.Count);
        Assert.Equal(
            new[] { 498610, 496399, 495951 },
            milongas.Select(m => m.Id));
    }

    [Fact]
    public void ObtenerMilongas_MilongaDestacada_ExtraeTodosLosDatos()
    {
        Milonga milonga = ExtraerAgenda()[0];

        Assert.Equal("milonga", milonga.Tipo);
        Assert.Equal("El Milongón de La Tradicional", milonga.Nombre);
        Assert.Equal("9:00 p. m. - 1:30 a. m.", Normalizar(milonga.Horario));
        Assert.Equal("Salón Marabu", milonga.Salon);
        Assert.Equal("San Nicolas, CABA", milonga.Barrio);
        Assert.Equal("/buenos-aires/es/milonga/498610/El-Milongon-de-La-Tradicional", milonga.Link);
        Assert.Equal("/data_images/event/logo/ML392819.png", milonga.Imagen);
        Assert.True(milonga.Destacada);
        Assert.True(milonga.TieneClase);
        Assert.Equal("8:00 p. m. - 9:00 p. m.", Normalizar(milonga.HorarioClase));
        Assert.Equal(
            "Orquesta Escuela Marabú: La Tradicional Milonguera + Exhibición de bailarines",
            milonga.EventoEspecial);
    }

    [Fact]
    public void ObtenerMilongas_PracticaSinClaseNiImagen_DejaEsosCamposVacios()
    {
        Milonga practica = ExtraerAgenda()[1];

        Assert.Equal("práctica", practica.Tipo);
        Assert.Equal("BONDI", practica.Nombre);
        Assert.Equal("El Zorzal Cultural", practica.Salon);
        Assert.Equal("Balvanera, CABA", practica.Barrio);
        Assert.False(practica.Destacada);
        Assert.False(practica.TieneClase);
        Assert.Equal("", practica.HorarioClase);
        Assert.Equal("", practica.Imagen);
        Assert.Equal("", practica.EventoEspecial);
        Assert.Equal("", practica.ModalidadEntrada);
    }

    [Fact]
    public void ObtenerMilongas_EntradaALaGorra_DetectaLaModalidad()
    {
        Milonga milonga = ExtraerAgenda()[2];

        Assert.Equal("TanGlorieta Versailles.", milonga.Nombre);
        Assert.Equal("A la gorra", milonga.ModalidadEntrada);
        Assert.Equal("6:00 p. m. - 7:00 p. m.", Normalizar(milonga.HorarioClase));
    }

    [Fact]
    public void ObtenerMilongas_EntradaGratis_DetectaLaModalidad()
    {
        Milonga milonga =
            extractor.ObtenerMilongas(Agenda(Tarjeta("<small>Gratis</small>")))[0];

        Assert.Equal("Gratis", milonga.ModalidadEntrada);
    }

    [Theory]
    [InlineData("CANCELADO", true, false, false)]
    [InlineData("FINALIZÓ", false, true, false)]
    [InlineData("Abierto", false, false, true)]
    public void ObtenerMilongas_EtiquetaDeEstado_MarcaElEstadoCorrecto(
        string etiqueta, bool cancelada, bool finalizada, bool abierta)
    {
        Milonga milonga =
            extractor.ObtenerMilongas(Agenda(Tarjeta($"<span class=\"badge\">{etiqueta}</span>")))[0];

        Assert.Equal(cancelada, milonga.Cancelada);
        Assert.Equal(finalizada, milonga.Finalizada);
        Assert.Equal(abierta, milonga.Abierta);
    }

    [Fact]
    public void ObtenerMilongas_TarjetaSinEstado_NoMarcaNingunEstado()
    {
        Milonga milonga = extractor.ObtenerMilongas(Agenda(Tarjeta()))[0];

        Assert.False(milonga.Cancelada);
        Assert.False(milonga.Finalizada);
        Assert.False(milonga.Abierta);
        Assert.False(milonga.Destacada);
    }

    [Fact]
    public void ObtenerMilongas_LinkSinId_DevuelveIdCero()
    {
        string html = Agenda(
            "<a href=\"/buenos-aires/es/evento/sin-id\" class=\"event-list-item\">" +
            "<h4 class=\"font-weight-bold\">Sin datos</h4></a>");

        Milonga milonga = extractor.ObtenerMilongas(html)[0];

        Assert.Equal(0, milonga.Id);
        Assert.Equal("Sin datos", milonga.Nombre);
        Assert.Equal("", milonga.Horario);
        Assert.Equal("", milonga.Salon);
    }

    [Theory]
    [InlineData("")]
    [InlineData("<html><body><p>Sin agenda</p></body></html>")]
    [InlineData("<div id=\"event-list\"></div>")]
    public void ObtenerMilongas_SinTarjetas_DevuelveListaVacia(string html)
    {
        Assert.Empty(extractor.ObtenerMilongas(html));
    }

    [Fact]
    public void ObtenerMilongas_TarjetasFueraDeLaAgenda_LasIgnora()
    {
        string html = Tarjeta() + Agenda();

        Assert.Empty(extractor.ObtenerMilongas(html));
    }
}
