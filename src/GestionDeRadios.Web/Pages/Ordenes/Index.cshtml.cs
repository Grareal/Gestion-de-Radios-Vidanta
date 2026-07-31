using GestionDeRadios.Web.Data;
using GestionDeRadios.Web.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GestionDeRadios.Web.Pages.Ordenes;

[Authorize(Policy = "SoloAdmin")]
public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    public IndexModel(AppDbContext db) => _db = db;

    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public int? EstatusId { get; set; }
    [BindProperty(SupportsGet = true)] public int? Anio { get; set; }
    [BindProperty(SupportsGet = true)] public int Pagina { get; set; } = 1;

    public const int PorPagina = 25;
    public int TotalPaginas { get; set; }
    public int TotalRegistros { get; set; }

    public List<OrdenServicio> Items { get; set; } = new();
    public SelectList Estatuses { get; set; } = default!;
    public List<int> Anios { get; set; } = new();

    public async Task OnGetAsync()
    {
        var q = _db.Ordenes.Include(o => o.Estatus).Include(o => o.Radio).AsQueryable();

        if (Anio.HasValue) q = q.Where(o => o.Anio == Anio);
        if (EstatusId.HasValue) q = q.Where(o => o.EstatusId == EstatusId);
        if (!string.IsNullOrWhiteSpace(Q))
        {
            var t = Q.Trim();
            q = q.Where(o =>
                (o.Radio!.Serie != null && o.Radio.Serie.Contains(t)) ||
                (o.Radio!.NumeroInventario != null && o.Radio.NumeroInventario.Contains(t)) ||
                (o.NombreColaborador != null && o.NombreColaborador.Contains(t)) ||
                (o.ClaveNomina != null && o.ClaveNomina.Contains(t)) ||
                (o.Departamento != null && o.Departamento.Contains(t)) ||
                (o.Folio != null && o.Folio.Contains(t)));
        }

        TotalRegistros = await q.CountAsync();
        TotalPaginas = Math.Max(1, (int)Math.Ceiling(TotalRegistros / (double)PorPagina));
        if (Pagina < 1) Pagina = 1;
        if (Pagina > TotalPaginas) Pagina = TotalPaginas;

        Items = await q.OrderByDescending(o => o.Fecha).ThenByDescending(o => o.OrdenServicioId)
            .Skip((Pagina - 1) * PorPagina).Take(PorPagina).ToListAsync();

        Estatuses = new SelectList(
            await _db.Estatus.Where(e => e.Activo).OrderBy(e => e.Orden).ToListAsync(),
            "EstatusId", "Nombre", EstatusId);

        Anios = await _db.Ordenes.Select(o => o.Anio).Distinct().OrderByDescending(a => a).ToListAsync();
    }
}
