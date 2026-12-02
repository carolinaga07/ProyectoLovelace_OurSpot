using Microsoft.EntityFrameworkCore;
using OurSpot.Context;
using OurSpot.Models;
using OurSpot.Models.DTOs;

namespace OurSpot.Services;

public class ReportesService(IDbContextFactory<Contexto> contextFactory)
{
    private static readonly string[] Meses =
    {
        "Ene", "Feb", "Mar", "Abr", "May", "Jun", "Jul", "Ago", "Sep", "Oct", "Nov", "Dic"
    };

    private static readonly string[] Categorias =
    {
        "Aniversario", "Boda", "Cumpleaños", "Celebración Religiosa", "Graduación", "Funeral"
    };

    public async Task<List<int>> ObtenerAnios()
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        var anios = await contexto.Eventos
            .Where(e => !e.Eliminado)
            .Select(e => e.FechaInicio.Year)
            .Distinct()
            .ToListAsync();

        if (!anios.Contains(DateTime.Now.Year))
            anios.Add(DateTime.Now.Year);

        return anios.OrderByDescending(a => a).ToList();
    }

    public async Task<ReporteGeneralDto> ObtenerReporte(int anio)
    {
        await using var contexto = await contextFactory.CreateDbContextAsync();

        var eventos = await contexto.Eventos
            .AsNoTracking()
            .Where(e => !e.Eliminado && e.FechaInicio.Year == anio)
            .ToListAsync();

        var ahora = DateTime.Now;

        var reporte = new ReporteGeneralDto
        {
            Realizados = eventos.Count(e => e.Estado == "Finalizado"),
            Proximos = eventos.Count(e => EsProximo(e, ahora)),
            Cancelados = eventos.Count(e => e.Estado == "Cancelado"),
            Publicos = eventos.Count(e => EsPublico(e.Tipo)),
            Privados = eventos.Count(e => EsPrivado(e.Tipo))
        };

        // Eventos por mes
        reporte.EventosMensuales = Enumerable.Range(1, 12).Select(mes => new EventosMensualesDto
        {
            Mes = Meses[mes - 1],
            Realizados = eventos.Count(e => e.FechaInicio.Month == mes && e.Estado == "Finalizado"),
            Proximos = eventos.Count(e => e.FechaInicio.Month == mes && EsProximo(e, ahora)),
            Cancelados = eventos.Count(e => e.FechaInicio.Month == mes && e.Estado == "Cancelado")
        }).ToList();

        // Eventos por tipo
        reporte.EventosTipos = new()
        {
            new EventosTipoDto { Tipo = "Públicos", Cantidad = reporte.Publicos },
            new EventosTipoDto { Tipo = "Privados", Cantidad = reporte.Privados }
        };

        // Paquetes más solicitados
        reporte.Paquetes = Categorias.Select(categoria => new PaquetesReporteDto
        {
            Categoria = categoria,
            Cantidad = eventos.Count(e => string.Equals(e.Categoria.Trim(), categoria, StringComparison.OrdinalIgnoreCase))
        }).ToList();

        // Proveedores relacionados con eventos finalizados
        var detalles = await contexto.EventosDetalles
            .AsNoTracking()
            .Include(d => d.Evento)
                .ThenInclude(e => e!.calificacionEventos)
            .Include(d => d.Contrataciones)
                .ThenInclude(c => c!.ProveedorEntidad)
            .Where(d => d.Evento != null &&
                !d.Evento.Eliminado &&
                d.Evento.Estado == "Finalizado" &&
                d.Evento.FechaInicio.Year == anio &&
                d.Contrataciones != null &&
                d.Contrataciones.ProveedorEntidad != null &&
                !d.Contrataciones.ProveedorEntidad.Eliminado &&
                d.EstadoConfirmacion != "Rechazado")
            .AsSplitQuery()
            .ToListAsync();

        reporte.Proveedores = detalles
            .GroupBy(d => d.Contrataciones!.ProveedorEntidad!.Id)
            .Select(grupo =>
            {
                var proveedor = grupo.First().Contrataciones!.ProveedorEntidad!;

                var eventosProveedor = grupo
                    .Select(d => d.Evento!)
                    .DistinctBy(e => e.EventoId)
                    .ToList();

                var calificacion = eventosProveedor
                    .SelectMany(e => e.calificacionEventos)
                    .Select(c => (double?)c.Estrellas)
                    .Average();

                return new ProveedoresReporteDto
                {
                    ProveedorId = proveedor.Id,
                    Proveedor = proveedor.Nombre,
                    Servicio = proveedor.Servicio,
                    Eventos = eventosProveedor.Count,
                    Calificacion = calificacion
                };
            })
            .OrderByDescending(p => p.Eventos)
            .ThenByDescending(p => p.Calificacion)
            .Take(5)
            .ToList();

        return reporte;
    }

    private static bool EsProximo(Evento evento, DateTime ahora)
    {
        return evento.Estado == "Pendiente" &&
            evento.FechaInicio.ToDateTime(evento.HoraInicio) > ahora;
    }

    private static bool EsPublico(string tipo)
    {
        return string.Equals(tipo.Trim(), "Publico", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(tipo.Trim(), "Público", StringComparison.OrdinalIgnoreCase);
    }

    private static bool EsPrivado(string tipo)
    {
        return string.Equals(tipo.Trim(), "Privado", StringComparison.OrdinalIgnoreCase);
    }
}
