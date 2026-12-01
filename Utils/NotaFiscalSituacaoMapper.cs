using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("GrupoTecnofix_Api.Tests")]

namespace GrupoTecnofix_Api.Utils
{
    /// <summary>Resultado da reconciliação ERP x NFE API para uma nota.</summary>
    /// <param name="NovoStatus">Status local resultante (igual ao atual quando não altera).</param>
    /// <param name="Alterou">true quando o status local deve mudar (grava evento).</param>
    /// <param name="TipoEvento">"1" autorizada, "2" rejeitada, "3" cancelada; null quando não altera.</param>
    internal sealed record SituacaoDecisao(string NovoStatus, bool Alterou, string Mensagem, string? TipoEvento);

    /// <summary>Regra pura (sem I/O) que traduz o status da NFE API no status local da nota.</summary>
    internal static class NotaFiscalSituacaoMapper
    {
        public static SituacaoDecisao Decidir(string? statusAcbr, string? statusLocal)
        {
            var acbr = (statusAcbr ?? string.Empty).Trim().ToLowerInvariant();
            var local = (statusLocal ?? string.Empty).Trim().ToUpperInvariant();
            var finalLocal = local is "AUTORIZADA" or "CANCELADA";

            switch (acbr)
            {
                case "autorizado":
                    if (local == "AUTORIZADA")
                        return Mantem(local, "Nota já está AUTORIZADA; nada a atualizar.");
                    if (local == "CANCELADA")
                        return Mantem(local, "A NFE API informa a nota como autorizada, mas ela está CANCELADA no ERP; situação local mantida.");
                    return Muda("AUTORIZADA", "1", "Nota autorizada na SEFAZ; situação atualizada para AUTORIZADA.");

                case "cancelado":
                    if (local == "CANCELADA")
                        return Mantem(local, "Nota já está CANCELADA; nada a atualizar.");
                    return Muda("CANCELADA", "3", "Nota cancelada na SEFAZ; situação atualizada para CANCELADA.");

                case "rejeitado":
                case "denegado":
                    if (finalLocal)
                        return Mantem(local, $"A NFE API informa a nota como {acbr}, mas ela está {local} no ERP; situação local mantida.");
                    if (local == "REJEITADA")
                        return Mantem(local, "Nota já está REJEITADA; nada a atualizar.");
                    return Muda("REJEITADA", "2", $"Nota {acbr} pela SEFAZ; situação atualizada para REJEITADA.");

                case "pendente":
                    return Mantem(local, "Nota em processamento na SEFAZ; tente novamente em instantes.");

                default:
                    return Mantem(local, string.IsNullOrEmpty(acbr)
                        ? "A NFE API não informou a situação da nota; situação local mantida."
                        : $"Situação na NFE API: {acbr}; situação local mantida.");
            }
        }

        private static SituacaoDecisao Mantem(string local, string msg) => new(local, false, msg, null);
        private static SituacaoDecisao Muda(string novo, string tipo, string msg) => new(novo, true, msg, tipo);
    }
}
