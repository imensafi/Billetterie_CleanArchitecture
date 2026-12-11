using Billetterie.Application.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Billetterie.Api.Middleware
{
    // Transforme les exceptions des handlers en réponses ProblemDetails avec le bon code HTTP
    public class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> logger;

        public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
        {
            this.logger = logger;
        }

        public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
        {
            ProblemDetails problem;

            switch (exception)
            {
                case ValidationFailedException v:
                    problem = new ValidationProblemDetails(new Dictionary<string, string[]> { [v.Field] = new[] { v.Message } })
                    {
                        Status = StatusCodes.Status400BadRequest,
                        Title = "Une ou plusieurs erreurs de validation se sont produites."
                    };
                    break;
                case NotFoundException:
                    problem = Create(StatusCodes.Status404NotFound, "Ressource introuvable", exception.Message);
                    break;
                case ConflictException:
                    problem = Create(StatusCodes.Status409Conflict, "Conflit", exception.Message);
                    break;
                case BusinessRuleException:
                    problem = Create(StatusCodes.Status400BadRequest, "Règle métier non respectée", exception.Message);
                    break;
                case ForbiddenException:
                    problem = Create(StatusCodes.Status403Forbidden, "Accès refusé", exception.Message);
                    break;
                default:
                    logger.LogError(exception, "Erreur non gérée sur {Path}", context.Request.Path);
                    problem = Create(StatusCodes.Status500InternalServerError, "Erreur interne", "Une erreur interne est survenue.");
                    break;
            }

            problem.Instance = context.Request.Path;
            context.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync(problem, problem.GetType(), options: null, contentType: "application/problem+json", cancellationToken: cancellationToken);
            return true;
        }

        private static ProblemDetails Create(int status, string title, string detail) =>
            new() { Status = status, Title = title, Detail = detail };
    }
}
