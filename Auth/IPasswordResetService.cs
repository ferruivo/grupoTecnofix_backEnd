namespace GrupoTecnofix_Api.Auth
{
    public interface IPasswordResetService
    {
        /// <summary>Nunca revela se o usuário/SMTP existe; falhas de envio apenas são logadas.</summary>
        Task SolicitarAsync(string? identificador, CancellationToken ct);

        /// <summary>Lança BadRequestException ("Link inválido ou expirado." / senha fraca).</summary>
        Task RedefinirAsync(string? token, string? novaSenha, CancellationToken ct);
    }
}
