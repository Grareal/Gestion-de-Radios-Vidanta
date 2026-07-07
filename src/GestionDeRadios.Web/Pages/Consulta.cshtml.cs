using GestionDeRadios.Web.Data;
using GestionDeRadios.Web.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GestionDeRadios.Web.Pages;

[AllowAnonymous]
public class ConsultaModel : PageModel
{
    private readonly AppDbContext _db;
    public ConsultaModel(AppDbContext db) => _db = db;

    [BindProperty(SupportsGet = true)] public string? Clave { get; set; }
    public bool Busco { get; set; }
    public string? Nombre { get; set; }
    public List<OrdenServicio> Radios { get; set; } = new();

    public async Task OnGetAsync()
    {
        if (string.IsNullOrWhiteSpace(Clave)) return;
        Busco = true;
        var clave = Clave.Trim();

        Radios = await _db.Ordenes
            .Include(o => o.Estatus).Include(o => o.Radio)
            .Where(o => o.ClaveNomina == clave && o.Estatus!.VisibleUsuario)
            .OrderByDescending(o => o.Fecha).ThenByDescending(o => o.OrdenServicioId)
            .ToListAsync();

        Nombre = Radios.Select(r => r.NombreColaborador).FirstOrDefault(n => !string.IsNullOrWhiteSpace(n));
    }
}
