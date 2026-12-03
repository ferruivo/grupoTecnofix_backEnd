using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.BLL.Tributacao;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Tributacao;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;

namespace GrupoTecnofix_Api.BLL.Services
{
    public class TributacaoService : ITributacaoService
    {
        private readonly ITributacaoRepository _repo;
        public TributacaoService(ITributacaoRepository repo) => _repo = repo;

        public async Task<TributacaoParametrosDto> GetParametrosAsync(CancellationToken ct)
        {
            var emp = await _repo.GetEmpresaAsync(ct) ?? throw new KeyNotFoundException("Empresa não encontrada.");
            var excecoes = await _repo.ListExcecoesAtivasAsync(ct);

            var ano = DateTime.Today.Year;
            var avisos = new List<string>();
            var aIbs = ano > 2026 ? await _repo.GetIbsCbsAliquotaAsync(ano, ct) : null;
            var efet = ParametrosTributarios.Resolver(emp.Regime, emp.AliquotaRecIcms, null, avisos, ano, null,
                aIbs == null ? null : new(aIbs.AliquotaIbsUf, aIbs.AliquotaIbsMun, aIbs.AliquotaCbs));

            return new TributacaoParametrosDto
            {
                Regime = (emp.Regime ?? string.Empty).Trim(),
                RegimeDescricao = efet.Regime switch
                {
                    RegimeTributario.Simples => "Simples Nacional",
                    RegimeTributario.Real => "Lucro Real",
                    _ => "Lucro Presumido"
                },
                AliquotaPis = efet.AliquotaPis,
                AliquotaCofins = efet.AliquotaCofins,
                PisCofinsExcluiIcmsBase = efet.PisCofinsExcluiIcmsBase,
                AliquotaCreditoSn = efet.AliquotaCreditoSn,
                AliquotaIbsUf = efet.AliquotaIbsUf,
                AliquotaIbsMun = efet.AliquotaIbsMun,
                AliquotaCbs = efet.AliquotaCbs,
                AnoReferencia = ano,
                Avisos = avisos,
                ExcecoesProduto = excecoes.Select(x => new ExcecaoProdutoDto
                {
                    CodigoProduto = x.CodigoProduto, CstPis = x.CstPis, CstCofins = x.CstCofins, Observacao = x.Observacao
                }).ToList()
            };
        }

        public async Task UpdateExcecoesProdutoAsync(List<ExcecaoProdutoDto> itens, CancellationToken ct)
        {
            var codigos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var x in itens)
            {
                if (string.IsNullOrWhiteSpace(x.CodigoProduto))
                    throw new UnprocessableEntityException("Exceção de produto sem código.");
                if (!CstValido(x.CstPis) || !CstValido(x.CstCofins))
                    throw new UnprocessableEntityException($"Exceção do produto {x.CodigoProduto}: CST de PIS e COFINS devem ter 2 dígitos.");
                if (!codigos.Add(x.CodigoProduto.Trim()))
                    throw new UnprocessableEntityException($"Exceção duplicada para o produto {x.CodigoProduto}.");
            }

            // Upsert por código; os ausentes ficam inativos
            var existentes = await _repo.ListExcecoesForUpdateAsync(ct);
            foreach (var ex in existentes)
                if (!codigos.Contains(ex.CodigoProduto.Trim())) ex.Ativo = false;

            foreach (var x in itens)
            {
                var cod = x.CodigoProduto.Trim();
                var ex = existentes.FirstOrDefault(e => string.Equals(e.CodigoProduto.Trim(), cod, StringComparison.OrdinalIgnoreCase));
                if (ex == null)
                {
                    ex = new TributacaoExcecaoProduto { CodigoProduto = cod };
                    _repo.Add(ex);
                }
                ex.CstPis = x.CstPis.Trim();
                ex.CstCofins = x.CstCofins.Trim();
                ex.Observacao = x.Observacao;
                ex.Ativo = true;
            }

            await _repo.SaveAsync(ct);
        }

        private static bool CstValido(string? cst) =>
            cst != null && cst.Trim().Length == 2 && cst.Trim().All(char.IsDigit);

        public async Task<List<TributacaoMvaDto>> ListMvaAsync(string? uf, CancellationToken ct)
        {
            var l = await _repo.ListMvaAtivasAsync(uf?.Trim().ToUpperInvariant(), ct);
            return l.Select(x => new TributacaoMvaDto
            {
                Uf = x.Uf, Ncm = x.Ncm, Mva = x.Mva, IcmsInterno = x.IcmsInterno, IcmsInterestadual = x.IcmsInterestadual, Ativo = x.Ativo
            }).ToList();
        }

