using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Reservas.Api.Authorization;
using Reservas.Api.Middleware;
using Reservas.Api.Seguridad;
using Reservas.Application;
using Reservas.Application.Abstractions;
using Reservas.Infrastructure;
using Reservas.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// ---- JWT: la clave debe tener al menos 32 caracteres (en producción: user-secrets o variable de entorno Jwt__Key) ----
var jwt = builder.Configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
if (string.IsNullOrWhiteSpace(jwt.Key) || Encoding.UTF8.GetByteCount(jwt.Key) < 32)
    throw new InvalidOperationException("Jwt:Key debe tener al menos 32 caracteres.");
if (!builder.Environment.IsDevelopment() && jwt.Key.StartsWith("CAMBIAR-EN-PRODUCCION", StringComparison.Ordinal))
    throw new InvalidOperationException("Defina una clave propia en Jwt:Key antes de publicar la API.");

builder.Services.AddSingleton(jwt);
builder.Services.AddSingleton<ITokenService, JwtTokenService>();

builder.Services
    .AddControllers(o =>
    {
        // Todo requiere token válido, salvo lo marcado con [AllowAnonymous] (login, registro y consulta de restaurantes).
        var politica = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
        o.Filters.Add(new AuthorizeFilter(politica));
    })
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role
        };
    });

// Autorización por permisos Modulo.Accion (políticas dinámicas) y usuario actual para la auditoría.
builder.Services.AddHttpContextAccessor();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<IUsuarioActual, UsuarioActualHttp>();
builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermisoPolicyProvider>();
builder.Services.AddScoped<IAuthorizationHandler, PermisoAuthorizationHandler>();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// CORS para el cliente (React, Angular, etc.). Orígenes configurables en "Cors:Origins".
var origenes = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(o => o.AddPolicy("Clientes", p =>
{
    if (origenes.Length > 0) p.WithOrigins(origenes).AllowAnyHeader().AllowAnyMethod();
}));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o =>
{
    o.SwaggerDoc("v1", new OpenApiInfo { Title = "API MesaYa · Reservas para Restaurantes", Version = "v1" });
    o.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Pegue el token devuelto por POST /api/auth/login."
    });
    o.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// Cultura fija para que fechas y números de la URL se lean igual en cualquier equipo.
var cultura = new RequestLocalizationOptions()
    .SetDefaultCulture("en-US")
    .AddSupportedCultures("en-US")
    .AddSupportedUICultures("en-US");
cultura.RequestCultureProviders.Clear();
app.UseRequestLocalization(cultura);

app.UseMiddleware<ApiExceptionMiddleware>();

// Crea la base de datos en SQL Server (o aplica migraciones) y carga usuarios, permisos y datos de ejemplo.
await DbInitializer.InicializarAsync(app.Services, app.Configuration, app.Environment.IsDevelopment());

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("Clientes");
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { estado = "ok" })).AllowAnonymous();

app.Run();

// Permite que las pruebas de integración usen WebApplicationFactory<Program>.
public partial class Program { }
