using GestionDeRadios.Web.Data;
using GestionDeRadios.Web.Domain;
using GestionDeRadios.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace GestionDeRadios.Web.Pages.Usuarios;

[Authorize(Policy = "SoloAdmin")]
public class CreateModel : PageModel
{
    private readonly AppDbContext _db;
    public CreateModel(AppDbContext db) => _db = db;

    [BindProperty] public InputModel Input { get; set; } = new();
    public SelectList Roles { get; set; } = default!;

    public class InputModel
    {
        public string Usuario { get; set; } = "";
        public string NombreCompleto { get; set; } = "";
        public string? Correo { get; set; }
        public int RolId { get; set; }
        public string Password { get; set; } = "";
    }

    public async Task OnGetAsync() => await CargarRolesAsync();

    public async Task<IActionResult> OnPostAsync()
    {
        var login = Input.Usuario?.Trim() ?? "";
        if (string.IsNullOrEmpty(login)) ModelState.AddModelError("Input.Usuario", "Requerido.");
        if (Input.Password.Length < 6) ModelState.AddModelError("Input.Password", "Mínimo 6 caracteres.");
        if (await _db.Usuarios.AnyAsync(u => u.UsuarioLogin == login))
            ModelState.AddModelError("Input.Usuario", "Ya existe un usuario con ese nombre.");
        if (Input.RolId == 0) ModelState.AddModelError("Input.RolId", "Selecciona un rol.");

        if (!ModelState.IsValid) { await CargarRolesAsync(); return Page(); }

        _db.Usuarios.Add(new Usuario
        {
            UsuarioLogin = login,
            NombreCompleto = Input.NombreCompleto?.Trim() ?? login,
            Correo = Input.Correo?.Trim(),
            RolId = Input.RolId,
            PasswordHash = PasswordHasher.Hash(Input.Password),
            Activo = true,
            DebeCambiarPwd = true,
            CreadoEn = DateTime.Now
        });
        await _db.SaveChangesAsync();
        TempData["Ok"] = "Usuario creado. Deberá cambiar su contraseña al ingresar.";
        return RedirectToPage("Index");
    }

    private async Task CargarRolesAsync()
        => Roles = new SelectList(await _db.Roles.OrderBy(r => r.Nombre).ToListAsync(),
            "RolId", "Nombre", Input.RolId);
}