        public async Task UpdateMvaAsync(List<TributacaoMvaDto> itens, CancellationToken ct)
        {
            var chaves = new HashSet<string>();
            foreach (var m in itens)
            {
                var uf = (m.Uf ?? string.Empty).Trim().ToUpperInvariant();
                var ncm = new string((m.Ncm ?? string.Empty).Where(char.IsDigit).ToArray());
                if (uf.Length != 2) throw new UnprocessableEntityException("UF da MVA inválida.");
                if (ncm.Length < 2 || ncm.Length > 10) throw new UnprocessableEntityException($"NCM inválido para a UF {uf}.");
                Pct(m.Mva, "MVA"); Pct(m.IcmsInterno, "ICMS interno"); Pct(m.IcmsInterestadual, "ICMS interestadual");
                m.Uf = uf; m.Ncm = ncm;
                if (!chaves.Add(uf + "|" + ncm))
                    throw new UnprocessableEntityException($"MVA duplicada para {uf}/{ncm}.");
            }

            var existentes = await _repo.ListMvaForUpdateAsync(ct);
            foreach (var m in itens)
            {
                var e = existentes.FirstOrDefault(x => x.Uf == m.Uf && x.Ncm == m.Ncm);
                if (e == null)
                {
                    e = new TributacaoMva { Uf = m.Uf, Ncm = m.Ncm };
                    _repo.Add(e);
                }
                e.Mva = m.Mva; e.IcmsInterno = m.IcmsInterno; e.IcmsInterestadual = m.IcmsInterestadual; e.Ativo = m.Ativo;
            }
            await _repo.SaveAsync(ct);
        }

        public async Task<List<TributacaoDifalUfDto>> ListDifalUfAsync(CancellationToken ct)
        {
            var l = await _repo.ListDifalUfAtivasAsync(null, ct);
            return l.Select(x => new TributacaoDifalUfDto
            {
                Uf = x.Uf, AliquotaInterna = x.AliquotaInterna, AliquotaFcp = x.AliquotaFcp, BaseDupla = x.BaseDupla, Ativo = x.Ativo
            }).ToList();
        }

        /// <summary>Upsert por UF (mesmo padrão da MVA). UF ausente da lista não é alterada; use Ativo=false para desativar.</summary>
        public async Task UpdateDifalUfAsync(List<TributacaoDifalUfDto> itens, CancellationToken ct)
        {
            var ufs = new HashSet<string>();
            foreach (var d in itens)
            {
                var uf = (d.Uf ?? string.Empty).Trim().ToUpperInvariant();
                if (uf.Length != 2 || !uf.All(char.IsLetter)) throw new UnprocessableEntityException($"UF do DIFAL inválida: '{d.Uf}'.");
                if (!ufs.Add(uf)) throw new UnprocessableEntityException($"DIFAL duplicado para a UF {uf}.");
                Pct(d.AliquotaInterna, $"Alíquota interna ({uf})"); Pct(d.AliquotaFcp, $"FCP ({uf})");
                if (d.AliquotaInterna <= 0m) throw new UnprocessableEntityException($"Alíquota interna da UF {uf} deve ser maior que zero.");
                if (d.AliquotaInterna + d.AliquotaFcp >= 100m) throw new UnprocessableEntityException($"Alíquota interna + FCP da UF {uf} deve ser menor que 100.");
                d.Uf = uf;
            }

            var existentes = await _repo.ListDifalUfForUpdateAsync(ct);
            foreach (var d in itens)
            {
                var e = existentes.FirstOrDefault(x => x.Uf == d.Uf);
                if (e == null)
                {
                    e = new TributacaoDifalUf { Uf = d.Uf };
                    _repo.Add(e);
                }
                e.AliquotaInterna = d.AliquotaInterna; e.AliquotaFcp = d.AliquotaFcp; e.BaseDupla = d.BaseDupla; e.Ativo = d.Ativo;
            }
            await _repo.SaveAsync(ct);
        }

        public async Task<List<TributacaoIbsCbsAliquotaDto>> ListIbsCbsAliquotasAsync(CancellationToken ct)
            => (await _repo.ListIbsCbsAliquotasAsync(ct))
                .Select(x => new TributacaoIbsCbsAliquotaDto { Ano = x.Ano, AliquotaIbsUf = x.AliquotaIbsUf, AliquotaIbsMun = x.AliquotaIbsMun, AliquotaCbs = x.AliquotaCbs })
                .ToList();

