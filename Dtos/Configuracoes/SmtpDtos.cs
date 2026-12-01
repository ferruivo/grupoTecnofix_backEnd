namespace GrupoTecnofix_Api.Dtos.Configuracoes
{
    public record SmtpConfigDto(
        string Host,
        int Porta,
        bool UsarSsl,
        string? Usuario,
        bool TemSenha,
        string RemetenteEmail,
        string? RemetenteNome,
        string UrlBaseFront);

    public class SmtpConfigUpdateDto
    {
        public string? Host { get; set; }
        public int Porta { get; set; }
        public bool UsarSsl { get; set; }
        public string? Usuario { get; set; }
        /// <summary>Opcional: null/vazio mantém a senha atual.</summary>
        public string? Senha { get; set; }
        public string? RemetenteEmail { get; set; }
        public string? RemetenteNome { get; set; }
        public string? UrlBaseFront { get; set; }
    }

    public record SmtpTestarDto(string? Destinatario);

    /// <summary>Uso interno: config com senha já descriptografada. Nunca serializar para o cliente.</summary>
    public record SmtpSettings(
        string Host,
        int Porta,
        bool UsarSsl,
        string? Usuario,
        string? Senha,
        string RemetenteEmail,
        string? RemetenteNome,
        string UrlBaseFront);
}
