using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using GrupoTecnofix_Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    /// <summary>
    /// Certificado de Qualidade por NF. Rastro igual ao legado (UCertificado): inotafiscal.idconsumo -> consumolote -> lote
    /// -> inspecaolote (+ especificacoes do produto). Itens sem idconsumo caem no fallback consumolote.notafiscal + produto.
    /// </summary>
    public class CertificadoQualidadeRepository : ICertificadoQualidadeRepository
    {
        private readonly AppDbContext _db;

        public CertificadoQualidadeRepository(AppDbContext db) => _db = db;

        public async Task<CertificadoBrutoDto?> GetAsync(CertificadoQualidadeFiltroDto f, CancellationToken ct)
        {
            var nq = _db.NotaFiscals.AsNoTracking().AsQueryable();
            if (f.IdNotaFiscal.HasValue)
                nq = nq.Where(n => n.IdNotaFiscal == f.IdNotaFiscal.Value);
            else
            {
                var num = f.NumeroNota ?? 0;
                nq = nq.Where(n => n.NumeroNota == num);
                if (f.Serie.HasValue) nq = nq.Where(n => n.Serie == f.Serie.Value);
            }
            var nota = await nq.OrderByDescending(n => n.DataEmissao).ThenByDescending(n => n.IdNotaFiscal).FirstOrDefaultAsync(ct);
            if (nota == null) return null;

            var bruto = new CertificadoBrutoDto
            {
                Nota = new CertificadoNotaDto
                {
                    IdNotaFiscal = nota.IdNotaFiscal,
                    NumeroNota = nota.NumeroNota,
                    Serie = nota.Serie,
                    DataEmissao = nota.DataEmissao,
                    Status = nota.Status
                }
            };

            var emp = await _db.Empresas.AsNoTracking().OrderBy(e => e.IdEmpresa).FirstOrDefaultAsync(ct);
            if (emp != null)
                bruto.Empresa = new CertificadoEmpresaDto
                {
                    RazaoSocial = emp.RazaoSocial,
                    Cnpj = emp.Cnpj,
                    InscricaoEstadual = emp.InscricaoEstadual,
                    Endereco = $"{emp.Endereco}, {emp.Numero} - {emp.Bairro}",
                    Cep = emp.Cep,
                    Telefone = emp.Telefone
                };

            if (nota.IdDestinatario.HasValue)
            {
                var idd = nota.IdDestinatario.Value;
                var tipo = (nota.TipoDestinatario ?? "").ToUpper();
                if (tipo == "F" || tipo == "FORNECEDOR")
                {
                    var forn = await _db.Fornecedores.AsNoTracking().Where(x => x.IdFornecedor == idd).FirstOrDefaultAsync(ct);
                    if (forn != null)
                        bruto.Cliente = new CertificadoClienteDto { IdCliente = idd, Nome = forn.Razaosocial ?? forn.Fantasia ?? "", CpfCnpj = forn.Cpfcnpj };
                }
                else
                {
                    var cli = await _db.Clientes.AsNoTracking().Where(x => x.IdCliente == idd).FirstOrDefaultAsync(ct);
                    if (cli != null)
                        bruto.Cliente = new CertificadoClienteDto { IdCliente = idd, Nome = cli.Nome != "" ? cli.Nome : cli.Fantasia, CpfCnpj = cli.Cnpj ?? cli.Cpf };
                }
            }

            var itens = await _db.NotaFiscalItems.AsNoTracking()
                .Where(i => i.IdNotaFiscal == nota.IdNotaFiscal).OrderBy(i => i.Item).ToListAsync(ct);

            // consumos: por idconsumo do item; fallback por NF + produto
            var idsConsumo = itens.Where(i => i.IdConsumo.HasValue).Select(i => i.IdConsumo!.Value).ToList();
            var consumos = await _db.Consumolotes.AsNoTracking()
                .Where(c => idsConsumo.Contains(c.IdConsumolote) || c.Notafiscal == nota.NumeroNota).ToListAsync(ct);

            var idsLote = consumos.Select(c => c.Idlote).Distinct().ToList();
            var lotes = await (from l in _db.Lotes.AsNoTracking()
                               where idsLote.Contains(l.IdLote)
                               join pc in _db.PedidosCompras.AsNoTracking() on l.PedidoCompra equals pc.IdPedidoCompra into pcj
                               from pc in pcj.DefaultIfEmpty()
                               join fo in _db.Fornecedores.AsNoTracking() on (pc == null ? 0 : pc.IdFornecedor) equals fo.IdFornecedor into foj
                               from fo in foj.DefaultIfEmpty()
                               select new
                               {
                                   l.IdLote, l.IdProduto, l.DataEntrada, l.Certificado,
                                   Fornecedor = fo == null ? null : (fo.Razaosocial ?? fo.Fantasia)
                               }).ToListAsync(ct);

            var insp = await _db.Set<LoteInspecao>().AsNoTracking().Where(x => idsLote.Contains(x.IdLote)).ToListAsync(ct);
            var idsProd = lotes.Select(l => l.IdProduto).Distinct().ToList();
            var specs = await _db.Set<ProdutoEspecificacao>().AsNoTracking().Where(x => idsProd.Contains(x.IdProduto)).ToListAsync(ct);
            var descEsp = await _db.Especificacoes.AsNoTracking().ToDictionaryAsync(e => e.IdEspecificacao, e => e.Descricao, ct);

            foreach (var it in itens)
            {
                var cons = it.IdConsumo.HasValue
                    ? consumos.Where(c => c.IdConsumolote == it.IdConsumo.Value).ToList()
                    : consumos.Where(c => c.Notafiscal == nota.NumeroNota && c.Idproduto == it.IdProduto).ToList();

                var bi = new CertificadoBrutoItemDto
                {
                    ItemNota = it.Item,
                    IdProduto = it.IdProduto,
                    CodigoProduto = it.CodigoProduto,
                    DescricaoProduto = it.DescricaoProduto,
                    PedidoCliente = it.PedidoCliente,
                    Unidade = it.Unidade,
                    QuantidadeItem = it.Quantidade
                };

                foreach (var g in cons.GroupBy(c => c.Idlote))
                {
                    var lote = lotes.FirstOrDefault(l => l.IdLote == g.Key);
                    var bl = new CertificadoBrutoLoteDto
                    {
                        IdLote = g.Key,
                        Quantidade = g.Sum(c => c.Quantidade),
                        Fornecedor = lote?.Fornecedor,
                        DataEntrada = lote?.DataEntrada,
                        Certificado = lote?.Certificado
                    };

                    var insLote = insp.Where(x => x.IdLote == g.Key).ToList();
                    var specLote = lote == null ? new List<ProdutoEspecificacao>() : specs.Where(s => s.IdProduto == lote.IdProduto).ToList();
                    var idsEsp = insLote.Select(x => x.IdEspecificacao).Union(specLote.Select(s => s.IdEspecificacao)).Distinct().OrderBy(x => x);

                    foreach (var ide in idsEsp)
                    {
                        var li = insLote.FirstOrDefault(x => x.IdEspecificacao == ide);
                        var sp = specLote.FirstOrDefault(s => s.IdEspecificacao == ide);
                        bl.Inspecoes.Add(new CertificadoBrutoInspecaoDto
                        {
                            IdEspecificacao = ide,
                            Descricao = descEsp.TryGetValue(ide, out var d) ? d : $"Especificacao {ide}",
                            EspecMinimo = sp?.Minimo,
                            EspecMaximo = sp?.Maximo,
                            EspecAproximado = sp?.Aproximado,
                            Minimo = li?.Minimo,
                            Maximo = li?.Maximo,
                            Aproximado = li?.Aproximado,
                            Observacao = li?.Observacao,
                            DataCadastro = li?.DataCadastro,
                            Inspecionada = li != null
                        });
                    }
                    bi.Lotes.Add(bl);
                }
                bruto.Itens.Add(bi);
            }

            return bruto;
        }
    }
}
