using System.Security.Cryptography;
using GrupoTecnofix_Api.BLL.Cobranca;
using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.Retorno;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;

namespace GrupoTecnofix_Api.BLL.Services
{
    /// <summary>
    /// Processamento do retorno bancario: idempotente (hash por conta) e atomico (uma transacao para o arquivo inteiro).
    /// Casa por NOSSO NUMERO da parcela (nao por NF+vencimento como o legado). Layout do Itau NAO validado contra arquivo real.
    /// </summary>
    public class RetornosService : IRetornosService
    {
        public const int MaxBytes = 2 * 1024 * 1024;

        private readonly IRetornosRepository _repo;
        private readonly ITitulosReceberService _titulos;
        private readonly ProvedorCobrancaFactory _factory;
        private readonly ICurrentUserService _currentUser;

        public RetornosService(IRetornosRepository repo, ITitulosReceberService titulos, ProvedorCobrancaFactory factory, ICurrentUserService currentUser)
        {
            _repo = repo;
            _titulos = titulos;
            _factory = factory;
            _currentUser = currentUser;
        }

        public Task<PagedResult<RetornoListDto>> GetPagedAsync(int page, int pageSize, int? idConta, DateOnly? de, DateOnly? ate, CancellationToken ct)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 200) pageSize = 200;
            return _repo.GetListPagedAsync(page, pageSize, idConta, de, ate, ct);
        }

        public async Task<RetornoDetalheDto> GetByIdAsync(int id, CancellationToken ct)
            => await _repo.GetDetalheAsync(id, ct) ?? throw new KeyNotFoundException("Retorno não encontrado.");

        public async Task<RetornoDetalheDto> ProcessarAsync(int idContaBancaria, string nomeArquivo, Stream conteudo, CancellationToken ct = default)
        {
            var bytes = await LerLimitadoAsync(conteudo, ct);
            if (bytes.Length == 0) throw new BadRequestException("Arquivo de retorno vazio.");

            var conta = await _repo.GetContaAsync(idContaBancaria, ct) ?? throw new KeyNotFoundException("Conta bancária não encontrada.");
            var provedor = _factory.Obter(conta.Provedor);
            if (!provedor.Capacidades.HasFlag(ProvedorCapacidades.RetornoArquivo))
                throw new BadRequestException("O provedor da conta não lê retorno em arquivo.");

            var hash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
            if (await _repo.HashExisteAsync(idContaBancaria, hash, ct))
                throw new ConflictException("Arquivo de retorno já processado.");

            // Parse fora da transacao: arquivo estruturalmente invalido => BadRequest sem tocar no banco.
            var ocorrencias = provedor.LerRetorno(conta, new MemoryStream(bytes)).Ocorrencias;


            var agora = DateTime.Now;
            RetornoDetalheDto? resultado = null;

            // O delegate pode ser reexecutado pela estrategia de retry (EnableRetryOnFailure): TUDO o que e carregado/criado/mutado
            // fica DENTRO dele, comecando por ChangeTracker.Clear(); nenhuma entidade rastreada e reaproveitada entre tentativas.
            await _repo.ExecuteInTransactionAsync(async () =>
            {
                _repo.ResetTracking();
                if (await _repo.HashExisteAsync(idContaBancaria, hash, ct))
                    throw new ConflictException("Arquivo de retorno já processado.");

                var retorno = new Retorno
                {
                    IdContaBancaria = idContaBancaria,
                    NomeArquivo = NomeSeguro(nomeArquivo),
                    HashArquivo = hash,
                    Conteudo = bytes,
                    ProcessadoEm = agora,
                    IdUsuario = SafeUserId()
                };
                retorno.EnsureCreationAudit(_currentUser);

                var nossos = ocorrencias.Where(o => o.Erro == null || o.Tipo == TipoOcorrencia.Rejeitado)
                    .Select(o => o.NossoNumero).Where(n => n.Length > 0).Distinct().ToList();

                // Trava os titulos (ordem de id) ANTES de ler as parcelas e recalcular, como nas baixas manuais.
                await _repo.LockTitulosAsync(await _repo.GetTituloIdsPorNossoNumeroAsync(idContaBancaria, nossos, ct), ct);
                var parcelas = (await _repo.GetParcelasPorNossoNumeroAsync(idContaBancaria, nossos, ct))
                    .GroupBy(p => p.NossoNumero!).ToDictionary(g => g.Key, g => g.ToList());

                await _repo.AddRetornoAsync(retorno, ct);

                var aplicados = new HashSet<int>();
                var titulosAfetados = new HashSet<int>();
                foreach (var o in ocorrencias)
                {
                    var item = await ProcessarOcorrenciaAsync(conta, o, parcelas, aplicados, titulosAfetados, retorno, agora, ct);
                    item.EnsureCreationAudit(_currentUser);
                    retorno.RetornoItems.Add(item);
                }

                await _titulos.RecalcularTitulosAsync(titulosAfetados, ct);

                retorno.TotalItens = retorno.RetornoItems.Count;
                retorno.TotalBaixados = retorno.RetornoItems.Count(i => i.Resultado == "PROCESSADO" && i.ValorPago != null);
                retorno.TotalDivergencias = retorno.RetornoItems.Count(i => i.Resultado is "DIVERGENCIA" or "ERRO");
                await _repo.SaveAsync(ct);
                resultado = ParaDto(retorno);
            }, ct);

            return resultado!;
        }

        private async Task<RetornoItem> ProcessarOcorrenciaAsync(ContaBancarium conta, OcorrenciaRetorno o, Dictionary<string, List<ParcelaReceber>> parcelas,
            HashSet<int> aplicados, HashSet<int> titulosAfetados, Retorno retorno, DateTime agora, CancellationToken ct)
        {
            var liquidacao = o.Tipo == TipoOcorrencia.Liquidado;
            var item = new RetornoItem
            {
                NossoNumero = o.NossoNumero.Length > 0 ? o.NossoNumero : null,
                Ocorrencia = Limitar(o.CodigoOcorrencia ?? o.Tipo.ToString(), 20)!,
                ValorPago = liquidacao ? o.ValorPago : null,
                Juros = liquidacao ? o.Juros : null,
                Desconto = liquidacao ? o.Desconto : null,
                DataOcorrencia = o.DataOcorrencia ?? o.DataPagamento
            };

            if (o.Erro != null && o.Tipo != TipoOcorrencia.Rejeitado)
                return Resultado(item, "ERRO", o.Erro);

            if (!parcelas.TryGetValue(o.NossoNumero, out var lista))
                return Resultado(item, "DIVERGENCIA", "Nosso número desconhecido.");
            if (lista.Count > 1)
                return Resultado(item, "DIVERGENCIA", "Nosso número presente em mais de uma parcela da conta; ignorado.");

            var parcela = lista[0];
            item.IdParcelaReceber = parcela.IdParcelaReceber;

            switch (o.Tipo)
            {
                case TipoOcorrencia.Liquidado:
                {
                    if (aplicados.Contains(parcela.IdParcelaReceber))
                        return Resultado(item, "DIVERGENCIA", "Nosso número repetido no arquivo; a baixa já foi aplicada à parcela.");
                    var conf = Conferir(conta, o, parcela, valorETitulo: true);
                    if (conf != null) return Resultado(item, "DIVERGENCIA", conf);

                    var saldoAntes = parcela.Saldo;
                    var principal = o.ValorPago - o.Juros + o.Desconto;
                    var motivo = await _titulos.BaixarPorRetornoAsync(parcela, retorno, o.ValorPago, o.Juros, o.Desconto,
                        o.DataPagamento ?? default, agora, ct);
                    if (motivo != null) return Resultado(item, "DIVERGENCIA", motivo);
                    aplicados.Add(parcela.IdParcelaReceber);
                    titulosAfetados.Add(parcela.IdTituloReceber);
                    var pt = System.Globalization.CultureInfo.GetCultureInfo("pt-BR");
                    return Resultado(item, "PROCESSADO", principal < saldoAntes
                        ? $"Baixa parcial: principal {principal.ToString("N2", pt)} de saldo {saldoAntes.ToString("N2", pt)}"
                        : null);
                }

                case TipoOcorrencia.Rejeitado:
                {
                    if (parcela.Status is "PAGA" or "CANCELADA")
                        return Resultado(item, "DIVERGENCIA", $"Rejeição recebida para parcela {parcela.Status}. {o.Erro}");
                    var conf = Conferir(conta, o, parcela, valorETitulo: false);
                    if (conf != null) return Resultado(item, "DIVERGENCIA", conf);
                    if (parcela.IdRemessaVigente == null)
                        return Resultado(item, "IGNORADO", "Parcela sem remessa vigente; rejeição não aplicada. " + o.Erro);
                    // Legado (UBaixaBanco ~203-208): libera o reenvio (limpa vinculo com a remessa e o nosso numero).
                    parcela.IdRemessaVigente = null;
                    parcela.NossoNumero = null;
                    parcela.EnsureUpdateAudit(_currentUser);
                    return Resultado(item, "PROCESSADO", o.Erro);
                }

                default:
                    // Entrada confirmada / baixado / protestado / outras: somente registradas, sem mudar estado.
                    return Resultado(item, "IGNORADO", null);
            }
        }

        /// <summary>
        /// Segundo fator antes de qualquer baixa/liberacao. Campo nao interpretavel no arquivo = pulado. Devolve o texto da divergencia ou null.
        /// (a) seu numero (117-126): digitos INICIAIS (ignora sufixo de letras, ex. '12345A') x NF6 do nosso numero. So quando a chave codifica a NF
        ///     (NF_PARCELA); no SEQUENCIAL a chave nao contem a NF, entao (a) e pulado e (b)/(c) passam a ser o unico 2o fator (obrigatorios quando legiveis).
        ///     Sem falso positivo por NF grande: NossoNumeroBuilder (remessa) recusa NF > 999999, logo toda parcela remetida em NF_PARCELA tem a NF
        ///     inteira nos 6 digitos da chave e o seu numero (NF %-10s) a repete inteira; o digito extra de parcela (&gt;6 digitos) do legado e tolerado.
        /// (b) valor do titulo (153-165) x ValorOriginal OU Saldo atual (a remessa envia o Saldo; parcela parcialmente paga e reenviada volta com o Saldo).
        /// (c) vencimento x VencimentoOriginal/Acordado. Liquidacao: (a)(b)(c). Rejeicao: (a); e (c) tambem quando (a) nao pode rodar.
        /// </summary>
        private static string? Conferir(ContaBancarium conta, OcorrenciaRetorno o, ParcelaReceber parcela, bool valorETitulo)
        {
            var pt = System.Globalization.CultureInfo.GetCultureInfo("pt-BR");
            var seu = (o.SeuNumero ?? "").Trim();
            // Seu numero que COMECA por letra (ex. A12345) nao tem digitos iniciais: (a) fica pulado (decisao conservadora, nao e divergencia).
            var digitos = new string(seu.TakeWhile(char.IsAsciiDigit).ToArray());
            var aExecutou = false;
            if (conta.EstrategiaNossoNumero == "NF_PARCELA" && digitos.Length > 0 && digitos.Length <= 18 && o.NossoNumero.Length >= 6)
            {
                aExecutou = true;
                var nfChave = long.Parse(o.NossoNumero[..6]);
                // Decodificacao do legado: documento com mais de 6 digitos = NF + digito da parcela (ultimo digito).
                var igual = long.Parse(digitos) == nfChave || (digitos.Length > 6 && long.Parse(digitos[..^1]) == nfChave);
                if (!igual) return $"Seu número do arquivo ({seu}) não confere com a NF do nosso número ({nfChave}).";
            }
            // Rejeicao: o vencimento (c) so e exigido quando (a) nao pode rodar (SEQUENCIAL, ou seu numero sem digitos iniciais, ex. A12345),
            // para que a liberacao do reenvio nunca dependa de um unico fator. Valor do titulo nao e exigido na rejeicao.
            if (!valorETitulo && aExecutou) return null;
            if (valorETitulo && o.ValorTitulo is { } vt && vt != parcela.ValorOriginal && vt != parcela.Saldo)
                return $"Valor do título no arquivo ({vt.ToString("N2", pt)}) difere do valor original ({parcela.ValorOriginal.ToString("N2", pt)}) e do saldo ({parcela.Saldo.ToString("N2", pt)}) da parcela.";
            if (o.Vencimento is { } v && v != parcela.VencimentoOriginal && v != parcela.VencimentoAcordado)
                return $"Vencimento do arquivo ({v:dd/MM/yyyy}) difere do vencimento da parcela ({parcela.VencimentoOriginal:dd/MM/yyyy}"
                     + (parcela.VencimentoAcordado is { } a ? $" / acordado {a:dd/MM/yyyy}" : "") + ").";
            return null;
        }


        private static RetornoItem Resultado(RetornoItem item, string resultado, string? erro)
        {
            item.Resultado = resultado;
            item.Erro = Limitar(erro, 500);
            return item;
        }

        private static string? Limitar(string? s, int max) => s is { Length: > 0 } && s.Length > max ? s[..max] : s;

        private static string? NomeSeguro(string? nome)
        {
            var n = Path.GetFileName((nome ?? "").Replace('\\', '/')).Trim();
            return n.Length == 0 ? null : Limitar(n, 100);
        }

        private static async Task<byte[]> LerLimitadoAsync(Stream s, CancellationToken ct)
        {
            using var ms = new MemoryStream();
            var buf = new byte[81920];
            int n;
            while ((n = await s.ReadAsync(buf, ct)) > 0)
            {
                ms.Write(buf, 0, n);
                if (ms.Length > MaxBytes) throw new BadRequestException("Arquivo de retorno excede o limite de 2 MB.");
            }
            return ms.ToArray();
        }

        private static RetornoDetalheDto ParaDto(Retorno r) => new()
        {
            IdRetorno = r.IdRetorno, IdContaBancaria = r.IdContaBancaria, NomeArquivo = r.NomeArquivo, ProcessadoEm = r.ProcessadoEm,
            TotalItens = r.TotalItens, TotalBaixados = r.TotalBaixados, TotalDivergencias = r.TotalDivergencias,
            HashArquivo = r.HashArquivo, IdUsuario = r.IdUsuario,
            Itens = r.RetornoItems.Select(i => new RetornoItemDto
            {
                IdRetornoItem = i.IdRetornoItem, IdParcelaReceber = i.IdParcelaReceber, NossoNumero = i.NossoNumero, Ocorrencia = i.Ocorrencia,
                ValorPago = i.ValorPago, Juros = i.Juros, Desconto = i.Desconto, DataOcorrencia = i.DataOcorrencia,
                Resultado = i.Resultado, Erro = i.Erro
            }).ToList()
        };

        private int? SafeUserId()
        {
            try { var id = _currentUser.GetUsuarioLogadoId(); return id > 0 ? id : null; }
            catch { return null; }
        }
    }
}
