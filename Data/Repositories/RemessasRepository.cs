using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.Remessa;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    public class RemessasRepository : IRemessasRepository
    {
        private readonly AppDbContext _db;

        public RemessasRepository(AppDbContext db) => _db = db;

        public async Task<PagedResult<RemessaListDto>> GetListPagedAsync(int page, int pageSize, int? idConta, string? status, DateOnly? de, DateOnly? ate, CancellationToken ct)
        {
            var q = _db.Remessas.AsNoTracking().AsQueryable();
            if (idConta.HasValue) q = q.Where(r => r.IdContaBancaria == idConta.Value);
            if (!string.IsNullOrWhiteSpace(status)) { var s = status.Trim().ToUpper(); q = q.Where(r => r.Status == s); }
            if (de.HasValue) { var d = de.Value.ToDateTime(TimeOnly.MinValue); q = q.Where(r => r.GeradaEm >= d); }
            if (ate.HasValue) { var a = ate.Value.AddDays(1).ToDateTime(TimeOnly.MinValue); q = q.Where(r => r.GeradaEm < a); }

            var total = await q.CountAsync(ct);
            var items = await q
                .OrderByDescending(r => r.GeradaEm).ThenByDescending(r => r.IdRemessa)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(r => new RemessaListDto
                {
                    IdRemessa = r.IdRemessa, IdContaBancaria = r.IdContaBancaria,
                    ContaDescricao = _db.ContaBancaria.Where(c => c.IdContaBancaria == r.IdContaBancaria).Select(c => c.Descricao).FirstOrDefault(),
                    Sequencial = r.Sequencial, GeradaEm = r.GeradaEm, NomeArquivo = r.NomeArquivo,
                    QuantidadeItens = r.QuantidadeItens, ValorTotal = r.ValorTotal, Status = r.Status
                })
                .ToListAsync(ct);
            return new PagedResult<RemessaListDto> { Page = page, PageSize = pageSize, TotalItems = total, Items = items };
        }

        public async Task<RemessaDetalheDto?> GetDetalheAsync(int id, CancellationToken ct)
        {
            var dto = await _db.Remessas.AsNoTracking().Where(r => r.IdRemessa == id)
                .Select(r => new RemessaDetalheDto
                {
                    IdRemessa = r.IdRemessa, IdContaBancaria = r.IdContaBancaria, IdEmpresa = r.IdEmpresa, IdUsuario = r.IdUsuario,
                    ContaDescricao = _db.ContaBancaria.Where(c => c.IdContaBancaria == r.IdContaBancaria).Select(c => c.Descricao).FirstOrDefault(),
                    Sequencial = r.Sequencial, GeradaEm = r.GeradaEm, NomeArquivo = r.NomeArquivo, HashArquivo = r.HashArquivo,
                    QuantidadeItens = r.QuantidadeItens, ValorTotal = r.ValorTotal, Status = r.Status
                })
                .FirstOrDefaultAsync(ct);
            if (dto == null) return null;

            dto.Itens = await (from i in _db.RemessaItems.AsNoTracking()
                               where i.IdRemessa == id
                               join p in _db.ParcelaRecebers.AsNoTracking() on i.IdParcelaReceber equals p.IdParcelaReceber
                               join t in _db.TituloRecebers.AsNoTracking() on p.IdTituloReceber equals t.IdTituloReceber
                               orderby i.NossoNumero
                               select new RemessaItemDto
                               {
                                   IdRemessaItem = i.IdRemessaItem, IdParcelaReceber = i.IdParcelaReceber, NossoNumero = i.NossoNumero,
                                   OcorrenciaEnviada = i.OcorrenciaEnviada, NumeroDocumento = t.NumeroDocumento,
                                   Desdobramento = p.Desdobramento, Saldo = p.Saldo
                               }).ToListAsync(ct);
            return dto;
        }

        public Task<RemessaArquivoDto?> GetArquivoAsync(int id, CancellationToken ct)
            => _db.Remessas.AsNoTracking().Where(r => r.IdRemessa == id && r.Conteudo != null)
                .Select(r => new RemessaArquivoDto { NomeArquivo = r.NomeArquivo ?? ("remessa-" + r.IdRemessa), Conteudo = r.Conteudo! })
                .FirstOrDefaultAsync(ct);

        public async Task<PagedResult<ParcelaElegivelDto>> GetElegiveisPagedAsync(ContaBancarium conta, int page, int pageSize, CancellationToken ct)
        {
            var idConta = conta.IdContaBancaria;
            var exigeNf = conta.EstrategiaNossoNumero == "NF_PARCELA";
            var q = from p in _db.ParcelaRecebers.AsNoTracking()
                    join t in _db.TituloRecebers.AsNoTracking() on p.IdTituloReceber equals t.IdTituloReceber
                    where p.Status == "ABERTA" && p.IdRemessaVigente == null
                          && (p.IdContaBancaria == null || p.IdContaBancaria == idConta)
                          && t.IdEmpresa == conta.IdEmpresa
                          && t.Status != "CANCELADO"
                          && (!exigeNf || t.IdNotaFiscal != null)
                          && !_db.NotaFiscals.Any(nf => nf.IdNotaFiscal == t.IdNotaFiscal && nf.Status == "CANCELADA")
                    join c in _db.Clientes.AsNoTracking() on t.IdCliente equals c.IdCliente into cg
                    from c in cg.DefaultIfEmpty()
                    select new { p, t, c };

            var total = await q.CountAsync(ct);
            var items = await q
                .OrderBy(x => x.p.VencimentoAcordado ?? x.p.VencimentoOriginal).ThenBy(x => x.p.IdParcelaReceber)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(x => new ParcelaElegivelDto
                {
                    IdParcelaReceber = x.p.IdParcelaReceber, IdTituloReceber = x.t.IdTituloReceber, NumeroDocumento = x.t.NumeroDocumento,
                    IdCliente = x.t.IdCliente, ClienteNome = x.c != null ? x.c.Nome : null, Numero = x.p.Numero,
                    Desdobramento = x.p.Desdobramento, Vencimento = x.p.VencimentoAcordado ?? x.p.VencimentoOriginal, Saldo = x.p.Saldo
                })
                .ToListAsync(ct);
            return new PagedResult<ParcelaElegivelDto> { Page = page, PageSize = pageSize, TotalItems = total, Items = items };
        }

        public async Task LockContaAsync(int idConta, CancellationToken ct)
        {
            if (!_db.Database.IsRelational()) return;
            await _db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT 1 FROM ContaBancaria WITH (UPDLOCK, ROWLOCK) WHERE IdContaBancaria = {idConta}", ct);
        }

        public Task<ContaBancarium?> GetContaAsync(int idConta, CancellationToken ct)
            => _db.ContaBancaria.FirstOrDefaultAsync(c => c.IdContaBancaria == idConta, ct);

        public Task<EmpresaRemessaRow?> GetEmpresaAsync(int idEmpresa, CancellationToken ct)
            => _db.Empresas.AsNoTracking().Where(e => e.IdEmpresa == idEmpresa)
                .Select(e => new EmpresaRemessaRow { RazaoSocial = e.RazaoSocial, Cnpj = e.Cnpj })
                .FirstOrDefaultAsync(ct);

        public Task<List<ParcelaRemessaRow>> GetParcelasRemessaAsync(IReadOnlyCollection<int> ids, CancellationToken ct)
            => (from p in _db.ParcelaRecebers.AsNoTracking()
                where ids.Contains(p.IdParcelaReceber)
                join t in _db.TituloRecebers.AsNoTracking() on p.IdTituloReceber equals t.IdTituloReceber
                join nf in _db.NotaFiscals.AsNoTracking() on t.IdNotaFiscal equals (long?)nf.IdNotaFiscal into nfg
                from nf in nfg.DefaultIfEmpty()
                join c in _db.Clientes.AsNoTracking() on t.IdCliente equals c.IdCliente into cg
                from c in cg.DefaultIfEmpty()
                select new ParcelaRemessaRow
                {
                    IdParcelaReceber = p.IdParcelaReceber, Status = p.Status, IdRemessaVigente = p.IdRemessaVigente,
                    TituloCancelado = t.Status == "CANCELADO" || (nf != null && nf.Status == "CANCELADA"),
                    IdContaBancaria = p.IdContaBancaria, Numero = p.Numero, Desdobramento = p.Desdobramento,
                    VencimentoOriginal = p.VencimentoOriginal, VencimentoAcordado = p.VencimentoAcordado, Saldo = p.Saldo,
                    IdEmpresaTitulo = t.IdEmpresa, DataEmissao = t.DataEmissao, IdNotaFiscal = t.IdNotaFiscal,
                    NumeroNota = nf != null ? (long?)nf.NumeroNota : null,
                    ClienteExiste = c != null,
                    Nome = c != null ? c.Nome : null, Cpf = c != null ? c.Cpf : null, Cnpj = c != null ? c.Cnpj : null,
                    Endereco = c != null ? c.Endereco : null, NumeroEndereco = c != null ? c.Numero : 0,
                    Bairro = c != null ? c.Bairro : null, Cep = c != null ? c.Cep : null, IdMunicipio = c != null ? c.IdMunicipio : 0,
                    EnderecoCob = c != null ? c.EnderecoCobranca : null, NumeroCob = c != null ? c.NumeroCobranca : null,
                    BairroCob = c != null ? c.BairroCobranca : null, CepCob = c != null ? c.CepCobranca : null,
                    IdMunicipioCob = c != null ? c.IdMunicipioCobranca : null
                }).ToListAsync(ct);

        public async Task<Dictionary<int, (string Nome, string Uf)>> GetMunicipiosAsync(IEnumerable<int> ids, CancellationToken ct)
        {
            var lista = ids.Distinct().ToList();
            var rows = await _db.Municipios.AsNoTracking().Where(m => lista.Contains(m.IdMunicipio))
                .Select(m => new { m.IdMunicipio, m.Nome, m.Uf }).ToListAsync(ct);
            return rows.ToDictionary(m => m.IdMunicipio, m => (m.Nome, m.Uf));
        }

        public virtual Task<List<ParcelaReceber>> GetParcelasTrackedAsync(IReadOnlyCollection<int> ids, CancellationToken ct)
            => _db.ParcelaRecebers.Where(p => ids.Contains(p.IdParcelaReceber)).ToListAsync(ct);

        public Task<List<ParcelaReceber>> GetParcelasVigentesDaRemessaAsync(int idRemessa, CancellationToken ct)
            => _db.ParcelaRecebers.Where(p => p.IdRemessaVigente == idRemessa).ToListAsync(ct);

        public async Task LockTitulosDasParcelasAsync(IReadOnlyCollection<int> idsParcela, CancellationToken ct)
        {
            if (!_db.Database.IsRelational()) return;
            var titulos = await _db.ParcelaRecebers.AsNoTracking()
                .Where(p => idsParcela.Contains(p.IdParcelaReceber)).Select(p => p.IdTituloReceber).Distinct().ToListAsync(ct);
            foreach (var id in titulos.OrderBy(i => i))
                await _db.Database.ExecuteSqlInterpolatedAsync(
                    $"SELECT 1 FROM TituloReceber WITH (UPDLOCK, ROWLOCK) WHERE IdTituloReceber = {id}", ct);
        }

        public Task<bool> ExisteRetornoItemDasParcelasAsync(IReadOnlyCollection<int> idsParcela, CancellationToken ct)
            => _db.RetornoItems.AsNoTracking().AnyAsync(i => i.IdParcelaReceber != null && idsParcela.Contains(i.IdParcelaReceber.Value), ct);

        public Task<Remessa?> GetRemessaAsync(int id, CancellationToken ct)
            => _db.Remessas.FirstOrDefaultAsync(r => r.IdRemessa == id, ct);

        public async Task AddRemessaAsync(Remessa remessa, CancellationToken ct)
            => await _db.Remessas.AddAsync(remessa, ct);

        public void ResetTracking() => _db.ChangeTracker.Clear();

        public virtual async Task ExecuteInTransactionAsync(Func<Task> action, CancellationToken ct)
        {
            if (!_db.Database.IsRelational())
            {
                await action();
                return;
            }
            var strategy = _db.Database.CreateExecutionStrategy();
            await strategy.ExecuteAsync(async () =>
            {
                await using var tx = await _db.Database.BeginTransactionAsync(ct);
                await action();
                await tx.CommitAsync(ct);
            });
        }

        public async Task SaveAsync(CancellationToken ct)
        {
            try
            {
                await _db.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new ConflictException("Registro alterado por outro usuário, recarregue.");
            }
            catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException sql
                                               && (sql.Number == 2601 || sql.Number == 2627))
            {
                throw new ConflictException("Remessa duplicada (sequencial já utilizado nesta conta ou parcela repetida).");
            }
        }
    }
}
