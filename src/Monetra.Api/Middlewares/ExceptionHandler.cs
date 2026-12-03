using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Monetra.Domain.Exceptions;
using Npgsql;

namespace Monetra.Api.Middlewares;

/// <summary>Converte exceções em respostas ProblemDetails (RFC 9457).</summary>
public class ExceptionHandler(IProblemDetailsService problemDetails, ILogger<ExceptionHandler> logger) : IExceptionHandler
{
    /// <summary>Mensagens amigáveis para violações de índice único (nome da constraint → mensagem).</summary>
    private static readonly Dictionary<string, string> UniqueViolationMessages = new()
    {
        ["ix_card_workspace_id_name_normalized"] = "Já existe um cartão com este nome.",
        ["ix_entry_group_workspace_id_name_normalized"] = "Já existe um grupo com este nome.",
        ["ix_category_workspace_id_name_normalized"] = "Já existe uma categoria com este nome.",
        ["ix_month_workspace_id_reference"] = "Este mês já foi aberto.",
        ["ix_workspace_member_workspace_id_user_id"] = "Esta pessoa já participa do espaço.",
        ["ix_entry_month_id_card_id"] = "Este cartão já tem fatura neste mês.",
        ["ix_entry_month_id_recurrence_id"] = "Este fixo já foi lançado neste mês.",
        ["ix_entry_installment_plan_id_installment_number"] = "Esta parcela já foi lançada.",
        ["ix_card_purchase_installment_plan_id_installment_number"] = "Esta parcela já foi lançada."
    };

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken ct)
    {
        var (status, title, errors) = exception switch
        {
            ValidationException ve => (StatusCodes.Status400BadRequest, "Dados inválidos",
                ve.Errors.Select(e => e.ErrorMessage).Distinct().ToArray()),
            DomainException de => (StatusCodes.Status400BadRequest, "Operação inválida", [de.Message]),
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } pg } =>
                (StatusCodes.Status409Conflict, "Registro duplicado",
                    [UniqueViolationMessages.GetValueOrDefault(pg.ConstraintName ?? string.Empty, "Já existe um registro com estes dados.")]),
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Não autenticado", Array.Empty<string>()),
            _ => (StatusCodes.Status500InternalServerError, "Erro interno", Array.Empty<string>())
        };

        if (status == StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Erro não tratado em {Path}", httpContext.Request.Path);

        httpContext.Response.StatusCode = status;

        var details = new ProblemDetails { Status = status, Title = title, Instance = httpContext.Request.Path };
        if (errors.Length > 0)
            details.Extensions["errors"] = errors;

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = details,
            Exception = exception
        });
    }
}