        /// <summary>
        /// Upsert por ano das alíquotas de IBS/CBS do regime normal. 2026 fica no código (ano de teste, LC 214 art. 343/346).
        /// 2027-2028: IBS UF e Municipal fixados em 0,05% (LC 214 art. 344; regras UB18-10/UB37-10 rejeitam outro valor);
        /// a CBS (alíquota de referência do ano) tem de ser informada (&gt; 0).
        /// </summary>
        public async Task UpdateIbsCbsAliquotasAsync(List<TributacaoIbsCbsAliquotaDto> itens, CancellationToken ct)
        {
            var anos = new HashSet<int>();
            foreach (var a in itens)
            {
                if (a.Ano <= 2026 || a.Ano > 2100)
                    throw new UnprocessableEntityException($"Ano {a.Ano} inválido: 2026 (ano de teste) é fixo no sistema; cadastre a partir de 2027.");
                Pct(a.AliquotaIbsUf, $"Alíquota IBS UF ({a.Ano})"); Pct(a.AliquotaIbsMun, $"Alíquota IBS Municipal ({a.Ano})"); Pct(a.AliquotaCbs, $"Alíquota CBS ({a.Ano})");
                if (a.AliquotaCbs <= 0m)
                    throw new UnprocessableEntityException($"Alíquota CBS ({a.Ano}) deve ser maior que zero (alíquota de referência do ano).");
                if (a.Ano <= Utils.Tributacao.TributacaoDefaults.AnoFimIbsTransicao
                    && (a.AliquotaIbsUf != Utils.Tributacao.TributacaoDefaults.IbsUfTransicao || a.AliquotaIbsMun != Utils.Tributacao.TributacaoDefaults.IbsMunTransicao))
                    throw new UnprocessableEntityException(
                        $"Em {a.Ano} o IBS é {Utils.Tributacao.TributacaoDefaults.IbsUfTransicao:0.00}% UF + {Utils.Tributacao.TributacaoDefaults.IbsMunTransicao:0.00}% Municipal (LC 214 art. 344).");
                if (!anos.Add(a.Ano)) throw new UnprocessableEntityException($"Ano {a.Ano} informado em duplicidade.");
            }

            var existentes = await _repo.ListIbsCbsAliquotasForUpdateAsync(ct);
            foreach (var a in itens)
            {
                var e = existentes.FirstOrDefault(x => x.Ano == a.Ano);
                if (e == null)
                {
                    e = new TributacaoIbsCbsAliquota { Ano = a.Ano };
                    _repo.Add(e);
                }
                e.AliquotaIbsUf = a.AliquotaIbsUf; e.AliquotaIbsMun = a.AliquotaIbsMun; e.AliquotaCbs = a.AliquotaCbs;
            }
            await _repo.SaveAsync(ct);
        }

        public async Task<List<TributacaoSimplesAliquotaDto>> ListSimplesAliquotasAsync(int? ano, CancellationToken ct)
            => (await _repo.ListSimplesAliquotasAsync(ano, ct))
                .Select(x => new TributacaoSimplesAliquotaDto { Ano = x.Ano, Mes = x.Mes, AliquotaIbs = x.AliquotaIbs, AliquotaCbs = x.AliquotaCbs })
                .ToList();

        /// <summary>Upsert por ano/mês das alíquotas efetivas do Simples (IBS/CBS), informadas pelo contador.</summary>
        public async Task UpdateSimplesAliquotasAsync(List<TributacaoSimplesAliquotaDto> itens, CancellationToken ct)
        {
            var chaves = new HashSet<(int, int)>();
            foreach (var a in itens)
            {
                if (a.Ano < Utils.Tributacao.TributacaoDefaults.AnoInicioIbsCbsSimples || a.Ano > 2100)
                    throw new UnprocessableEntityException($"Ano {a.Ano} inválido: IBS/CBS do Simples no documento a partir de {Utils.Tributacao.TributacaoDefaults.AnoInicioIbsCbsSimples}.");
                if (a.Mes < 1 || a.Mes > 12) throw new UnprocessableEntityException($"Mês {a.Mes} inválido.");
                Pct(a.AliquotaIbs, $"Alíquota IBS ({a.Mes:00}/{a.Ano})"); Pct(a.AliquotaCbs, $"Alíquota CBS ({a.Mes:00}/{a.Ano})");
                if (!chaves.Add((a.Ano, a.Mes))) throw new UnprocessableEntityException($"Mês {a.Mes:00}/{a.Ano} informado em duplicidade.");
            }

            var existentes = await _repo.ListSimplesAliquotasForUpdateAsync(ct);
            foreach (var a in itens)
            {
                var e = existentes.FirstOrDefault(x => x.Ano == a.Ano && x.Mes == a.Mes);
                if (e == null)
                {
                    e = new TributacaoSimplesAliquota { Ano = a.Ano, Mes = a.Mes };
                    _repo.Add(e);
                }
                e.AliquotaIbs = a.AliquotaIbs; e.AliquotaCbs = a.AliquotaCbs;
            }
            await _repo.SaveAsync(ct);
        }

        public async Task<TributacaoClientesStDto> GetClientesStAsync(CancellationToken ct)
        {
            var l = await _repo.ListClientesStAtivosAsync(ct);
            return new TributacaoClientesStDto
            {
                IdClientes = l.Select(x => x.IdCliente).ToList(),
                Clientes = l.Select(x => new ClienteStDto { IdCliente = x.IdCliente, Nome = x.Nome }).ToList()
            };
        }

        public async Task UpdateClientesStAsync(TributacaoClientesStDto dto, CancellationToken ct)
        {
            var ids = dto.IdClientes.Distinct().ToHashSet();
            var existentes = await _repo.ListClientesStForUpdateAsync(ct);
            foreach (var e in existentes) e.Ativo = ids.Contains(e.IdCliente);
            foreach (var id in ids.Where(i => existentes.All(e => e.IdCliente != i)))
                _repo.Add(new TributacaoClienteSt { IdCliente = id, Ativo = true });
            await _repo.SaveAsync(ct);
        }

        private static void Pct(decimal v, string campo)
        {
            if (v < 0m || v > 100m) throw new UnprocessableEntityException($"{campo} deve estar entre 0 e 100.");
        }
    }
}
