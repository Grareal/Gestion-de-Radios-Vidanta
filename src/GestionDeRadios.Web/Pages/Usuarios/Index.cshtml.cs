using GestionDeRadios.Web.Data;
using GestionDeRadios.Web.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GestionDeRadios.Web.Pages.Usuarios;

[Authorize(Policy = "SoloAdmin")]
public class IndexModel : PageModel
{
    private readonly AppDbContext _db;
    public IndexModel(AppDbContext db) => _db = db;

    public List<Usuario> Usuarios { get; set; } = new();

    public async Task OnGetAsync()
    {
        Usuarios = await _db.Usuarios.Include(u => u.Rol)
            .OrderBy(u => u.UsuarioLogin).ToListAsync();
    }
}
