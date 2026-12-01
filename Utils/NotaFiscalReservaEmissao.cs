namespace GrupoTecnofix_Api.Utils
{
    public enum MotivoReservaEmissao
    {
        Permitida = 0,
        JaAutorizadaOuCancelada = 1,
        EmProcessamento = 2
    }

    /// <summary>Decisão pura sobre poder (ou não) reservar a nota para emissão. Espelha a cláusula WHERE da reserva atômica no repositório.</summary>
    public static class NotaFiscalReservaEmissao
    {
        public const string StatusEmProcessamento = "EM_PROCESSAMENTO";
        public static readonly TimeSpan TempoLimiteReserva = TimeSpan.FromMinutes(5);

        public const string MensagemJaAutorizada = "Esta nota fiscal já foi autorizada e não pode ser emitida novamente.";
        public const string MensagemEmAndamento = "Emissão desta nota já está em andamento. Aguarde e use 'Atualizar situação'.";

        public static MotivoReservaEmissao Avaliar(string? status, string? protocolo, DateTime? dataAlteracao, DateTime agora)
        {
            var st = (status ?? string.Empty).Trim().ToUpperInvariant();

            if (st is "AUTORIZADA" or "CANCELADA" || !string.IsNullOrWhiteSpace(protocolo))
                return MotivoReservaEmissao.JaAutorizadaOuCancelada;

            if (st == StatusEmProcessamento)
            {
                var velha = !dataAlteracao.HasValue || dataAlteracao.Value < agora - TempoLimiteReserva;
                return velha ? MotivoReservaEmissao.Permitida : MotivoReservaEmissao.EmProcessamento;
            }

            return MotivoReservaEmissao.Permitida;
        }

        public static string? Mensagem(MotivoReservaEmissao motivo) => motivo switch
        {
            MotivoReservaEmissao.JaAutorizadaOuCancelada => MensagemJaAutorizada,
            MotivoReservaEmissao.EmProcessamento => MensagemEmAndamento,
            _ => null
        };
    }
}
