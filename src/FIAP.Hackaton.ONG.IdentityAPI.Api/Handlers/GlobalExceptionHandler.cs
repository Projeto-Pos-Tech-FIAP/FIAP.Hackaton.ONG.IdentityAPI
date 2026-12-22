using FIAP.Hackaton.ONG.IdentityAPI.Application.Exceptions;
using FIAP.Hackaton.ONG.IdentityAPI.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace FIAP.Hackaton.ONG.IdentityAPI.Api.Handlers;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetailsService;
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(IProblemDetailsService problemDetailsService, ILogger<GlobalExceptionHandler> logger)
    {
        _problemDetailsService = problemDetailsService;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, titulo) = exception switch
        {
            DomainException => (StatusCodes.Status400BadRequest, "Dados inválidos"),
            NotFoundException => (StatusCodes.Status404NotFound, "Recurso não encontrado"),
            ConflictException => (StatusCodes.Status409Conflict, "Cadastro duplicado"),
            CredenciaisInvalidasException => (StatusCodes.Status401Unauthorized, "Credenciais inválidas"),
            IdentityProviderException => (StatusCodes.Status503ServiceUnavailable, "Provedor de identidade indisponível"),
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Não autenticado"),
            EventPublishException => (StatusCodes.Status503ServiceUnavailable, "Mensageria indisponível"),
            TimeoutException => (StatusCodes.Status503ServiceUnavailable, "Dependência indisponível"),
            _ => (StatusCodes.Status500InternalServerError, "Erro interno")
        };

        if (status >= StatusCodes.Status500InternalServerError)
            _logger.LogError(exception, "Erro ao processar {Metodo} {Caminho}", httpContext.Request.Method, httpContext.Request.Path);
        else
            _logger.LogWarning("Requisição {Metodo} {Caminho} rejeitada: {Mensagem}", httpContext.Request.Method, httpContext.Request.Path, exception.Message);

        httpContext.Response.StatusCode = status;

        return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = titulo,
                Detail = status == StatusCodes.Status500InternalServerError
                    ? "Ocorreu um erro inesperado. Tente novamente mais tarde."
                    : exception.Message
            }
        });
    }
}
