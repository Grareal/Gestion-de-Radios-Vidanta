using System.Security.Claims;
using GestionDeRadios.Web.Data;
using GestionDeRadios.Web.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GestionDeRadios.Web.Pages.Ordenes;

[Authorize]
public class DetailsModel : PageModel
{
    private readonly AppDbContext _db;
    public DetailsModel(AppDbContext db) => _db = db;

    public OrdenServicio Orden { get; set; } = default!;
    public List<HistorialEstatus> Historial { get; set; } = new();
    public SelectList Estatuses { get; set; } = default!;

    [BindProperty] public int NuevoEstatusId { get; set; }
    [BindProperty] public string? Comentario { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var ok = await CargarAsync(id);
        return ok ? Page() : NotFound();
    }

    public async Task<IActionResult> OnPostCambiarEstatusAsync(int id)
    {
        if (!User.IsInRole("ADMIN") && !User.IsInRole("CAPTURISTA")) return Forbid();

        var orden = await _db.Ordenes.FirstOrDefaultAsync(o => o.OrdenServicioId == id);
        if (orden == null) return NotFound();

        if (NuevoEstatusId != 0 && NuevoEstatusId != orden.EstatusId)
        {
            var anterior = orden.EstatusId;
            orden.EstatusId = NuevoEstatusId;
            orden.ModificadoPor = User.FindFirstValue(ClaimTypes.Name);
            orden.ModificadoEn = DateTime.Now;

            _db.Historial.Add(new HistorialEstatus
            {
                OrdenServicioId = orden.OrdenServicioId,
                EstatusAnteriorId = anterior,
                EstatusNuevoId = NuevoEstatusId,
                Comentario = string.IsNullOrWhiteSpace(Comentario) ? null : Comentario.Trim(),
                UsuarioId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : null,
                CreadoEn = DateTime.Now
            });
            await _db.SaveChangesAsync();
            TempData["Ok"] = "Estatus actualizado.";
        }
        return RedirectToPage("Details", new { id });
    }

    private async Task<bool> CargarAsync(int id)
    {
        var orden = await _db.Ordenes
            .Include(o => o.Radio).Include(o => o.Estatus).Include(o => o.Colaborador)
            .FirstOrDefaultAsync(o => o.OrdenServicioId == id);
        if (orden == null) return false;
        Orden = orden;
        NuevoEstatusId = orden.EstatusId;

        Historial = await _db.Historial
            .Include(h => h.EstatusAnterior).Include(h => h.EstatusNuevo).Include(h => h.Usuario)
            .Where(h => h.OrdenServicioId == id)
            .OrderByDescending(h => h.HistorialEstatusId).ToListAsync();

        Estatuses = new SelectList(
            await _db.Estatus.Where(e => e.Activo).OrderBy(e => e.Orden).ToListAsync(),
            "EstatusId", "Nombre", orden.EstatusId);
        return true;
    }
}
