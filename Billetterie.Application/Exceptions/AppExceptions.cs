namespace Billetterie.Application.Exceptions
{
    // Erreurs métier levées par les handlers MediatR ; GlobalExceptionHandler les convertit en codes HTTP.

    /// <summary>404</summary>
    public class NotFoundException : Exception
    {
        public NotFoundException(string message = "Ressource introuvable.") : base(message) { }
    }

    /// <summary>409</summary>
    public class ConflictException : Exception
    {
        public ConflictException(string message) : base(message) { }
    }

    /// <summary>400 (règle métier)</summary>
    public class BusinessRuleException : Exception
    {
        public BusinessRuleException(string message) : base(message) { }
    }

    /// <summary>403</summary>
    public class ForbiddenException : Exception
    {
        public ForbiddenException(string message) : base(message) { }
    }

    /// <summary>400 avec le champ concerné (ValidationProblemDetails)</summary>
    public class ValidationFailedException : Exception
    {
        public string Field { get; }

        public ValidationFailedException(string field, string message) : base(message)
        {
            Field = field;
        }
    }
}
