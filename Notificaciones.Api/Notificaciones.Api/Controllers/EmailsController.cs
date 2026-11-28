using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Notificaciones.Api.Data;
using Notificaciones.Api.DTOs;
using Notificaciones.Api.Models;
using Notificaciones.Api.Services;

namespace Notificaciones.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "ServicioInterno")]
public class EmailsController : ControllerBase
{
    private readonly NotificacionesDbContext _dbContext;
    private readonly ISmtpService _smtpService;
    private readonly ILogger<EmailsController> _logger;

    public EmailsController(
        NotificacionesDbContext dbContext,
        ISmtpService smtpService,
        ILogger<EmailsController> logger)
    {
        _dbContext = dbContext;
        _smtpService = smtpService;
        _logger = logger;
    }

    [HttpPost("send")]
    public async Task<IActionResult> SendEmail([FromBody] SendEmailDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { success = false, message = "Datos inválidos" });

        var template = await _dbContext.EmailTemplates
            .FirstOrDefaultAsync(t => t.TemplateKey == dto.TemplateKey && t.IsActive);

        if (template == null)
            return NotFound(new { success = false, message = "Plantilla no encontrada" });

        var subject = template.Subject;
        var body = template.BodyTemplate;

        if (dto.Placeholders != null)
        {
            foreach (var (k, v) in dto.Placeholders)
            {
                subject = subject.Replace($"{{{{{k}}}}}", v);
                body = body.Replace($"{{{{{k}}}}}", v);
            }
        }

        var emailSend = new EmailSend
        {
            ToEmail = dto.ToEmail,
            Subject = subject,
            Body = body,
            NotificationType = dto.TemplateKey,
            RelatedUserId = dto.RelatedUserId,
            Status = "Pending",
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.EmailSends.Add(emailSend);
        await _dbContext.SaveChangesAsync();

        // LLAMADA AL SMTP — recibe SmtpResult completo
        var result = await _smtpService.SendEmailAsync(dto.ToEmail, subject, body);

        if (result.Success)
        {
            emailSend.Status = "Sent";
            emailSend.SentAt = DateTime.UtcNow;
            _logger.LogInformation("Correo {Type} enviado a {Email}", dto.TemplateKey, dto.ToEmail);
        }
        else
        {
            emailSend.Status = "Failed";
            emailSend.ErrorMessage = result.Error;  // ← GUARDA EL ERROR REAL
            emailSend.RetryCount = 1;
            _logger.LogWarning("Fallo al enviar correo {Type} a {Email}: {Error}",
                dto.TemplateKey, dto.ToEmail, result.Error);
        }

        await _dbContext.SaveChangesAsync();

        return Ok(new { success = result.Success, message = result.Success ? "Correo enviado" : "No se pudo enviar" });
    }

    [HttpGet("status/{id}")]
    [Authorize(Roles = "Administrador,ServicioInterno")]
    public async Task<IActionResult> GetStatus(int id)
    {
        var email = await _dbContext.EmailSends.FindAsync(id);
        if (email == null)
            return NotFound(new { success = false, message = "Envío no encontrado" });

        return Ok(new EmailStatusDto
        {
            Id = email.Id,
            ToEmail = email.ToEmail,
            Subject = email.Subject,
            Status = email.Status,
            CreatedAt = email.CreatedAt,
            SentAt = email.SentAt,
            NotificationType = email.NotificationType
        });
    }

    [HttpGet("recent")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> GetRecent([FromQuery] int count = 20)
    {
        var emails = await _dbContext.EmailSends
            .OrderByDescending(e => e.CreatedAt)
            .Take(count)
            .Select(e => new EmailStatusDto
            {
                Id = e.Id,
                ToEmail = e.ToEmail,
                Subject = e.Subject,
                Status = e.Status,
                CreatedAt = e.CreatedAt,
                SentAt = e.SentAt,
                NotificationType = e.NotificationType
            })
            .ToListAsync();

        return Ok(emails);
    }
}