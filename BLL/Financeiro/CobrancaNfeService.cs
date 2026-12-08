using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;

namespace GrupoTecnofix_Api.BLL.Financeiro
{
    /// <summary>Monta pag + cobr (fat/dup) do XML da NF-e usando a fonte unica de parcelas (a mesma do contas a receber).</summary>
    public interface ICobrancaNfeService
    {
        /// <param name="vNF">vNF transmitido (ja com a deducao SUFRAMA). E o total usado para dividir as parcelas.</param>
        /// <param name="vICMSDeson">vICMSDeson do total (SUFRAMA).</param>
        /// <param name="suframa">Destinatario SUFRAMA (flag do motor); tambem considerado SUFRAMA se vICMSDeson &gt; 0.</param>
        /// <exception cref="BadRequestException">NF que exige cobranca com condicao de pagamento impossivel (antes de ir a SEFAZ).</exception>
        Task<CobrancaNfeSaida> MontarAsync(NotaFiscal nota, decimal vNF, decimal vICMSDeson, bool suframa, CancellationToken ct = default);
    }

    public class CobrancaNfeService : ICobrancaNfeService
    {
        private const string Prefixo = "Condição de pagamento inválida";

        private readonly IReceberGeradorRepository _repo;
        private readonly IParcelasDaNotaService _parcelas;

        public CobrancaNfeService(IReceberGeradorRepository repo, IParcelasDaNotaService parcelas)
        {
            _repo = repo;
            _parcelas = parcelas;
        }

        public async Task<CobrancaNfeSaida> MontarAsync(NotaFiscal nota, decimal vNF, decimal vICMSDeson, bool suframa, CancellationToken ct = default)
        {
            var cfop = await _repo.GetCfopAsync(nota.IdNaturezaOperacao, ct);
            // Natureza ausente: so bloqueia NF de saida (candidata a venda, cuja cobranca depende do Cfop);
            // as demais seguem como antes (sem cobr).
            if (cfop is null && (string.Equals(nota.TipoMovimento?.Trim(), "SAIDA", StringComparison.OrdinalIgnoreCase) || string.Equals(nota.TipoMovimento?.Trim(), "S", StringComparison.OrdinalIgnoreCase)))
                throw new BadRequestException("Natureza de operação da NF não encontrada.");

            IReadOnlyList<ParcelaCalculada>? parcelas = null;
            if (cfop is not null && CobrancaNfeBuilder.ExigeCobranca(cfop.TipoOperacao, cfop.Venda))
            {
                try
                {
                    parcelas = await _parcelas.CalcularAsync(nota, vNF, ct);
                }
                catch (ParcelasNaoCalculaveisException ex)
                {
                    throw new BadRequestException(ex.Message.StartsWith(Prefixo, StringComparison.Ordinal) ? ex.Message : $"{Prefixo}: {ex.Message}");
                }
            }

            return CobrancaNfeBuilder.Montar(new CobrancaNfeEntrada(
                nota.NumeroNota, nota.DataEmissao, vNF, vICMSDeson, suframa || vICMSDeson > 0m, parcelas,
                cfop?.Cfop1, cfop?.TipoOperacao, cfop?.Venda, (int)(nota.Finalidade == 0 ? 1 : nota.Finalidade)));
        }
    }
}
