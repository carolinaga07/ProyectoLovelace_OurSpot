namespace OurSpot.Models.DTOs;

public class ReporteGeneralDto
{
    public int Realizados { get; set; }
    public int Proximos { get; set; }
    public int Cancelados { get; set; }
    public int Publicos { get; set; }
    public int Privados { get; set; }

    public List<EventosMensualesDto> EventosMensuales { get; set; } = new();
    public List<EventosTipoDto> EventosTipos { get; set; } = new();
    public List<PaquetesReporteDto> Paquetes { get; set; } = new();
    public List<ProveedoresReporteDto> Proveedores { get; set; } = new();
}

public class EventosMensualesDto
{
    public string Mes { get; set; } = string.Empty;
    public int Realizados { get; set; }
    public int Proximos { get; set; }
    public int Cancelados { get; set; }
}

public class EventosTipoDto
{
    public string Tipo { get; set; } = string.Empty;
    public int Cantidad { get; set; }
}

public class PaquetesReporteDto
{
    public string Categoria { get; set; } = string.Empty;
    public int Cantidad { get; set; }
}

public class ProveedoresReporteDto
{
    public int ProveedorId { get; set; }
    public string Proveedor { get; set; } = string.Empty;
    public string Servicio { get; set; } = string.Empty;
    public int Eventos { get; set; }
    public double? Calificacion { get; set; }
}
