using APIVideoJuegos.Features.Generos;

namespace APIVideoJuegos.Features.Juegos.DTOS;

public record CreateJuegoDto(
    string Titulo,
    string Slug,
    string? Descripcion,
    decimal PrecioBase,
    int DescuentoPorcentaje,
    DateTime? FechaLanzamiento,
    int? IdDesarrollador,
    int? IdEditor,
    string? ImagenUrl = null,
    string? TrailerUrl = null
);

public record UpdateJuegoDto(
    string Titulo,
    string Slug,
    string? Descripcion,
    decimal PrecioBase,
    int DescuentoPorcentaje,
    DateTime? FechaLanzamiento,
    int? IdDesarrollador,
    int? IdEditor,
    string? ImagenUrl = null,
    string? TrailerUrl = null
);

public record JuegoResponseDto(
    int IdJuego,
    string Titulo,
    string Slug,
    string? Descripcion,
    decimal PrecioBase,
    int DescuentoPorcentaje,
    DateTime? FechaLanzamiento,
    int? IdDesarrollador,
    int? IdEditor,
    string? ImagenUrl,
    string? TrailerUrl,
    IEnumerable<Genero>? Generos = null
);

public record RawgSearchResultDto(
    int RawgId,
    string Titulo,
    string Slug,
    string? ImagenUrl,
    string? FechaLanzamiento,
    IEnumerable<string> Generos
);

public record RawgDetailDto(
    int RawgId,
    string Titulo,
    string Slug,
    string? Descripcion,
    string? ImagenUrl,
    string? FechaLanzamiento,
    IEnumerable<string> Generos
);
