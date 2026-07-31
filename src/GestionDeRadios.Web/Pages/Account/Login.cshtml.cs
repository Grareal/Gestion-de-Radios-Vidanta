using System.Security.Claims;
using GestionDeRadios.Web.Data;
using GestionDeRadios.Web.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GestionDeRadios.Web.Pages.Account;

public class LoginModel : PageModel
{
    private readonly AppDbContext _db;
    public LoginModel(AppDbContext db) => _db = db;

    [BindProperty] public string Usuario { get; set; } = "";
    [BindProperty] public string Password { get; set; } = "";
    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }
    public string? Error { get; set; }

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        var login = (Usuario ?? "").Trim();
        var u = await _db.Usuarios.Include(x => x.Rol)
            .FirstOrDefaultAsync(x => x.UsuarioLogin == login && x.Activo);

        if (u == null || !PasswordHasher.Verify(Password, u.PasswordHash))
        {
            Error = "Usuario o contraseña incorrectos.";
            return Page();
        }

        if (u.Rol == null || string.IsNullOrWhiteSpace(u.Rol.Clave))
        {
            Error = "El usuario no tiene un rol valido asignado.";
            return Page();
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, u.UsuarioId.ToString()),
            new(ClaimTypes.Name, u.UsuarioLogin),
            new("nombre", string.IsNullOrWhiteSpace(u.NombreCompleto) ? u.UsuarioLogin : u.NombreCompleto),
            new(ClaimTypes.Role, u.Rol.Clave)
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));

        u.UltimoAcceso = DateTime.Now;
        await _db.SaveChangesAsync();

        if (u.DebeCambiarPwd)
            return RedirectToPage("/Account/CambiarPassword");

        if (u.Rol.Clave == "CAPTURISTA")
            return RedirectToPage("/Ordenes/Create");

        if (!string.IsNullOrEmpty(ReturnUrl) && Url.IsLocalUrl(ReturnUrl))
            return LocalRedirect(ReturnUrl);
        return RedirectToPage("/Index");
    }
}
