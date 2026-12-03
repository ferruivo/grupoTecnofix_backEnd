using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace GrupoTecnofix_Api.Controllers.Filters
{
    /// <summary>
    /// Em actions de ESCRITA, converte KeyNotFoundException em 404 com mensagem
    /// (o handler global devolveria 204 sem corpo, indistinguivel de sucesso para o front).
    /// Nao usar em GET por id (o front depende do 204).
    /// </summary>
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class NotFoundOnMissingAttribute : ExceptionFilterAttribute
    {
        public override void OnException(ExceptionContext context)
        {
            if (context.Exception is KeyNotFoundException ex)
            {
                var msg = string.IsNullOrWhiteSpace(ex.Message) ? "Registro nao encontrado." : ex.Message;
                context.Result = new NotFoundObjectResult(new { message = msg });
                context.ExceptionHandled = true;
            }
        }
    }
}
