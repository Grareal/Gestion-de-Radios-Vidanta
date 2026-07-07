using System.Security.Claims;
using GestionDeRadios.Web.Data;
using GestionDeRadios.Web.Domain;
using GestionDeRadios.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GestionDeRadios.Web.Pages.Accesorios;

[Authorize(Policy = "PuedeEditar")]
public class CreateModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly EmpleadoService _empleados;
    public CreateModel(AppDbContext db, EmpleadoService empleados) { _db = db; _empleados = empleados; }

    [BindProperty] public RegistroAccesorio Input { get; set; } = new() { Fecha = DateTime.Today, Cantidad = 1 };
    public SelectList Estatuses { get; set; } = default!;

    public async Task OnGetAsync()
    {
        await CargarEstatusAsync();
        Input.EstatusId = await _db.Estatus.Where(e => e.Clave == "PENDIENTE")
            .Select(e => e.EstatusId).FirstOrDefaultAsync();
    }

    public async Task<IActionResult> OnGetEmpleadoAsync(string clave)
    {
        var e = await _empleados.BuscarPorClaveNominaAsync(clave);
        if (e == null) return new JsonResult(new { ok = false });
        return new JsonResult(new { ok = true, nombre = e.NombreCompleto, departamento = e.Departamento });
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (Input.EstatusId == 0)
            ModelState.AddModelError("Input.EstatusId", "Selecciona un estatus.");
        if (!ModelState.IsValid) { await CargarEstatusAsync(); return Page(); }

        Input.ClaveNomina = string.IsNullOrWhiteSpace(Input.ClaveNomina) ? null : Input.ClaveNomina.Trim();
        Input.Origen = "APP";
        Input.CreadoPor = User.FindFirstValue(ClaimTypes.Name);
        Input.CreadoEn = DateTime.Now;
        _db.Accesorios.Add(Input);
        await _db.SaveChangesAsync();

        Input.Folio = $"ACC-{Input.Fecha.Year}-{Input.RegistroAccesorioId:D5}";
        await _db.SaveChangesAsync();

        TempData["Ok"] = $"Accesorio {Input.Folio} registrado.";
        return RedirectToPage("Index");
    }

    private async Task CargarEstatusAsync()
        => Estatuses = new SelectList(
            await _db.Estatus.Where(e => e.Activo).OrderBy(e => e.Orden).ToListAsync(),
            "EstatusId", "Nombre", Input.EstatusId);
}
