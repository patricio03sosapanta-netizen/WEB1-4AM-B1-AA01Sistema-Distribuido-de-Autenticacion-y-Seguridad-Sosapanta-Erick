using System.Net;
using System.Text.Json;

namespace Auth.Api.Middleware
{
    public class ExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionMiddleware> _logger;

        public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (TaskCanceledException ex) when (!ex.CancellationToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Timeout en llamada HTTP externa");
                await HandleExceptionAsync(context, HttpStatusCode.GatewayTimeout,
                    "El servicio externo tardó demasiado en responder.");
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "Error de conexión con servicio externo");
                await HandleExceptionAsync(context, HttpStatusCode.BadGateway,
                    "No se pudo conectar con el servicio externo.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error no manejado");
                await HandleExceptionAsync(context, HttpStatusCode.InternalServerError,
                    "Ocurrió un error interno. Intente nuevamente.");
            }
        }

        private static async Task HandleExceptionAsync(HttpContext context, HttpStatusCode statusCode, string message)
        {
            context.Response.ContentType = "application/json";
            context.Response.StatusCode = (int)statusCode;

            var response = new
            {
                success = false,
                message
            };

            await context.Response.WriteAsync(JsonSerializer.Serialize(response));
        }
    }
}
