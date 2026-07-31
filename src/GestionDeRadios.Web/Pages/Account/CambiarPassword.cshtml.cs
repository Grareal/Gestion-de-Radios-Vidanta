using System.Security.Claims;
using GestionDeRadios.Web.Data;
using GestionDeRadios.Web.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GestionDeRadios.Web.Pages.Account;

[Authorize]
public class CambiarPasswordModel : PageModel
{
    private readonly AppDbContext _db;
    public CambiarPasswordModel(AppDbContext db) => _db = db;

    [BindProperty] public string ActualPassword { get; set; } = "";
    [BindProperty] public string NuevaPassword { get; set; } = "";
    [BindProperty] public string ConfirmarPassword { get; set; } = "";
    public string? Error { get; set; }

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var u = await _db.Usuarios.FirstAsync(x => x.UsuarioId == id);

        if (!PasswordHasher.Verify(ActualPassword, u.PasswordHash))
        { Error = "La contraseña actual no es correcta."; return Page(); }
        if (NuevaPassword.Length < 6)
        { Error = "La nueva contraseña debe tener al menos 6 caracteres."; return Page(); }
        if (NuevaPassword != ConfirmarPassword)
        { Error = "La confirmación no coincide."; return Page(); }

        u.PasswordHash = PasswordHasher.Hash(NuevaPassword);
        u.DebeCambiarPwd = false;
        await _db.SaveChangesAsync();

        TempData["Ok"] = "Contraseña actualizada correctamente.";
        if (User.IsInRole("CAPTURISTA"))
            return RedirectToPage("/Ordenes/Create");

        return RedirectToPage("/Index");
    }
}
