using System.Security.Claims;
using GestionDeRadios.Web.Data;
using GestionDeRadios.Web.Domain;
using GestionDeRadios.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GestionDeRadios.Web.Pages.Ordenes;

[Authorize(Policy = "PuedeEditar")]
public class CreateModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly EmpleadoService _empleados;
    public CreateModel(AppDbContext db, EmpleadoService empleados) { _db = db; _empleados = empleados; }

    [BindProperty] public InputModel Input { get; set; } = new();
    public SelectList Estatuses { get; set; } = default!;

    public class InputModel
    {
        public DateTime Fecha { get; set; } = DateTime.Today;
        // Radio
        public string? Serie { get; set; }
        public string? NumeroInventario { get; set; }
        public string? Marca { get; set; }
        public string? Modelo { get; set; }
        public string? Canal { get; set; }
        // Colaborador
        public string? ClaveNomina { get; set; }
        public string? NombreColaborador { get; set; }
        public string? Departamento { get; set; }
        public string? Correo { get; set; }
        public string? Extension { get; set; }
        // Servicio
        public string? ObservacionesFalla { get; set; }
        public int EstatusId { get; set; }
    }

    public async Task OnGetAsync()
    {
        await CargarEstatusAsync();
        Input.EstatusId = await _db.Estatus.Where(e => e.Clave == "PENDIENTE")
            .Select(e => e.EstatusId).FirstOrDefaultAsync();
    }

    // AJAX: busca el colaborador en el origen de RH (solo lectura).
    public async Task<IActionResult> OnGetEmpleadoAsync(string clave)
    {
        var e = await _empleados.BuscarPorClaveNominaAsync(clave);
        if (e == null) return new JsonResult(new { ok = false });
        return new JsonResult(new
        {
            ok = true,
            nombre = e.NombreCompleto,
            departamento = e.Departamento,
            baja = e.FechaBaja.HasValue
        });
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (string.IsNullOrWhiteSpace(Input.Serie) && string.IsNullOrWhiteSpace(Input.NumeroInventario))
            ModelState.AddModelError("Input.Serie", "Indica al menos la serie o el ID del radio.");
        if (Input.EstatusId == 0)
            ModelState.AddModelError("Input.EstatusId", "Selecciona un estatus.");

        if (!ModelState.IsValid) { await CargarEstatusAsync(); return Page(); }

        // 1) Radio: reutiliza por serie si existe.
        Radio? radio = null;
        var serie = Input.Serie?.Trim();
        if (!string.IsNullOrEmpty(serie))
            radio = await _db.Radios.FirstOrDefaultAsync(r => r.Serie == serie);
        if (radio == null)
        {
            radio = new Radio { Serie = serie };
            _db.Radios.Add(radio);
        }
        radio.NumeroInventario = Input.NumeroInventario?.Trim() ?? radio.NumeroInventario;
        radio.Marca = Input.Marca?.Trim() ?? radio.Marca;
        radio.Modelo = Input.Modelo?.Trim() ?? radio.Modelo;
        radio.Canal = Input.Canal?.Trim() ?? radio.Canal;

        // 2) Colaborador cache (solo en GestionDeRadios).
        var clave = Input.ClaveNomina?.Trim();
        if (!string.IsNullOrEmpty(clave))
            await UpsertColaboradorAsync(clave);

        // 3) Orden de servicio.
        var orden = new OrdenServicio
        {
            Radio = radio,
            Fecha = Input.Fecha,
            ClaveNomina = string.IsNullOrEmpty(clave) ? null : clave,
            NombreColaborador = Input.NombreColaborador?.Trim(),
            Correo = Input.Correo?.Trim(),
            Extension = Input.Extension?.Trim(),
            Departamento = Input.Departamento?.Trim(),
            ObservacionesFalla = Input.ObservacionesFalla?.Trim(),
            EstatusId = Input.EstatusId,
            Origen = "APP",
            CreadoPor = User.FindFirstValue(ClaimTypes.Name),
            CreadoEn = DateTime.Now
        };
        _db.Ordenes.Add(orden);
        await _db.SaveChangesAsync();

        orden.Folio = $"OS-{orden.Fecha.Year}-{orden.OrdenServicioId:D5}";
        _db.Historial.Add(new HistorialEstatus
        {
            OrdenServicioId = orden.OrdenServicioId,
            EstatusAnteriorId = null,
            EstatusNuevoId = orden.EstatusId,
            Comentario = "Registro creado.",
            UsuarioId = CurrentUserId(),
            CreadoEn = DateTime.Now
        });
        await _db.SaveChangesAsync();

        TempData["Ok"] = $"Registro {orden.Folio} creado correctamente.";
        return RedirectToPage("Details", new { id = orden.OrdenServicioId });
    }

    private async Task UpsertColaboradorAsync(string clave)
    {
        var col = await _db.Colaboradores.FirstOrDefaultAsync(c => c.ClaveNomina == clave);
        var info = await _empleados.BuscarPorClaveNominaAsync(clave);
        if (col == null)
        {
            col = new Colaborador { ClaveNomina = clave };
            _db.Colaboradores.Add(col);
        }
        if (info != null)
        {
            col.EmpClave = info.EmpClave; col.Empresa = info.Empresa;
            col.Paterno = info.Paterno; col.Materno = info.Materno; col.Nombre = info.Nombre;
            col.Departamento = info.Departamento; col.Puesto = info.Puesto;
            col.FechaBaja = info.FechaBaja;
        }
        // correo/extension capturados a mano tienen prioridad
        if (!string.IsNullOrWhiteSpace(Input.Correo)) col.Correo = Input.Correo.Trim();
        if (!string.IsNullOrWhiteSpace(Input.Extension)) col.Extension = Input.Extension.Trim();
        col.ActualizadoEn = DateTime.Now;
    }

    private int? CurrentUserId()
        => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    private async Task CargarEstatusAsync()
        => Estatuses = new SelectList(
            await _db.Estatus.Where(e => e.Activo).OrderBy(e => e.Orden).ToListAsync(),
            "EstatusId", "Nombre", Input.EstatusId);
}
