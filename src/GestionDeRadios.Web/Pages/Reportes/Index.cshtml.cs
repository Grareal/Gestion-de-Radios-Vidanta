using ClosedXML.Excel;
using GestionDeRadios.Web.Data;
using GestionDeRadios.Web.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GestionDeRadios.Web.Pages.Reportes;

[Authorize(Policy = "SoloAdmin")]
public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    public IndexModel(AppDbContext db) => _db = db;

    [BindProperty(SupportsGet = true)] public int? Anio { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? Desde { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? Hasta { get; set; }
    [BindProperty(SupportsGet = true)] public int? EstatusId { get; set; }
    [BindProperty(SupportsGet = true)] public string? Grupo { get; set; }
    [BindProperty(SupportsGet = true)] public string? Depto { get; set; }
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }

    public SelectList Estatuses { get; set; } = default!;
    public List<int> Anios { get; set; } = new();
    public int Total { get; set; }
    public List<Agg> PorEstatus { get; set; } = new();
    public List<Agg> PorDepto { get; set; } = new();
    public List<Agg> PorAnio { get; set; } = new();
    public List<OrdenServicio> Detalle { get; set; } = new();
    public const int MaxDetalle = 500;

    public record Agg(string Etiqueta, string? Color, int Total);

    private IQueryable<OrdenServicio> BuildQuery()
    {
        var q = _db.Ordenes.AsQueryable();
        if (Anio.HasValue) q = q.Where(o => o.Anio == Anio);
        if (Desde.HasValue) q = q.Where(o => o.Fecha >= Desde.Value.Date);
        if (Hasta.HasValue) q = q.Where(o => o.Fecha <= Hasta.Value.Date);
        if (EstatusId.HasValue) q = q.Where(o => o.EstatusId == EstatusId);
        if (!string.IsNullOrWhiteSpace(Grupo)) q = q.Where(o => o.Estatus!.Grupo == Grupo);
        if (!string.IsNullOrWhiteSpace(Depto)) q = q.Where(o => o.Departamento != null && o.Departamento.Contains(Depto.Trim()));
        if (!string.IsNullOrWhiteSpace(Q))
        {
            var t = Q.Trim();
            q = q.Where(o =>
                (o.Radio!.Serie != null && o.Radio.Serie.Contains(t)) ||
                (o.NombreColaborador != null && o.NombreColaborador.Contains(t)) ||
                (o.ClaveNomina != null && o.ClaveNomina.Contains(t)));
        }
        return q;
    }

    public async Task OnGetAsync()
    {
        var q = BuildQuery();
        Total = await q.CountAsync();

        PorEstatus = (await q.GroupBy(o => new { o.Estatus!.Nombre, o.Estatus.Color, o.Estatus.Orden })
            .OrderBy(g => g.Key.Orden)
            .Select(g => new { g.Key.Nombre, g.Key.Color, Total = g.Count() }).ToListAsync())
            .Select(x => new Agg(x.Nombre, x.Color, x.Total)).ToList();

        PorDepto = (await q.Where(o => o.Departamento != null)
            .GroupBy(o => o.Departamento!)
            .Select(g => new { Depto = g.Key, Total = g.Count() })
            .OrderByDescending(x => x.Total).Take(15).ToListAsync())
            .Select(x => new Agg(x.Depto, null, x.Total)).ToList();

        PorAnio = (await q.GroupBy(o => o.Anio).OrderBy(g => g.Key)
            .Select(g => new { Anio = g.Key, Total = g.Count() }).ToListAsync())
            .Select(x => new Agg(x.Anio.ToString(), null, x.Total)).ToList();

        Detalle = await q.Include(o => o.Estatus).Include(o => o.Radio)
            .OrderByDescending(o => o.Fecha).ThenByDescending(o => o.OrdenServicioId)
            .Take(MaxDetalle).ToListAsync();

        Estatuses = new SelectList(await _db.Estatus.Where(e => e.Activo).OrderBy(e => e.Orden).ToListAsync(),
            "EstatusId", "Nombre", EstatusId);
        Anios = await _db.Ordenes.Select(o => o.Anio).Distinct().OrderByDescending(a => a).ToListAsync();
    }

    public async Task<IActionResult> OnGetExportAsync()
    {
        var rows = await BuildQuery().Include(o => o.Estatus).Include(o => o.Radio)
            .OrderByDescending(o => o.Fecha).ThenByDescending(o => o.OrdenServicioId).ToListAsync();

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Radios");
        string[] headers = { "Folio", "Fecha", "Serie", "ID/Inventario", "Marca", "Modelo", "Canal",
            "N° Col", "Colaborador", "Correo", "Ext", "Departamento", "Falla", "Estatus", "Estatus original",
            "Fecha reparación", "Pase salida", "Folio baja", "Ticket recuperación", "ODS", "Partes empleadas",
            "Ticket asignación", "Hoja origen" };
        for (int c = 0; c < headers.Length; c++) ws.Cell(1, c + 1).Value = headers[c];
        var head = ws.Range(1, 1, 1, headers.Length);
        head.Style.Font.Bold = true;
        head.Style.Fill.BackgroundColor = XLColor.FromHtml("#1F2937");
        head.Style.Font.FontColor = XLColor.White;

        int r = 2;
        foreach (var o in rows)
        {
            int c = 1;
            ws.Cell(r, c++).Value = o.Folio;
            ws.Cell(r, c++).Value = o.Fecha;
            ws.Cell(r, c++).Value = o.Radio?.Serie;
            ws.Cell(r, c++).Value = o.Radio?.NumeroInventario;
            ws.Cell(r, c++).Value = o.Radio?.Marca;
            ws.Cell(r, c++).Value = o.Radio?.Modelo;
            ws.Cell(r, c++).Value = o.Radio?.Canal;
            ws.Cell(r, c++).Value = o.ClaveNomina;
            ws.Cell(r, c++).Value = o.NombreColaborador;
            ws.Cell(r, c++).Value = o.Correo;
            ws.Cell(r, c++).Value = o.Extension;
            ws.Cell(r, c++).Value = o.Departamento;
            ws.Cell(r, c++).Value = o.ObservacionesFalla;
            ws.Cell(r, c++).Value = o.Estatus?.Nombre;
            ws.Cell(r, c++).Value = o.EstatusOriginal;
            ws.Cell(r, c++).Value = o.FechaReparacion;
            ws.Cell(r, c++).Value = o.PaseSalida;
            ws.Cell(r, c++).Value = o.FolioBaja;
            ws.Cell(r, c++).Value = o.TicketRecuperacion;
            ws.Cell(r, c++).Value = o.Ods;
            ws.Cell(r, c++).Value = o.PartesEmpleadas;
            ws.Cell(r, c++).Value = o.TicketAsignacion;
            ws.Cell(r, c++).Value = o.HojaOrigen;
            r++;
        }
        ws.Column(2).Style.DateFormat.Format = "dd/mm/yyyy";
        ws.Column(16).Style.DateFormat.Format = "dd/mm/yyyy";
        ws.Columns().AdjustToContents();
        ws.SheetView.FreezeRows(1);
        head.SetAutoFilter();

        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return File(ms.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Reporte_Radios_{DateTime.Now:yyyyMMdd_HHmm}.xlsx");
    }
}
