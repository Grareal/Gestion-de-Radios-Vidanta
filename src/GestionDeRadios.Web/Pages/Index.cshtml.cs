using GestionDeRadios.Web.Data;
using GestionDeRadios.Web.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GestionDeRadios.Web.Pages;

[Authorize(Policy = "SoloAdmin")]
public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    public IndexModel(AppDbContext db) => _db = db;

    public int Anio { get; set; }
    public int TotalAnio { get; set; }
    public int EnProceso { get; set; }
    public int Bajas { get; set; }
    public int Terminados { get; set; }
    public List<EstatusConteo> PorEstatus { get; set; } = new();
    public List<OrdenServicio> Recientes { get; set; } = new();

    public record EstatusConteo(string Estatus, string? Color, int Total);

    public async Task OnGetAsync(int? anio)
    {
        Anio = anio ?? DateTime.Now.Year;

        var q = _db.Ordenes.Where(o => o.Anio == Anio);

        TotalAnio = await q.CountAsync();
        EnProceso = await q.CountAsync(o => o.Estatus!.Grupo == "RECIBIDO" || o.Estatus!.Grupo == "EN_PROCESO");
        Bajas = await q.CountAsync(o => o.Estatus!.Grupo == "BAJA");
        Terminados = await q.CountAsync(o => o.Estatus!.Grupo == "TERMINADO");

        PorEstatus = await q
            .GroupBy(o => new { o.Estatus!.Nombre, o.Estatus.Color, o.Estatus.Orden })
            .OrderBy(g => g.Key.Orden)
            .Select(g => new EstatusConteo(g.Key.Nombre, g.Key.Color, g.Count()))
            .ToListAsync();

        Recientes = await _db.Ordenes
            .Include(o => o.Estatus).Include(o => o.Radio)
            .OrderByDescending(o => o.OrdenServicioId)
            .Take(12).ToListAsync();
    }
}
