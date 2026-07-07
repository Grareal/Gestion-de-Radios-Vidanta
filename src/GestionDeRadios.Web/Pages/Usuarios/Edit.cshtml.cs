using GestionDeRadios.Web.Data;
using GestionDeRadios.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GestionDeRadios.Web.Pages.Usuarios;

[Authorize(Policy = "SoloAdmin")]
public class EditModel : PageModel
{
    private readonly AppDbContext _db;
    public EditModel(AppDbContext db) => _db = db;

    [BindProperty] public InputModel Input { get; set; } = new();
    public SelectList Roles { get; set; } = default!;
    public string Login { get; set; } = "";

    public class InputModel
    {
        public int UsuarioId { get; set; }
        public string NombreCompleto { get; set; } = "";
        public string? Correo { get; set; }
        public int RolId { get; set; }
        public bool Activo { get; set; }
        public string? NuevaPassword { get; set; }
    }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var u = await _db.Usuarios.FindAsync(id);
        if (u == null) return NotFound();
        Login = u.UsuarioLogin;
        Input = new InputModel
        {
            UsuarioId = u.UsuarioId, NombreCompleto = u.NombreCompleto,
            Correo = u.Correo, RolId = u.RolId, Activo = u.Activo
        };
        await CargarRolesAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var u = await _db.Usuarios.FindAsync(Input.UsuarioId);
        if (u == null) return NotFound();
        Login = u.UsuarioLogin;

        u.NombreCompleto = Input.NombreCompleto?.Trim() ?? u.UsuarioLogin;
        u.Correo = Input.Correo?.Trim();
        u.RolId = Input.RolId;
        u.Activo = Input.Activo;

        if (!string.IsNullOrWhiteSpace(Input.NuevaPassword))
        {
            if (Input.NuevaPassword.Length < 6)
            {
                ModelState.AddModelError("Input.NuevaPassword", "Mínimo 6 caracteres.");
                await CargarRolesAsync();
                return Page();
            }
            u.PasswordHash = PasswordHasher.Hash(Input.NuevaPassword);
            u.DebeCambiarPwd = true;
        }

        await _db.SaveChangesAsync();
        TempData["Ok"] = "Usuario actualizado.";
        return RedirectToPage("Index");
    }

    private async Task CargarRolesAsync()
        => Roles = new SelectList(await _db.Roles.OrderBy(r => r.Nombre).ToListAsync(),
            "RolId", "Nombre", Input.RolId);
}
