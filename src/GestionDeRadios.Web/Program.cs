using GestionDeRadios.Web.Data;
using GestionDeRadios.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("AppDb")));

builder.Services.AddScoped<EmpleadoService>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Account/Login";
        o.LogoutPath = "/Account/Logout";
        o.AccessDeniedPath = "/Account/Denegado";
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
        o.SlidingExpiration = true;
        o.Cookie.Name = "GestionRadios.Auth";
    });

builder.Services.AddAuthorization(o =>
{
    // Puede crear/editar registros: Admin y Capturista.
    o.AddPolicy("PuedeEditar", p => p.RequireRole("ADMIN", "CAPTURISTA"));
    // Solo administradores.
    o.AddPolicy("SoloAdmin", p => p.RequireRole("ADMIN"));
});

builder.Services.AddRazorPages(o =>
{
    // Todo requiere login salvo la consulta publica y las paginas de cuenta.
    o.Conventions.AuthorizeFolder("/");
    o.Conventions.AllowAnonymousToFolder("/Account");
    o.Conventions.AllowAnonymousToPage("/Consulta");
    o.Conventions.AllowAnonymousToPage("/Error");
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();

app.Run();
