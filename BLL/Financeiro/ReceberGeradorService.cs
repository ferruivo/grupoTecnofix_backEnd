using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.Financeiro;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;
using Microsoft.Extensions.Logging;

namespace GrupoTecnofix_Api.BLL.Financeiro
{
    /// <summary>
    /// Gera o contas a receber da NF-e autorizada e reage ao cancelamento.
    /// NAO depende de NotaFiscalService (evita dependencia circular).
    /// </summary>
    public class ReceberGeradorService : IReceberGeradorService
    {
        public const string TipoGeracaoFalhou = "GERACAO_FALHOU";
        public const string TipoCanceladaComBaixa = "CANCELADA_COM_BAIXA";
        public const string TipoCancelamentoFalhou = "CANCELAMENTO_FALHOU";

        private readonly IReceberGeradorRepository _repo;
        private readonly IContasBancariasService _contas;
        private readonly ICurrentUserService _currentUser;
        private readonly IParcelasDaNotaService _parcelas;
        private readonly ILogger<ReceberGeradorService> _log;

        public ReceberGeradorService(IReceberGeradorRepository repo, IContasBancariasService contas,
            ICurrentUserService currentUser,
            IParcelasDaNotaService parcelas, ILogger<ReceberGeradorService> log)
        {
            _repo = repo;
            _contas = contas;
            _currentUser = currentUser;
            _parcelas = parcelas;
            _log = log;
        }

        /// <summary>Falha de negocio previsivel: vira PendenciaFinanceira, nao excecao.</summary>
        private sealed class FalhaGeracaoException : Exception
        {
            public FalhaGeracaoException(string msg) : base(msg) { }
        }

        private static bool EhCliente(string? tipo)
            => string.IsNullOrWhiteSpace(tipo)
               || tipo.Trim().Equals("C", StringComparison.OrdinalIgnoreCase)
               || tipo.Trim().Equals("CLIENTE", StringComparison.OrdinalIgnoreCase);

        private static bool EhParcelaBaixada(ParcelaReceber p)
            => p.Status != "CANCELADA" && (p.Status is "PAGA" or "PARCIAL" || p.Saldo < p.ValorOriginal);

        // ---------------- Geracao ----------------

        public async Task<ResultadoGeracao> GerarDaNotaAsync(long idNotaFiscal, CancellationToken ct = default)
        {
            var nota = await _repo.GetNotaAsync(idNotaFiscal, ct)
                ?? throw new KeyNotFoundException("Nota fiscal não encontrada.");

            if (!string.Equals(nota.Status?.Trim(), "AUTORIZADA", StringComparison.OrdinalIgnoreCase))
                return new ResultadoGeracao(false, false, true, null, null);

            var cfop = await _repo.GetCfopAsync(nota.IdNaturezaOperacao, ct);
            if (cfop is null || !string.Equals(cfop.Venda?.Trim(), "S", StringComparison.OrdinalIgnoreCase))
                return new ResultadoGeracao(false, false, true, null, null);

            if (await _repo.ExisteParcelaDaNotaAsync(idNotaFiscal, ct))
                return new ResultadoGeracao(false, true, false, null, await _repo.GetIdTituloDaNotaAsync(idNotaFiscal, ct));

            try
            {
                // Retry-safe: o titulo (e suas parcelas) e MONTADO dentro do delegate, apos ChangeTracker.Clear(); uma nova tentativa
                // nunca reaproveita instancias Added/rastreadas da tentativa anterior.
                var idTituloGerado = 0;
                await _repo.ExecuteInTransactionAsync(async () =>
                {
                    _repo.ResetTracking();
                    var titulo = await MontarTituloAsync(nota, ct);
                    await _repo.AddTituloAsync(titulo, ct);
                    await _repo.SaveAsync(ct);
                    idTituloGerado = titulo.IdTituloReceber;
                }, ct);

                try
                {
                    await ResolverPendenciasAbertasAsync(idNotaFiscal, TipoGeracaoFalhou, ct);
                }
                catch (Exception exResolver)
                {
                    // O titulo ja foi commitado: nao registrar como falha de geracao.
                    _repo.DescartarPendentes();
                    _log.LogWarning(exResolver, "Titulo da NF {IdNotaFiscal} gerado, mas falhou ao resolver a pendencia aberta", idNotaFiscal);
                }
                return new ResultadoGeracao(true, false, false, null, idTituloGerado);
            }
            catch (FalhaGeracaoException ex)
            {
                _repo.DescartarPendentes();
                var id = await UpsertPendenciaAsync(idNotaFiscal, TipoGeracaoFalhou, ex.Message, ct);
                return new ResultadoGeracao(false, false, false, id, null);
            }
            catch (RegistroDuplicadoException)
            {
                // Chamada concorrente ja gerou: tratar como idempotente.
                _repo.DescartarPendentes();
                return new ResultadoGeracao(false, true, false, null, await _repo.GetIdTituloDaNotaAsync(idNotaFiscal, ct));
            }
        }

