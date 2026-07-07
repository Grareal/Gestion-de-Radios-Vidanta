using System.Security.Claims;
using GestionDeRadios.Web.Data;
using GestionDeRadios.Web.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GestionDeRadios.Web.Pages.Accesorios;

[Authorize(Policy = "PuedeEditar")]
public class EditModel : PageModel
{
    private readonly AppDbContext _db;
    public EditModel(AppDbContext db) => _db = db;

    [BindProperty] public RegistroAccesorio Input { get; set; } = new();
    public SelectList Estatuses { get; set; } = default!;

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var a = await _db.Accesorios.FindAsync(id);
        if (a == null) return NotFound();
        Input = a;
        await CargarEstatusAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var a = await _db.Accesorios.FindAsync(Input.RegistroAccesorioId);
        if (a == null) return NotFound();
        if (!ModelState.IsValid) { await CargarEstatusAsync(); return Page(); }

        a.Fecha = Input.Fecha; a.Cantidad = Input.Cantidad; a.Articulo = Input.Articulo?.Trim();
        a.TipoModelo = Input.TipoModelo?.Trim(); a.Marca = Input.Marca?.Trim();
        a.ModeloRadio = Input.ModeloRadio?.Trim(); a.Recuperar = Input.Recuperar;
        a.ClaveNomina = string.IsNullOrWhiteSpace(Input.ClaveNomina) ? null : Input.ClaveNomina.Trim();
        a.NombreColaborador = Input.NombreColaborador?.Trim(); a.Departamento = Input.Departamento?.Trim();
        a.Correo = Input.Correo?.Trim(); a.Extension = Input.Extension?.Trim();
        a.EstatusId = Input.EstatusId; a.FolioBaja = Input.FolioBaja?.Trim();
        a.Solicitud = Input.Solicitud?.Trim(); a.Requisicion = Input.Requisicion?.Trim();
        a.TicketRecuperacion = Input.TicketRecuperacion?.Trim(); a.Ticket = Input.Ticket?.Trim();
        a.SeguimientoFolio = Input.SeguimientoFolio?.Trim();
        a.ModificadoPor = User.FindFirstValue(ClaimTypes.Name); a.ModificadoEn = DateTime.Now;

        await _db.SaveChangesAsync();
        TempData["Ok"] = "Accesorio actualizado.";
        return RedirectToPage("Index");
    }

    private async Task CargarEstatusAsync()
        => Estatuses = new SelectList(
            await _db.Estatus.Where(e => e.Activo).OrderBy(e => e.Orden).ToListAsync(),
            "EstatusId", "Nombre", Input.EstatusId);
}
