using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Authorization;
using Reservas.Application;
using Reservas.Application.Abstractions;
using Reservas.Infrastructure;
using Reservas.Infrastructure.Persistence;
using Reservas.Web.Authorization;
using Reservas.Web.Middleware;
using Reservas.Web.Notificaciones;
using Reservas.Web.Realtime;
using Reservas.Web.Seguridad;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(o =>
{
    // Todo requiere sesión iniciada, salvo lo marcado con [AllowAnonymous] (catálogo, detalle, login y registro).
    var politica = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
    o.Filters.Add(new AuthorizeFilter(politica));
    o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Account/Login";
        o.AccessDeniedPath = "/Account/AccessDenied";
        o.ExpireTimeSpan = TimeSpan.FromMinutes(30);
        o.SlidingExpiration = true;
        o.Cookie.Name = "Reservas.Auth";
        o.Cookie.HttpOnly = true;
        // En desarrollo se acepta también http://localhost (con "Always" la cookie no se envía y el login vuelve al formulario).
        o.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
        o.Cookie.SameSite = SameSiteMode.Lax;
    });

// Autorización por permisos Modulo.Accion (políticas dinámicas) y usuario actual para la auditoría.
builder.Services.AddHttpContextAccessor();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<IUsuarioActual, UsuarioActualHttp>();
builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermisoPolicyProvider>();
builder.Services.AddScoped<IAuthorizationHandler, PermisoAuthorizationHandler>();

builder.Services.AddSignalR();

// HU-22: recordatorios por correo (un hilo en segundo plano, solo en la Web).
builder.Services.AddHostedService<RecordatoriosHostedService>();
builder.Services.AddSingleton<INotificadorReservas, HubNotificador>();

builder.Services.AddResponseCompression();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

// Cultura fija para que fechas y números se lean igual en cualquier equipo.
var cultura = new RequestLocalizationOptions()
    .SetDefaultCulture("en-US")
    .AddSupportedCultures("en-US")
    .AddSupportedUICultures("en-US");
cultura.RequestCultureProviders.Clear();
app.UseRequestLocalization(cultura);

if (!app.Environment.IsDevelopment())
{
    app.UseMiddleware<GlobalExceptionMiddleware>();
    app.UseHsts();
}

// Crea la base de datos en SQL Server (o aplica migraciones) y carga permisos, usuarios y datos de ejemplo.
await DbInitializer.InicializarAsync(app.Services, app.Configuration, app.Environment.IsDevelopment());

app.UseResponseCompression();
app.UseHttpsRedirection();
app.UseStaticFiles(new StaticFileOptions
{
    // Caché de 7 días para CSS/JS/imágenes (se invalida con asp-append-version).
    OnPrepareResponse = ctx => ctx.Context.Response.Headers.CacheControl = "public,max-age=604800"
});
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapHub<ReservasHub>("/hubs/reservas");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