        private async Task<TituloReceber> MontarTituloAsync(NotaFiscal nota, CancellationToken ct)
        {
            if (nota.IdDestinatario is null or <= 0)
                throw new FalhaGeracaoException("NF sem destinatário informado.");
            if (!EhCliente(nota.TipoDestinatario))
                throw new FalhaGeracaoException("Destinatário não é cliente (operação de venda sem cliente).");
            var idCliente = nota.IdDestinatario.Value;
            if (!await _repo.ClienteExisteAsync(idCliente, ct))
                throw new FalhaGeracaoException("Cliente do destinatário não encontrado.");

            // Base = total da NF autorizada (ValorNota). Sem reescrita pos-SEFAZ (spec 12).
            var total = Math.Round(nota.ValorNota, 2, MidpointRounding.AwayFromZero);
            if (total <= 0)
                throw new FalhaGeracaoException("Valor total da NF deve ser maior que zero.");

            // Fonte unica das parcelas (a mesma usada pela cobranca cobr/dup do XML da NF-e).
            IReadOnlyList<ParcelaCalculada> calc;
            try
            {
                calc = await _parcelas.CalcularAsync(nota, total, ct);
            }
            catch (ParcelasNaoCalculaveisException ex)
            {
                throw new FalhaGeracaoException(ex.Message);
            }

            var idEmpresa = await _repo.GetEmpresaPrincipalIdAsync(ct)
                ?? throw new FalhaGeracaoException("Empresa não cadastrada.");

            ContaBancarium conta;
            try
            {
                conta = await _contas.GetContaPadraoAsync(idEmpresa, ct);
            }
            catch (KeyNotFoundException)
            {
                throw new FalhaGeracaoException("Nenhuma conta bancária padrão cadastrada para a empresa.");
            }

            int? idUsuario = int.TryParse(nota.UsuarioEmissao?.Trim(), out var u) && u > 0 ? u : null;

            var numDoc = nota.NumeroNota.ToString();
            var titulo = new TituloReceber
            {
                IdCliente = idCliente,
                IdEmpresa = idEmpresa,
                IdNotaFiscal = nota.IdNotaFiscal,
                NumeroDocumento = numDoc.Length > 20 ? numDoc[^20..] : numDoc,
                DataEmissao = nota.DataEmissao,
                ValorTotal = total,
                Status = "ABERTO",
                IdUsuarioCadastro = idUsuario
            };
            titulo.EnsureCreationAudit(_currentUser);

            foreach (var c in calc)
            {
                var parcela = new ParcelaReceber
                {
                    IdContaBancaria = conta.IdContaBancaria,
                    Numero = (byte)c.Numero,
                    Desdobramento = c.Desdobramento.ToString(),
                    VencimentoOriginal = c.Vencimento,
                    ValorOriginal = c.Valor,
                    Saldo = c.Valor,
                    Status = "ABERTA",
                    ChaveIdempotencia = $"{nota.IdNotaFiscal}:{c.Numero}",
                    IdUsuarioCadastro = idUsuario
                };
                parcela.EnsureCreationAudit(_currentUser);
                titulo.ParcelaRecebers.Add(parcela);
            }
            return titulo;
        }

        // ---------------- Pendencias ----------------

        private async Task<int> UpsertPendenciaAsync(long idNotaFiscal, string tipo, string motivo, CancellationToken ct)
        {
            if (motivo.Length > 1000) motivo = motivo[..1000];
            for (var tentativa = 0; ; tentativa++)
            {
                try
                {
                    var p = await _repo.GetPendenciaAbertaAsync(idNotaFiscal, tipo, ct);
                    if (p is not null)
                    {
                        p.Tentativas++;
                        p.Motivo = motivo;
                        p.EnsureUpdateAudit(_currentUser);
                    }
                    else
                    {
                        p = new PendenciaFinanceira { IdNotaFiscal = idNotaFiscal, Tipo = tipo, Motivo = motivo, Tentativas = 1 };
                        p.EnsureCreationAudit(_currentUser);
                        await _repo.AddPendenciaAsync(p, ct);
                    }
                    await _repo.SaveAsync(ct);
                    return p.IdPendenciaFinanceira;
                }
                catch (RegistroDuplicadoException) when (tentativa == 0)
                {
                    // Corrida: outra chamada inseriu a pendencia aberta; refaz como update.
                    _repo.DescartarPendentes();
                }
            }
        }

