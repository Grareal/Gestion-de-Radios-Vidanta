using System.ComponentModel.DataAnnotations;

namespace GestionDeRadios.Web.Domain;

public class Estatus
{
    public int EstatusId { get; set; }
    public string Clave { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Grupo { get; set; } = "";
    public string AplicaA { get; set; } = "AMBOS";
    public int Orden { get; set; }
    public string? Color { get; set; }
    public bool EsFinal { get; set; }
    public bool VisibleUsuario { get; set; }
    public bool Activo { get; set; }
}

public class Rol
{
    public int RolId { get; set; }
    public string Clave { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string? Descripcion { get; set; }
    public ICollection<Usuario> Usuarios { get; set; } = new List<Usuario>();
}

public class Usuario
{
    public int UsuarioId { get; set; }
    public string UsuarioLogin { get; set; } = "";   // columna "Usuario"
    public string NombreCompleto { get; set; } = "";
    public string? Correo { get; set; }
    public string PasswordHash { get; set; } = "";
    public int RolId { get; set; }
    public Rol? Rol { get; set; }
    public bool Activo { get; set; } = true;
    public bool DebeCambiarPwd { get; set; } = true;
    public DateTime? UltimoAcceso { get; set; }
    public DateTime CreadoEn { get; set; }
}

public class Colaborador
{
    public string ClaveNomina { get; set; } = "";
    public string? EmpClave { get; set; }
    public string? Empresa { get; set; }
    public string? Paterno { get; set; }
    public string? Materno { get; set; }
    public string? Nombre { get; set; }
    public string? NombreCompleto { get; set; }   // computed persisted
    public string? Departamento { get; set; }
    public string? Puesto { get; set; }
    public string? Correo { get; set; }
    public string? Extension { get; set; }
    public DateTime? FechaBaja { get; set; }
    public DateTime ActualizadoEn { get; set; }
}

public class Radio
{
    public int RadioId { get; set; }
    public string? Serie { get; set; }
    public string? NumeroInventario { get; set; }
    public string? Marca { get; set; }
    public string? Modelo { get; set; }
    public string? Canal { get; set; }
    public string? Observaciones { get; set; }
    public DateTime CreadoEn { get; set; }
}

public class OrdenServicio
{
    public int OrdenServicioId { get; set; }
    public string? Folio { get; set; }
    public int? RadioId { get; set; }
    public Radio? Radio { get; set; }

    [DataType(DataType.Date)]
    public DateTime Fecha { get; set; }
    public int Anio { get; set; }   // computed persisted

    public string? ClaveNomina { get; set; }
    public Colaborador? Colaborador { get; set; }
    public string? NombreColaborador { get; set; }
    public string? Correo { get; set; }
    public string? Extension { get; set; }
    public string? Departamento { get; set; }

    public string? ObservacionesFalla { get; set; }
    public int EstatusId { get; set; }
    public Estatus? Estatus { get; set; }
    public string? EstatusOriginal { get; set; }

    [DataType(DataType.Date)]
    public DateTime? FechaReparacion { get; set; }
    public string? PaseSalida { get; set; }
    public string? FolioBaja { get; set; }
    public string? TicketRecuperacion { get; set; }
    public string? Ods { get; set; }
    public string? PartesEmpleadas { get; set; }
    public string? Listado { get; set; }
    public string? ResguardoObserv { get; set; }
    public string? TicketAsignacion { get; set; }

    public string Origen { get; set; } = "APP";
    public string? HojaOrigen { get; set; }
    public int? NumeroOrigenExcel { get; set; }
    public string? CreadoPor { get; set; }
    public DateTime CreadoEn { get; set; }
    public string? ModificadoPor { get; set; }
    public DateTime? ModificadoEn { get; set; }

    public ICollection<HistorialEstatus> Historial { get; set; } = new List<HistorialEstatus>();
}

public class RegistroAccesorio
{
    public int RegistroAccesorioId { get; set; }
    public string? Folio { get; set; }

    [DataType(DataType.Date)]
    public DateTime Fecha { get; set; }
    public int Anio { get; set; }
    public string? Departamento { get; set; }
    public int? Cantidad { get; set; }
    public string? Articulo { get; set; }
    public string? TipoModelo { get; set; }
    public string? Marca { get; set; }
    public string? ModeloRadio { get; set; }
    public string? Recuperar { get; set; }
    public string? ClaveNomina { get; set; }
    public Colaborador? Colaborador { get; set; }
    public string? NombreColaborador { get; set; }
    public string? Correo { get; set; }
    public string? Extension { get; set; }
    public string? FolioBaja { get; set; }
    public string? Solicitud { get; set; }
    public string? Requisicion { get; set; }
    public string? TicketRecuperacion { get; set; }
    public int EstatusId { get; set; }
    public Estatus? Estatus { get; set; }
    public string? EstatusOriginal { get; set; }
    public string? Ticket { get; set; }
    public string? SeguimientoFolio { get; set; }
    public string Origen { get; set; } = "APP";
    public string? HojaOrigen { get; set; }
    public string? CreadoPor { get; set; }
    public DateTime CreadoEn { get; set; }
    public string? ModificadoPor { get; set; }
    public DateTime? ModificadoEn { get; set; }
}

public class HistorialEstatus
{
    public long HistorialEstatusId { get; set; }
    public int? OrdenServicioId { get; set; }
    public OrdenServicio? OrdenServicio { get; set; }
    public int? RegistroAccesorioId { get; set; }
    public RegistroAccesorio? RegistroAccesorio { get; set; }
    public int? EstatusAnteriorId { get; set; }
    public Estatus? EstatusAnterior { get; set; }
    public int EstatusNuevoId { get; set; }
    public Estatus? EstatusNuevo { get; set; }
    public string? Comentario { get; set; }
    public int? UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }
    public DateTime CreadoEn { get; set; }
}

public class Parametro
{
    public string Clave { get; set; } = "";
    public string? Valor { get; set; }
    public string? Descripcion { get; set; }
    public DateTime ModificadoEn { get; set; }
}
