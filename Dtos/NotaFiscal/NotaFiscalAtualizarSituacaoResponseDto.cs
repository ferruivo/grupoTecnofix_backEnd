namespace GrupoTecnofix_Api.Dtos.NotaFiscal
{
    public class NotaFiscalAtualizarSituacaoResponseDto
    {
        public string Status { get; set; } = string.Empty;
        public bool Alterou { get; set; }
        public string Mensagem { get; set; } = string.Empty;
    }
}
