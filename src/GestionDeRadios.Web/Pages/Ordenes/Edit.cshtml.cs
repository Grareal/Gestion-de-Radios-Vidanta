using System.Security.Claims;
using GestionDeRadios.Web.Data;
using GestionDeRadios.Web.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GestionDeRadios.Web.Pages.Ordenes;

[Authorize(Policy = "PuedeEditar")]
public class EditModel : PageModel
{
    private readonly AppDbContext _db;
    public EditModel(AppDbContext db) => _db = db;

    [BindProperty] public InputModel Input { get; set; } = new();
    public SelectList Estatuses { get; set; } = default!;
    public string? Folio { get; set; }

    public class InputModel
    {
        public int OrdenServicioId { get; set; }
        public DateTime Fecha { get; set; }
        public string? Serie { get; set; }
        public string? NumeroInventario { get; set; }
        public string? Marca { get; set; }
        public string? Modelo { get; set; }
        public string? Canal { get; set; }
        public string? ClaveNomina { get; set; }
        public string? NombreColaborador { get; set; }
        public string? Departamento { get; set; }
        public string? Correo { get; set; }
        public string? Extension { get; set; }
        public string? ObservacionesFalla { get; set; }
        public int EstatusId { get; set; }
        public DateTime? FechaReparacion { get; set; }
        public string? PaseSalida { get; set; }
        public string? FolioBaja { get; set; }
        public string? TicketRecuperacion { get; set; }
        public string? Ods { get; set; }
        public string? PartesEmpleadas { get; set; }
        public string? Listado { get; set; }
        public string? ResguardoObserv { get; set; }
        public string? TicketAsignacion { get; set; }
    }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var o = await _db.Ordenes.Include(x => x.Radio).FirstOrDefaultAsync(x => x.OrdenServicioId == id);
        if (o == null) return NotFound();
        Folio = o.Folio ?? ("#" + o.OrdenServicioId);

        Input = new InputModel
        {
            OrdenServicioId = o.OrdenServicioId, Fecha = o.Fecha,
            Serie = o.Radio?.Serie, NumeroInventario = o.Radio?.NumeroInventario,
            Marca = o.Radio?.Marca, Modelo = o.Radio?.Modelo, Canal = o.Radio?.Canal,
            ClaveNomina = o.ClaveNomina, NombreColaborador = o.NombreColaborador,
            Departamento = o.Departamento, Correo = o.Correo, Extension = o.Extension,
            ObservacionesFalla = o.ObservacionesFalla, EstatusId = o.EstatusId,
            FechaReparacion = o.FechaReparacion, PaseSalida = o.PaseSalida, FolioBaja = o.FolioBaja,
            TicketRecuperacion = o.TicketRecuperacion, Ods = o.Ods, PartesEmpleadas = o.PartesEmpleadas,
            Listado = o.Listado, ResguardoObserv = o.ResguardoObserv, TicketAsignacion = o.TicketAsignacion
        };
        await CargarEstatusAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var o = await _db.Ordenes.Include(x => x.Radio)
            .FirstOrDefaultAsync(x => x.OrdenServicioId == Input.OrdenServicioId);
        if (o == null) return NotFound();

        if (!ModelState.IsValid) { Folio = o.Folio; await CargarEstatusAsync(); return Page(); }

        // Radio
        o.Radio ??= new Radio();
        o.Radio.Serie = Input.Serie?.Trim();
        o.Radio.NumeroInventario = Input.NumeroInventario?.Trim();
        o.Radio.Marca = Input.Marca?.Trim();
        o.Radio.Modelo = Input.Modelo?.Trim();
        o.Radio.Canal = Input.Canal?.Trim();

        o.Fecha = Input.Fecha;
        o.ClaveNomina = string.IsNullOrWhiteSpace(Input.ClaveNomina) ? null : Input.ClaveNomina.Trim();
        o.NombreColaborador = Input.NombreColaborador?.Trim();
        o.Departamento = Input.Departamento?.Trim();
        o.Correo = Input.Correo?.Trim();
        o.Extension = Input.Extension?.Trim();
        o.ObservacionesFalla = Input.ObservacionesFalla?.Trim();
        o.FechaReparacion = Input.FechaReparacion;
        o.PaseSalida = Input.PaseSalida?.Trim();
        o.FolioBaja = Input.FolioBaja?.Trim();
        o.TicketRecuperacion = Input.TicketRecuperacion?.Trim();
        o.Ods = Input.Ods?.Trim();
        o.PartesEmpleadas = Input.PartesEmpleadas?.Trim();
        o.Listado = Input.Listado?.Trim();
        o.ResguardoObserv = Input.ResguardoObserv?.Trim();
        o.TicketAsignacion = Input.TicketAsignacion?.Trim();

        if (Input.EstatusId != 0 && Input.EstatusId != o.EstatusId)
        {
            var anterior = o.EstatusId;
            o.EstatusId = Input.EstatusId;
            _db.Historial.Add(new HistorialEstatus
            {
                OrdenServicioId = o.OrdenServicioId,
                EstatusAnteriorId = anterior,
                EstatusNuevoId = Input.EstatusId,
                Comentario = "Cambio desde edición.",
                UsuarioId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : null,
                CreadoEn = DateTime.Now
            });
        }

        o.ModificadoPor = User.FindFirstValue(ClaimTypes.Name);
        o.ModificadoEn = DateTime.Now;
        await _db.SaveChangesAsync();

        TempData["Ok"] = "Registro actualizado.";
        return RedirectToPage("Details", new { id = o.OrdenServicioId });
    }

    private async Task CargarEstatusAsync()
        => Estatuses = new SelectList(
            await _db.Estatus.Where(e => e.Activo).OrderBy(e => e.Orden).ToListAsync(),
            "EstatusId", "Nombre", Input.EstatusId);
}
