using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;   // ← IMPORTANTE: NO usar Microsoft.OpenApi.Models
using Notificaciones.Api.Data;
using Notificaciones.Api.Middleware;
using Notificaciones.Api.Models;
using Notificaciones.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// === BASE DE DATOS ===
builder.Services.AddDbContext<NotificacionesDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("NotificacionesDbConnection")));

// === JWT ===
var jwtSettings = builder.Configuration.GetSection("Jwt");
var key = Encoding.UTF8.GetBytes(jwtSettings["SecretKey"]!);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidAudience = jwtSettings["Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(key),
        ClockSkew = TimeSpan.Zero
    };
});

// === SMTP Settings ===
builder.Services.Configure<SmtpSettings>(builder.Configuration.GetSection("Smtp"));

// === SERVICIOS ===
builder.Services.AddScoped<ISmtpService, SmtpService>();

// === CORS ===
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowInternal", policy =>
    {
        policy.WithOrigins("https://localhost:7001", "https://localhost:7002")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// === SWAGGER CON BOTÓN AUTHORIZE (sintaxis .NET 10 / OpenApi 2.x) ===
builder.Services.AddSwaggerGen(c =>
{
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.ApiKey,
        In = ParameterLocation.Header,
        Name = "Authorization",
        Description = "Escribe: Bearer {tu token JWT}"
    });

    c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

var app = builder.Build();

// === MIGRACIONES + SEEDING DE PLANTILLAS ===
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var context = services.GetRequiredService<NotificacionesDbContext>();
    context.Database.Migrate();

    await SeedTemplates(context);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<ExceptionMiddleware>();
app.UseHttpsRedirection();
app.UseCors("AllowInternal");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

// === SEEDING DE PLANTILLAS ===
static async Task SeedTemplates(NotificacionesDbContext context)
{
    if (!await context.EmailTemplates.AnyAsync())
    {
        context.EmailTemplates.AddRange(
            new EmailTemplate
            {
                TemplateKey = "Welcome",
                Subject = "¡Bienvenido a nuestra plataforma!",
                BodyTemplate = "<h1>Hola {{fullName}}!</h1><p>Tu cuenta ha sido creada exitosamente.</p><p>Ya puedes iniciar sesión con tu correo electrónico.</p>",
                IsActive = true
            },
            new EmailTemplate
            {
                TemplateKey = "PasswordReset",
                Subject = "Recuperación de contraseña",
                BodyTemplate = "<h1>Recuperación de contraseña</h1><p>Haz clic en el siguiente enlace para restablecer tu contraseña:</p><p><a href='{{resetLink}}'>Restablecer contraseña</a></p><p>Este enlace expira en 1 hora.</p>",
                IsActive = true
            },
            new EmailTemplate
            {
                TemplateKey = "ProfileUpdate",
                Subject = "Tu perfil ha sido actualizado",
                BodyTemplate = "<h1>Hola {{fullName}}!</h1><p>Tu perfil ha sido modificado exitosamente.</p><p>Si no realizaste este cambio, contacta al administrador.</p>",
                IsActive = true
            }
        );

        await context.SaveChangesAsync();
    }
}