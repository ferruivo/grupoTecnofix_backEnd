using System.Security.Cryptography;
using GrupoTecnofix_Api.BLL.Cobranca;
using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.Remessa;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;

namespace GrupoTecnofix_Api.BLL.Services
{
    public class RemessasService : IRemessasService
    {
        public const int MaxParcelasPorRemessa = 500;

        private readonly IRemessasRepository _repo;
        private readonly ProvedorCobrancaFactory _factory;
        private readonly ICurrentUserService _currentUser;

        public RemessasService(IRemessasRepository repo, ProvedorCobrancaFactory factory, ICurrentUserService currentUser)
        {
            _repo = repo;
            _factory = factory;
            _currentUser = currentUser;
        }

        private static void Paginar(ref int page, ref int pageSize)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 200) pageSize = 200;
        }

        public Task<PagedResult<RemessaListDto>> GetPagedAsync(int page, int pageSize, int? idConta, string? status, DateOnly? de, DateOnly? ate, CancellationToken ct)
        {
            Paginar(ref page, ref pageSize);
            return _repo.GetListPagedAsync(page, pageSize, idConta, status, de, ate, ct);
        }

        public async Task<RemessaDetalheDto> GetByIdAsync(int id, CancellationToken ct)
            => await _repo.GetDetalheAsync(id, ct) ?? throw new KeyNotFoundException("Remessa não encontrada.");

        public async Task<RemessaArquivoDto> GetArquivoAsync(int id, CancellationToken ct)
            => await _repo.GetArquivoAsync(id, ct) ?? throw new KeyNotFoundException("Arquivo da remessa não encontrado.");

        public async Task<PagedResult<ParcelaElegivelDto>> GetElegiveisPagedAsync(int idConta, int page, int pageSize, CancellationToken ct)
        {
            Paginar(ref page, ref pageSize);
            var conta = await _repo.GetContaAsync(idConta, ct) ?? throw new KeyNotFoundException("Conta bancária não encontrada.");
            return await _repo.GetElegiveisPagedAsync(conta, page, pageSize, ct);
        }

        public async Task<RemessaGeradaDto> GerarAsync(int idConta, IReadOnlyList<int> idsParcela, CancellationToken ct)
        {
            var ids = (idsParcela ?? Array.Empty<int>()).Distinct().ToList();
            if (ids.Count == 0) throw new BadRequestException("Informe ao menos uma parcela.");
            if (ids.Count > MaxParcelasPorRemessa) throw new BadRequestException($"Máximo de {MaxParcelasPorRemessa} parcelas por remessa.");

            RemessaGeradaDto? resultado = null;

            await _repo.ExecuteInTransactionAsync(async () =>
            {
                _repo.ResetTracking();   // retry da estrategia: nada rastreado da tentativa anterior sobrevive
                // Serializa o incremento da sequência da conta.
                await _repo.LockContaAsync(idConta, ct);
                // Mesmo lock da baixa/retorno: uma baixa concorrente termina (ou espera) antes de validarmos a elegibilidade.
                await _repo.LockTitulosDasParcelasAsync(ids, ct);
                var conta = await _repo.GetContaAsync(idConta, ct) ?? throw new KeyNotFoundException("Conta bancária não encontrada.");
                if (!conta.Ativo) throw new BadRequestException("Conta bancária inativa.");

                var provedor = _factory.Obter(conta.Provedor);
                if (!provedor.Capacidades.HasFlag(ProvedorCapacidades.RemessaArquivo))
                    throw new BadRequestException("O provedor da conta não gera remessa em arquivo.");

                var empresa = await _repo.GetEmpresaAsync(conta.IdEmpresa, ct) ?? throw new BadRequestException("Empresa da conta não encontrada.");
                var rows = await _repo.GetParcelasRemessaAsync(ids, ct);
                var porId = rows.ToDictionary(r => r.IdParcelaReceber);
                var exigeNf = conta.EstrategiaNossoNumero == "NF_PARCELA";

                var naoEncontradas = ids.Where(i => !porId.ContainsKey(i)).ToList();
                var invalidas = new List<int>();   // 400: dados que impedem a remessa
                var conflitos = new List<int>();   // 409: estado da parcela
                foreach (var r in rows)
                {
                    if (r.Status != "ABERTA" || r.TituloCancelado || r.IdRemessaVigente != null || (r.IdContaBancaria != null && r.IdContaBancaria != idConta))
                        conflitos.Add(r.IdParcelaReceber);
                    else if (r.IdEmpresaTitulo != conta.IdEmpresa || !r.ClienteExiste || (exigeNf && r.NumeroNota == null))
                        invalidas.Add(r.IdParcelaReceber);
                }
                if (conflitos.Count > 0)
                    throw new ConflictException($"Parcelas não elegíveis (já remetidas, não abertas ou de outra conta): {string.Join(", ", conflitos)}.");
                if (naoEncontradas.Count > 0)
                    throw new BadRequestException($"Parcelas inexistentes: {string.Join(", ", naoEncontradas)}.");
                if (invalidas.Count > 0)
                    throw new BadRequestException($"Parcelas sem dados para remessa (empresa diferente, cliente ausente ou título sem NF): {string.Join(", ", invalidas)}.");

                var munIds = rows.SelectMany(r => new[] { r.IdMunicipioCob ?? r.IdMunicipio });
                var municipios = await _repo.GetMunicipiosAsync(munIds, ct);

                var ordenadas = rows.OrderBy(r => r.NumeroNota ?? r.IdParcelaReceber).ThenBy(r => r.Numero).ThenBy(r => r.IdParcelaReceber).ToList();
                var paraRemessa = new List<ParcelaParaRemessa>();
                foreach (var r in ordenadas)
                {
                    // Legado (URemessaBanco.pas ~232, ~240-242): vencimento = vencimento_inicial (VencimentoOriginal, nao o acordado); parcela do nosso numero = Ord(desdobramento[1])-64.
                    var desd = string.IsNullOrEmpty(r.Desdobramento) ? (char)(64 + r.Numero) : r.Desdobramento[0];
                    var nosso = NossoNumeroBuilder.Montar(conta.EstrategiaNossoNumero, r.NumeroNota ?? 0, desd - 64, r.IdParcelaReceber);
                    var munId = r.IdMunicipioCob ?? r.IdMunicipio;
                    municipios.TryGetValue(munId, out var mun);
                    var end = string.IsNullOrWhiteSpace(r.EnderecoCob)
                        ? $"{r.Endereco} {r.NumeroEndereco}".Trim()
                        : $"{r.EnderecoCob} {r.NumeroCob}".Trim();
                    var sacado = new SacadoRemessa(
                        r.Nome ?? "", r.Cpf, r.Cnpj, end,
                        string.IsNullOrWhiteSpace(r.BairroCob) ? r.Bairro ?? "" : r.BairroCob,
                        string.IsNullOrWhiteSpace(r.CepCob) ? r.Cep ?? "" : r.CepCob,
                        mun.Nome ?? "", mun.Uf ?? "");
                    // Título manual sem NF (só SEQUENCIAL): o campo documento usa o id da parcela.
                    paraRemessa.Add(new ParcelaParaRemessa(r.IdParcelaReceber, r.NumeroNota ?? r.IdParcelaReceber, r.Numero, desd, r.DataEmissao,
                        r.VencimentoOriginal, r.Saldo, sacado, nosso));
                }

                var sequencial = conta.ProximaSequenciaRemessa;
                var agora = DateTime.Now;
                var arquivo = provedor.GerarRemessa(new ContextoRemessa
                {
                    Conta = conta, RazaoSocial = empresa.RazaoSocial, Cnpj = empresa.Cnpj, Sequencial = sequencial, GeradoEm = agora
                }, paraRemessa);

                // Daqui em diante só mutações (tudo já validado e gerado).
                var hash = Convert.ToHexString(SHA256.HashData(arquivo.Conteudo)).ToLowerInvariant();
                var remessa = new Remessa
                {
                    IdContaBancaria = conta.IdContaBancaria, IdEmpresa = conta.IdEmpresa, Sequencial = sequencial, GeradaEm = agora,
                    IdUsuario = SafeUserId(), NomeArquivo = arquivo.NomeArquivo, Conteudo = arquivo.Conteudo, HashArquivo = hash,
                    QuantidadeItens = paraRemessa.Count, ValorTotal = paraRemessa.Sum(p => p.Valor), Status = "GERADA"
                };
                remessa.EnsureCreationAudit(_currentUser);

                var tracked = (await _repo.GetParcelasTrackedAsync(ids, ct)).ToDictionary(p => p.IdParcelaReceber);
                // Revalida sobre as linhas efetivamente alteradas (corrida baixa x remessa), antes de qualquer mutação.
                var mudou = tracked.Values.Where(p => p.Status != "ABERTA" || p.IdRemessaVigente != null
                                                      || (p.IdContaBancaria != null && p.IdContaBancaria != idConta))
                    .Select(p => p.IdParcelaReceber).ToList();
                if (mudou.Count > 0)
                    throw new ConflictException($"Parcelas deixaram de ser elegíveis (alteradas por outro usuário): {string.Join(", ", mudou)}. Atualize a lista e tente novamente.");

                foreach (var item in arquivo.Itens)
                {
                    var ri = new RemessaItem { IdParcelaReceber = item.IdParcelaReceber, NossoNumero = item.NossoNumero, OcorrenciaEnviada = item.Ocorrencia };
                    ri.EnsureCreationAudit(_currentUser);
                    remessa.RemessaItems.Add(ri);

                    var p = tracked[item.IdParcelaReceber];
                    p.NossoNumero = item.NossoNumero;
                    p.IdContaBancaria = conta.IdContaBancaria;
                    p.IdRemessaVigenteNavigation = remessa;
                    p.EnsureUpdateAudit(_currentUser);
                }
                conta.ProximaSequenciaRemessa = sequencial + 1;
                conta.EnsureUpdateAudit(_currentUser);

                await _repo.AddRemessaAsync(remessa, ct);
                await _repo.SaveAsync(ct);

                resultado = new RemessaGeradaDto
                {
                    IdRemessa = remessa.IdRemessa, Sequencial = sequencial, NomeArquivo = arquivo.NomeArquivo,
                    QuantidadeItens = remessa.QuantidadeItens, ValorTotal = remessa.ValorTotal, HashArquivo = hash
                };
            }, ct);

            return resultado!;
        }

        public async Task CancelarAsync(int idRemessa, string motivo, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(motivo)) throw new BadRequestException("Informe o motivo do cancelamento.");

            await _repo.ExecuteInTransactionAsync(async () =>
            {
                _repo.ResetTracking();
                var remessa = await _repo.GetRemessaAsync(idRemessa, ct) ?? throw new KeyNotFoundException("Remessa não encontrada.");
                if (remessa.Status != "GERADA")
                    throw new ConflictException($"Só é possível cancelar remessa GERADA (status atual: {remessa.Status}).");

                var vigentes = await _repo.GetParcelasVigentesDaRemessaAsync(idRemessa, ct);
                if (vigentes.Any(p => p.Status != "ABERTA"))
                    throw new ConflictException("Não é possível cancelar: há parcela da remessa já paga, parcial ou cancelada. O nosso número é preservado para conciliar o retorno do banco.");
                if (vigentes.Count > 0 && await _repo.ExisteRetornoItemDasParcelasAsync(vigentes.Select(p => p.IdParcelaReceber).ToList(), ct))
                    throw new ConflictException("Não é possível cancelar: já existe retorno bancário processado para parcela desta remessa.");

                remessa.Status = "CANCELADA";
                remessa.EnsureUpdateAudit(_currentUser);

                foreach (var p in vigentes)
                {
                    p.IdRemessaVigente = null;
                    p.NossoNumero = null;
                    p.EnsureUpdateAudit(_currentUser);
                }
                // Sequencial NÃO é devolvido à conta.
                await _repo.SaveAsync(ct);
            }, ct);
        }

        private int? SafeUserId()
        {
            try { var id = _currentUser.GetUsuarioLogadoId(); return id > 0 ? id : null; }
            catch { return null; }
        }
    }
}
