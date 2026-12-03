using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Models;

namespace GrupoTecnofix_Api.BLL.Financeiro
{
    /// <summary>Parcelas impossiveis de calcular (condicao ausente/invalida, total invalido). A mensagem e exibivel ao usuario.</summary>
    public class ParcelasNaoCalculaveisException : Exception
    {
        public ParcelasNaoCalculaveisException(string message) : base(message) { }
    }

    /// <summary>
    /// FONTE UNICA das parcelas de uma NF (condicao de pagamento + dia de pagamento do cliente + data de emissao + total).
    /// Usada pelo contas a receber (ReceberGeradorService) e pela cobranca do XML (cobr/dup) -> mesmas parcelas para o mesmo total.
    /// </summary>
    public interface IParcelasDaNotaService
    {
        /// <exception cref="ParcelasNaoCalculaveisException">NF sem condicao, condicao invalida, dia de pagamento invalido ou total &lt;= 0.</exception>
        Task<IReadOnlyList<ParcelaCalculada>> CalcularAsync(NotaFiscal nota, decimal total, CancellationToken ct = default);
    }

    public class ParcelasDaNotaService : IParcelasDaNotaService
    {
        private readonly IReceberGeradorRepository _repo;

        public ParcelasDaNotaService(IReceberGeradorRepository repo) => _repo = repo;

        private static bool EhCliente(string? tipo)
            => string.IsNullOrWhiteSpace(tipo)
               || tipo.Trim().Equals("C", StringComparison.OrdinalIgnoreCase)
               || tipo.Trim().Equals("CLIENTE", StringComparison.OrdinalIgnoreCase);

        public async Task<IReadOnlyList<ParcelaCalculada>> CalcularAsync(NotaFiscal nota, decimal total, CancellationToken ct = default)
        {
            total = Math.Round(total, 2, MidpointRounding.AwayFromZero);
            if (total <= 0)
                throw new ParcelasNaoCalculaveisException("Valor total da NF deve ser maior que zero.");

            if (nota.IdPagamento is null)
                throw new ParcelasNaoCalculaveisException("NF sem condição de pagamento.");
            var cond = await _repo.GetCondicaoAsync(nota.IdPagamento.Value, ct)
                ?? throw new ParcelasNaoCalculaveisException("Condição de pagamento da NF não encontrada.");
            if (string.IsNullOrWhiteSpace(cond.Venc01))
                throw new ParcelasNaoCalculaveisException("Condição de pagamento sem vencimento (Venc01 vazio).");

            int? diaSemana = null;
            if (EhCliente(nota.TipoDestinatario) && nota.IdDestinatario is > 0)
            {
                diaSemana = await _repo.GetDiaSemanaClienteAsync(nota.IdDestinatario.Value, ct);
                if (diaSemana is not null && (diaSemana < 1 || diaSemana > 7))
                    throw new ParcelasNaoCalculaveisException($"Dia de pagamento do cliente inválido ({diaSemana}); esperado 1 a 7.");
            }

            try
            {
                return ParcelaCalculator.Calcular(new ParcelaInput(
                    total, nota.DataEmissao,
                    new[] { cond.Venc01, cond.Venc02, cond.Venc03, cond.Venc04, cond.Venc05, cond.Venc06 },
                    string.Equals(cond.Forames?.Trim(), "S", StringComparison.OrdinalIgnoreCase),
                    diaSemana));
            }
            catch (ArgumentException ex)
            {
                throw new ParcelasNaoCalculaveisException($"Condição de pagamento inválida: {ex.Message}");
            }
        }
    }
}
