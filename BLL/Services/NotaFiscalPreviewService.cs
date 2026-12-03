using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.BLL.Tributacao;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.NotaFiscal;
using GrupoTecnofix_Api.Utils;

namespace GrupoTecnofix_Api.BLL.Services
{
    /// <summary>
    /// Monta a entrada do motor (<see cref="MotorTributario"/>) a partir do banco e delega o cálculo.
    /// Preview, gravação (create/update) e recálculo passam por aqui: uma única implementação.
    /// </summary>
    public class NotaFiscalPreviewService : INotaFiscalPreviewService
    {
        private readonly INotaFiscalPreviewRepository _repo;
        private readonly ITributacaoRepository _tribRepo;

        public NotaFiscalPreviewService(INotaFiscalPreviewRepository repo, ITributacaoRepository tribRepo)
        {
            _repo = repo;
            _tribRepo = tribRepo;
        }

        public async Task<NotaFiscalPreviewResponseDto> GerarPreviewAsync(
            NotaFiscalPreviewRequestDto dto,
            CancellationToken ct)
        {
            if (dto.Itens == null || dto.Itens.Count == 0)
                throw new UnprocessableEntityException("Informe ao menos um item para gerar o preview.");

            var natureza = await _repo.GetNaturezaOperacaoAsync(dto.IdNaturezaOperacao, ct)
                ?? throw new KeyNotFoundException("Natureza de operação não encontrada.");

            var dataEmissao = dto.DataEmissao ?? DateOnly.FromDateTime(DateTime.Today);
            var avisos = new List<string>();

            var empresa = await _tribRepo.GetEmpresaAsync(ct);
            if (empresa == null)
                avisos.Add("Empresa não cadastrada: aplicado regime Normal/Lucro Presumido com parâmetros padrão.");

            var excecoes = await _tribRepo.ListExcecoesAtivasAsync(ct);
            // Simples a partir de 2027: alíquotas efetivas de IBS/CBS do mês de emissão (NT 2026.005, gTribSN).
            AliquotasSimplesInfo? aliqSimples = null;
            if (string.Equals(empresa?.Regime?.Trim(), "S", StringComparison.OrdinalIgnoreCase)
                && dataEmissao.Year >= Utils.Tributacao.TributacaoDefaults.AnoInicioIbsCbsSimples)
            {
                var a = await _tribRepo.GetSimplesAliquotaAsync(dataEmissao.Year, dataEmissao.Month, ct);
                if (a != null) aliqSimples = new AliquotasSimplesInfo(a.AliquotaIbs, a.AliquotaCbs);
            }
            // Regime normal a partir de 2027: alíquotas de IBS/CBS do ano (CBS plena), cadastradas pelo contador.
            Utils.Tributacao.TributacaoDefaults.AliquotasIbsCbs? aliqIbsCbs = null;
            if (!string.Equals(empresa?.Regime?.Trim(), "S", StringComparison.OrdinalIgnoreCase) && dataEmissao.Year > 2026)
            {
                var a = await _tribRepo.GetIbsCbsAliquotaAsync(dataEmissao.Year, ct);
                if (a != null) aliqIbsCbs = new(a.AliquotaIbsUf, a.AliquotaIbsMun, a.AliquotaCbs);
            }
            var parametros = ParametrosTributarios.Resolver(
                empresa?.Regime, empresa?.AliquotaRecIcms,
                excecoes.Select(x => new ExcecaoProdutoInfo(x.CodigoProduto, x.CstPis, x.CstCofins)),
                avisos, dataEmissao.Year, aliqSimples, aliqIbsCbs);

            var produtos = (await _tribRepo.GetProdutosAsync(dto.Itens.Select(i => i.IdProduto), ct))
                .ToDictionary(p => p.IdProduto);

            var itens = new List<ItemTributacaoEntrada>(dto.Itens.Count);
            foreach (var i in dto.Itens)
            {
                if (!produtos.TryGetValue(i.IdProduto, out var prod))
                    throw new KeyNotFoundException($"Produto {i.IdProduto} não encontrado.");

                itens.Add(new ItemTributacaoEntrada
                {
                    OrigemItem = i.OrigemItem,
                    IdProduto = i.IdProduto,
                    CodigoProduto = prod.Codigo,
                    DescricaoProduto = prod.Descricao,
                    Ncm = prod.Ncm,
                    CstIcms = prod.CstIcms,
                    CstIpi = prod.CstIpi,
                    Cfop = string.IsNullOrWhiteSpace(i.Cfop) ? natureza.Cfop1 : i.Cfop,
                    Quantidade = i.Quantidade,
                    PrecoUnitario = i.PrecoUnitario,
                    ValorDesconto = i.ValorDesconto,
                    ValorFrete = i.ValorFrete,
                    ValorSeguro = i.ValorSeguro,
                    ValorOutrasDespesas = i.ValorOutrasDespesas,
                    PercentualIcms = i.PercentualIcms,
                    PercentualIpi = i.PercentualIpi,
                    Importacao = i.Importacao
                });
            }

            var destInfo = await _tribRepo.GetDestinatarioAsync(dto.TipoDestinatario, dto.IdDestinatario, ct);
            if (destInfo == null)
                avisos.Add("Destinatário não informado/encontrado: Suframa, IPI na base do ICMS, ICMS-ST e CSOSN (CNPJ x CPF) não aplicados.");
            var destinatario = destInfo == null ? new DestinatarioTributario() : new DestinatarioTributario
            {
                Documento = destInfo.Documento,
                Uf = destInfo.Uf,
                Suframa = destInfo.Suframa,
                CodigoMunicipioIbge = destInfo.CodigoMunicipioIbge,
                IpiBaseIcms = destInfo.IpiBaseIcms,
                CalculaSt = destInfo.CalculaSt,
                IndIeDest = destInfo.IndIeDest
            };

            var mvas = destinatario.CalculaSt
                ? (await _tribRepo.ListMvaAtivasAsync(destinatario.Uf, ct))
                    .Select(m => new MvaInfo(m.Uf, m.Ncm, m.Mva, m.IcmsInterno, m.IcmsInterestadual)).ToList()
                : new List<MvaInfo>();

            // DIFAL: parâmetros da UF de destino (só quando o destinatário é não contribuinte).
            DifalUfInfo? difal = null;
            if (destinatario.IndIeDest == 9 && !string.IsNullOrWhiteSpace(destinatario.Uf))
            {
                var d = (await _tribRepo.ListDifalUfAtivasAsync(destinatario.Uf.Trim().ToUpperInvariant(), ct)).FirstOrDefault();
                if (d != null) difal = new DifalUfInfo(d.Uf, d.AliquotaInterna, d.AliquotaFcp, d.BaseDupla);
            }

            return MotorTributario.Calcular(new EntradaTributacao
            {
                Parametros = parametros,
                DataEmissao = dataEmissao,
                IdNaturezaOperacao = dto.IdNaturezaOperacao,
                NaturezaVenda = string.Equals(natureza.Venda?.Trim(), "S", StringComparison.OrdinalIgnoreCase),
                Destinatario = destinatario,
                UfEmitente = empresa?.Uf,
                Difal = difal,
                Mvas = mvas,
                ValorFrete = dto.ValorFrete,
                ValorSeguro = dto.ValorSeguro,
                ValorDesconto = dto.ValorDesconto,
                ValorDespesasAcessorias = dto.ValorDespesasAcessorias,
                Itens = itens,
                Avisos = avisos
            });
        }
    }
}
