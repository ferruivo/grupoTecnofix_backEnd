namespace GrupoTecnofix_Api.Dtos.Auth
{
    public record EsqueciSenhaRequestDto(string? Identificador);
    public record RedefinirSenhaRequestDto(string? Token, string? NovaSenha);
}