        private async Task ResolverPendenciasAbertasAsync(long idNotaFiscal, string tipo, CancellationToken ct)
        {
            var p = await _repo.GetPendenciaAbertaAsync(idNotaFiscal, tipo, ct);
            if (p is null) return;
            p.Resolvida = true;
            p.DataResolucao = DateTime.Now;
            p.EnsureUpdateAudit(_currentUser);
            await _repo.SaveAsync(ct);
        }

        public Task<PagedResult<PendenciaFinanceiraListDto>> GetPendenciasPagedAsync(int page, int pageSize, string? tipo, bool? resolvida, CancellationToken ct)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 200) pageSize = 200;
            return _repo.GetPendenciasPagedAsync(page, pageSize, tipo, resolvida, ct);
        }

        // ---------------- Cancelamento ----------------

        public async Task<bool> TemParcelaBaixadaAsync(long idNotaFiscal, CancellationToken ct = default)
        {
            var titulos = await _repo.GetTitulosDaNotaAsync(idNotaFiscal, ct);
            return titulos.SelectMany(t => t.ParcelaRecebers).Any(EhParcelaBaixada);
        }

        public async Task CancelarParcelasEmAbertoAsync(long idNotaFiscal, CancellationToken ct = default)
        {
            var titulos = await _repo.GetTitulosDaNotaAsync(idNotaFiscal, ct);
            var alterou = false;
            foreach (var t in titulos)
            {
                foreach (var p in t.ParcelaRecebers.Where(p => p.Status == "ABERTA" && !EhParcelaBaixada(p)))
                {
                    p.Status = "CANCELADA";
                    p.EnsureUpdateAudit(_currentUser);
                    alterou = true;
                }
                if (t.ParcelaRecebers.Count > 0 && t.ParcelaRecebers.All(p => p.Status == "CANCELADA") && t.Status != "CANCELADO")
                {
                    t.Status = "CANCELADO";
                    t.EnsureUpdateAudit(_currentUser);
                    alterou = true;
                }
            }
            if (alterou) await _repo.SaveAsync(ct);
        }

        // ---------------- Hooks ----------------

        public async Task AoAutorizarAsync(long idNotaFiscal)
        {
            try
            {
                await GerarDaNotaAsync(idNotaFiscal);
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "Falha ao gerar contas a receber da NF {IdNotaFiscal}", idNotaFiscal);
                await TentarPendenciaAsync(idNotaFiscal, TipoGeracaoFalhou, $"Erro inesperado ao gerar contas a receber: {ex.Message}");
            }
        }

        public async Task AntesDeCancelarAsync(long idNotaFiscal)
        {
            if (await TemParcelaBaixadaAsync(idNotaFiscal))
                throw new ConflictException("Estorne as baixas das parcelas antes de cancelar a NF-e");
        }

        public async Task AposCancelarAsync(long idNotaFiscal, bool eventoExterno)
        {
            try
            {
                await CancelarParcelasEmAbertoAsync(idNotaFiscal);
                if (await TemParcelaBaixadaAsync(idNotaFiscal))
                {
                    var origem = eventoExterno ? "Cancelamento externo" : "Cancelamento";
                    await UpsertPendenciaAsync(idNotaFiscal, TipoCanceladaComBaixa,
                        $"{origem} da NF-e com parcela(s) baixada(s): decisão humana necessária (estornar baixas).", default);
                }
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "Falha ao cancelar parcelas da NF {IdNotaFiscal}", idNotaFiscal);
                await TentarPendenciaAsync(idNotaFiscal, TipoCancelamentoFalhou, $"Erro ao cancelar parcelas abertas: {ex.Message}");
            }
        }

        private async Task TentarPendenciaAsync(long idNotaFiscal, string tipo, string motivo)
        {
            try
            {
                _repo.DescartarPendentes();
                await UpsertPendenciaAsync(idNotaFiscal, tipo, motivo, default);
            }
            catch (Exception ex2)
            {
                _log.LogError(ex2, "Falha ao registrar pendência financeira da NF {IdNotaFiscal}", idNotaFiscal);
                _repo.DescartarPendentes(); // nao deixar entidade Added falha envenenar o contexto compartilhado
            }
        }
    }
}
