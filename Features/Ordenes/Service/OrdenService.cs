using APIVideoJuegos.Features.Biblioteca;
using APIVideoJuegos.Features.Biblioteca.Repository;
using APIVideoJuegos.Features.Ordenes.DTOs;
using APIVideoJuegos.Features.Ordenes.Repository;

namespace APIVideoJuegos.Features.Ordenes.Service;

public class OrdenService(IOrdenRepository repository, IBibliotecaRepository bibliotecaRepository) : IOrdenService
{
    public async Task<IEnumerable<OrdenResponseDto>> GetAllAsync()
    {
        var ordenes = await repository.GetAllAsync();
        return ordenes.Select(MapToDto);
    }

    public async Task<OrdenResponseDto?> GetByIdAsync(int id)
    {
        var orden = await repository.GetByIdAsync(id);
        return orden is null ? null : MapToDto(orden);
    }

    public async Task<IEnumerable<OrdenResponseDto>> GetByUsuarioAsync(int idUsuario)
    {
        var ordenes = await repository.GetByUsuarioIdAsync(idUsuario);
        return ordenes.Select(MapToDto);
    }

    public async Task<OrdenResponseDto> CreateAsync(CreateOrdenDto dto)
    {
        if (dto.Detalles is null || dto.Detalles.Count == 0)
        {
            throw new InvalidOperationException("La orden debe contener al menos un juego.");
        }

        var juegosEnBiblioteca = (await bibliotecaRepository.GetByUsuarioIdAsync(dto.IdUsuario))
            .Select(b => b.IdJuego)
            .ToHashSet();

        var ordenesUsuario = await repository.GetByUsuarioIdAsync(dto.IdUsuario);
        var juegosEnOrdenPendiente = ordenesUsuario
            .Where(o => string.Equals(o.Estado, "Pendiente", StringComparison.OrdinalIgnoreCase))
            .SelectMany(o => o.Detalles.Select(d => d.IdJuego))
            .ToHashSet();

        foreach (var detalle in dto.Detalles)
        {
            if (juegosEnBiblioteca.Contains(detalle.IdJuego))
            {
                throw new InvalidOperationException("Ya posees este juego en tu biblioteca.");
            }
            if (juegosEnOrdenPendiente.Contains(detalle.IdJuego))
            {
                throw new InvalidOperationException("Este juego ya se encuentra en una orden pendiente.");
            }
        }

        // Calculamos el monto total sumando los precios de los juegos agregados a la orden
        var montoTotal = dto.Detalles.Sum(d => d.PrecioComprado);

        var nuevaOrden = new Orden
        {
            IdUsuario = dto.IdUsuario,
            MontoTotal = montoTotal,
            Estado = "Pendiente",
            MetodoPago = dto.MetodoPago
        };

        var listaDetalles = dto.Detalles.Select(d => new DetalleOrden
        {
            IdJuego = d.IdJuego,
            PrecioComprado = d.PrecioComprado
        }).ToList();

        var idGenerado = await repository.CreateAsync(nuevaOrden, listaDetalles);
        var ordenCreada = await repository.GetByIdAsync(idGenerado);
        if (ordenCreada is not null)
        {
            return MapToDto(ordenCreada);
        }

        return new OrdenResponseDto(
            idGenerado,
            nuevaOrden.IdUsuario,
            nuevaOrden.MontoTotal,
            nuevaOrden.Estado,
            nuevaOrden.MetodoPago,
            DateTime.UtcNow,
            listaDetalles.Select(d => new DetalleOrdenResponseDto(0, d.IdJuego, d.PrecioComprado)).ToList()
        );
    }

    public async Task<OrdenResponseDto?> CompletarOrdenAsync(int idOrden, int idUsuarioSolicitante, bool esAdmin)
    {
        var orden = await repository.GetByIdAsync(idOrden);
        if (orden is null) return null;

        if (!esAdmin && orden.IdUsuario != idUsuarioSolicitante)
        {
            throw new UnauthorizedAccessException("No tienes permiso para completar esta orden.");
        }

        if (!string.Equals(orden.Estado, "Pendiente", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Solo se pueden comprar órdenes en estado Pendiente.");
        }

        var actualizado = await repository.UpdateEstadoAsync(idOrden, "Completado");
        if (!actualizado) return null;

        await AgregarJuegosABibliotecaAsync(orden);

        orden.Estado = "Completado";
        return MapToDto(orden);
    }

    public async Task<bool> UpdateEstadoAsync(int idOrden, string nuevoEstado)
    {
        var orden = await repository.GetByIdAsync(idOrden);
        if (orden is null) return false;

        var actualizado = await repository.UpdateEstadoAsync(idOrden, nuevoEstado);
        if (!actualizado) return false;

        if (string.Equals(nuevoEstado, "Completado", StringComparison.OrdinalIgnoreCase))
        {
            await AgregarJuegosABibliotecaAsync(orden);
        }

        return true;
    }

    public async Task<bool> DeleteAsync(int id, int idUsuarioSolicitante, bool esAdmin)
    {
        var orden = await repository.GetByIdAsync(id);
        if (orden is null) return false;

        if (!esAdmin)
        {
            if (orden.IdUsuario != idUsuarioSolicitante)
            {
                throw new UnauthorizedAccessException("No tienes permiso para cancelar esta orden.");
            }
            if (!string.Equals(orden.Estado, "Pendiente", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Solo puedes cancelar órdenes en estado Pendiente.");
            }
        }

        return await repository.DeleteAsync(id);
    }

    private async Task AgregarJuegosABibliotecaAsync(Orden orden)
    {
        foreach (var detalle in orden.Detalles)
        {
            var existente = await bibliotecaRepository.GetAsync(orden.IdUsuario, detalle.IdJuego);
            if (existente is null)
            {
                await bibliotecaRepository.AddAsync(new BibliotecaItem
                {
                    IdUsuario = orden.IdUsuario,
                    IdJuego = detalle.IdJuego,
                    HorasJugadas = 0.0m
                });
            }
        }
    }

    private static OrdenResponseDto MapToDto(Orden o) => new(
        o.IdOrden,
        o.IdUsuario,
        o.MontoTotal,
        o.Estado,
        o.MetodoPago,
        o.FechaCreacion,
        o.Detalles.Select(d => new DetalleOrdenResponseDto(d.IdDetalle, d.IdJuego, d.PrecioComprado)).ToList()
    );
}