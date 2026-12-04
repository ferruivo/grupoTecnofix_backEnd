using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.NaoConformidade;
using GrupoTecnofix_Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    public class NaoConformidadeRepository : INaoConformidadeRepository
    {
        private readonly AppDbContext _db;

        public NaoConformidadeRepository(AppDbContext db) => _db = db;

        private IQueryable<NaoConformidade> Filtrar(NaoConformidadeFiltro f)
        {
            var q = _db.NaoConformidades.AsNoTracking().AsQueryable();

            // periodo sobre o prazo (como no legado)
            if (f.DataIni.HasValue) q = q.Where(x => x.Prazo >= f.DataIni.Value.Date);
            if (f.DataFim.HasValue) q = q.Where(x => x.Prazo <= f.DataFim.Value.Date);

            if (!string.IsNullOrWhiteSpace(f.TipoDestinatario))
            {
                var t = f.TipoDestinatario.Trim().ToUpper();
                q = q.Where(x => x.TipoDestinatario == t);
            }
            if (f.IdDestinatario.HasValue) q = q.Where(x => x.IdDestinatario == f.IdDestinatario.Value);
            if (!string.IsNullOrWhiteSpace(f.Origem)) { var o = f.Origem.Trim(); q = q.Where(x => x.Origem == o); }
            if (!string.IsNullOrWhiteSpace(f.Status)) { var s = f.Status.Trim().ToUpper(); q = q.Where(x => x.Status == s); }
            if (f.IdLote.HasValue) q = q.Where(x => x.IdLote == f.IdLote.Value);

            if (!string.IsNullOrWhiteSpace(f.Search))
            {
                var s = f.Search.Trim();
                if (int.TryParse(s, out var doc))
                    q = q.Where(x => x.IdNaoConformidade == doc || (x.Descricao != null && x.Descricao.Contains(s)));
                else
                    q = q.Where(x => x.Descricao != null && x.Descricao.Contains(s));
            }
            return q;
        }

        private IQueryable<NaoConformidadeListDto> ProjetarLista(IQueryable<NaoConformidade> q) =>
            q.Select(x => new NaoConformidadeListDto
            {
                IdNaoConformidade = x.IdNaoConformidade,
                Prazo = x.Prazo,
                Origem = x.Origem,
                TipoDestinatario = x.TipoDestinatario,
                IdDestinatario = x.IdDestinatario,
                DestinatarioNome = x.TipoDestinatario == "C"
                    ? _db.Clientes.Where(c => c.IdCliente == x.IdDestinatario).Select(c => c.Fantasia).FirstOrDefault()
                    : _db.Fornecedores.Where(c => c.IdFornecedor == x.IdDestinatario).Select(c => c.Fantasia ?? c.Razaosocial).FirstOrDefault(),
                IdLote = x.IdLote,
                TipoAcao = x.TipoAcao,
                Classe = x.Classe,
                Status = x.Status,
                DataCadastro = x.DataCadastro
            });

        public async Task<PagedResult<NaoConformidadeListDto>> GetListPagedAsync(int page, int pageSize, NaoConformidadeFiltro filtro, CancellationToken ct)
        {
            var q = Filtrar(filtro);
            var total = await q.CountAsync(ct);

            var items = await ProjetarLista(q.OrderByDescending(x => x.IdNaoConformidade)
                    .Skip((page - 1) * pageSize).Take(pageSize))
                .ToListAsync(ct);

            return new PagedResult<NaoConformidadeListDto>
            {
                Page = page,
                PageSize = pageSize,
                TotalItems = total,
                Items = items
            };
        }

        public async Task<List<NaoConformidadeExcelDto>> GetListExcelAsync(NaoConformidadeFiltro filtro, CancellationToken ct)
        {
            var q = Filtrar(filtro).OrderByDescending(x => x.IdNaoConformidade);
            var rows = await ProjetarLista(q).ToListAsync(ct);
            var desc = await Filtrar(filtro).Select(x => new { x.IdNaoConformidade, x.Descricao }).ToDictionaryAsync(x => x.IdNaoConformidade, x => x.Descricao, ct);

            return rows.Select(r => new NaoConformidadeExcelDto
            {
                Documento = r.IdNaoConformidade,
                Emissao = r.DataCadastro.ToString("dd/MM/yyyy"),
                Prazo = r.Prazo?.ToString("dd/MM/yyyy") ?? "",
                TipoDestinatario = r.TipoDestinatario == "C" ? "Cliente" : "Fornecedor",
                Destinatario = r.DestinatarioNome ?? "",
                Origem = r.Origem,
                TipoAcao = r.TipoAcao ?? "",
                Classe = r.Classe ?? "",
                Status = r.Status,
                Descricao = desc.TryGetValue(r.IdNaoConformidade, out var d) ? d ?? "" : ""
            }).ToList();
        }

        public async Task<NaoConformidadeDto?> GetDetalheAsync(int id, CancellationToken ct)
        {
            var nc = await _db.NaoConformidades.AsNoTracking()
                .Include(x => x.Acoes)
                .FirstOrDefaultAsync(x => x.IdNaoConformidade == id, ct);
            if (nc is null) return null;

            var dto = new NaoConformidadeDto
            {
                IdNaoConformidade = nc.IdNaoConformidade,
                Prazo = nc.Prazo,
                Origem = nc.Origem,
                TipoDestinatario = nc.TipoDestinatario,
                IdDestinatario = nc.IdDestinatario,
                IdLote = nc.IdLote,
                Qtd = nc.Qtd,
                Nf = nc.Nf,
                TipoAcao = nc.TipoAcao,
                Classe = nc.Classe,
                Recorrencia = nc.Recorrencia,
                NumOcorrenciaAnterior = nc.NumOcorrenciaAnterior,
                Descricao = nc.Descricao,
                Parecer = nc.Parecer,
                QtdParecer = nc.QtdParecer,
                AutorizadoPor = nc.AutorizadoPor,
                DtAutorizacao = nc.DtAutorizacao,
                Contencao = nc.Contencao,
                MaoObra = nc.MaoObra,
                Maquina = nc.Maquina,
                Metodo = nc.Metodo,
                MeioAmbiente = nc.MeioAmbiente,
                Medicao = nc.Medicao,
                Materiais = nc.Materiais,
                AnaliseEficacia = nc.AnaliseEficacia,
                DataVerificacaoEficacia = nc.DataVerificacaoEficacia,
                Status = nc.Status,
                SetorPreenchimento = nc.SetorPreenchimento,
                DataCadastro = nc.DataCadastro,
                DataAlteracao = nc.DataAlteracao,
                Acoes = nc.Acoes.OrderBy(a => a.IdAcao).Select(a => new NaoConformidadeAcaoDto
                {
                    IdAcao = a.IdAcao, OQue = a.OQue, Como = a.Como, Quem = a.Quem, Quando = a.Quando
                }).ToList()
            };

            if (nc.IdDestinatario.HasValue)
            {
                dto.DestinatarioNome = nc.TipoDestinatario == "C"
                    ? await _db.Clientes.AsNoTracking().Where(c => c.IdCliente == nc.IdDestinatario).Select(c => c.Fantasia).FirstOrDefaultAsync(ct)
                    : await _db.Fornecedores.AsNoTracking().Where(c => c.IdFornecedor == nc.IdDestinatario).Select(c => c.Fantasia ?? c.Razaosocial).FirstOrDefaultAsync(ct);
            }

            if (nc.IdLote.HasValue)
            {
                var prod = await (from l in _db.Lotes.AsNoTracking()
                                  join p in _db.Produtos.AsNoTracking() on l.IdProduto equals p.IdProduto
                                  where l.IdLote == nc.IdLote
                                  select new { p.Codigo, p.Descricao }).FirstOrDefaultAsync(ct);
                dto.LoteProdutoCodigo = prod?.Codigo;
                dto.LoteProdutoDescricao = prod?.Descricao;
            }

            if (nc.IdUsuarioCadastro.HasValue)
                dto.UsuarioCadastro = await _db.Usuarios.AsNoTracking()
                    .Where(u => u.IdUsuario == nc.IdUsuarioCadastro).Select(u => u.NomeCompleto).FirstOrDefaultAsync(ct);

            return dto;
        }

        public Task<NaoConformidade?> GetByIdAsync(int id, CancellationToken ct)
            => _db.NaoConformidades.Include(x => x.Acoes).FirstOrDefaultAsync(x => x.IdNaoConformidade == id, ct);

        public Task<bool> LoteExisteAsync(int idLote, CancellationToken ct)
            => _db.Lotes.AsNoTracking().AnyAsync(l => l.IdLote == idLote, ct);

        public Task<bool> DestinatarioExisteAsync(string tipo, int id, CancellationToken ct)
            => tipo == "C"
                ? _db.Clientes.AsNoTracking().AnyAsync(c => c.IdCliente == id, ct)
                : _db.Fornecedores.AsNoTracking().AnyAsync(f => f.IdFornecedor == id, ct);

        public async Task AddAsync(NaoConformidade nc, CancellationToken ct) => await _db.NaoConformidades.AddAsync(nc, ct);
        public void Remove(NaoConformidade nc) => _db.NaoConformidades.Remove(nc);
        public void RemoveAcao(NaoConformidadeAcao acao) => _db.NaoConformidadeAcoes.Remove(acao);
        public Task SaveAsync(CancellationToken ct) => _db.SaveChangesAsync(ct);
    }
}
