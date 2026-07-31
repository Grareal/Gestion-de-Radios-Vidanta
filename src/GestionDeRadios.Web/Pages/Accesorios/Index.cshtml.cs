using GestionDeRadios.Web.Data;
using GestionDeRadios.Web.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GestionDeRadios.Web.Pages.Accesorios;

[Authorize(Policy = "SoloAdmin")]
public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    public IndexModel(AppDbContext db) => _db = db;

    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public int? Anio { get; set; }

    public List<RegistroAccesorio> Items { get; set; } = new();
    public List<int> Anios { get; set; } = new();

    public async Task OnGetAsync()
    {
        var q = _db.Accesorios.Include(a => a.Estatus).AsQueryable();
        if (Anio.HasValue) q = q.Where(a => a.Anio == Anio);
        if (!string.IsNullOrWhiteSpace(Q))
        {
            var t = Q.Trim();
            q = q.Where(a =>
                (a.Articulo != null && a.Articulo.Contains(t)) ||
                (a.NombreColaborador != null && a.NombreColaborador.Contains(t)) ||
                (a.ClaveNomina != null && a.ClaveNomina.Contains(t)) ||
                (a.Departamento != null && a.Departamento.Contains(t)));
        }
        Items = await q.OrderByDescending(a => a.Fecha).ThenByDescending(a => a.RegistroAccesorioId)
            .Take(500).ToListAsync();
        Anios = await _db.Accesorios.Select(a => a.Anio).Distinct().OrderByDescending(a => a).ToListAsync();
    }
}
