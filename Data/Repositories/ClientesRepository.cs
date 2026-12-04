using DocumentFormat.OpenXml.Wordprocessing;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.Cliente;
using GrupoTecnofix_Api.Dtos.Municipios;
using GrupoTecnofix_Api.Dtos.TipoDocumento;
using GrupoTecnofix_Api.Dtos.Transportadoras;
using GrupoTecnofix_Api.Dtos.Usuario;
using GrupoTecnofix_Api.Dtos.Vendedor;
using GrupoTecnofix_Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    public class ClientesRepository : IClientesRepository
    {
        private readonly AppDbContext _db;

        public ClientesRepository(AppDbContext db)
        {
            _db = db;
        }

        public async Task<PagedResult<ClienteListDto>> GetListPagedAsync(int page, int pageSize, string? search, CancellationToken ct)
        {
            var query = _db.Clientes.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(c =>
                    c.Fantasia.Contains(s) ||
                    c.Contato.Contains(s) ||
                    c.Nome.Contains(s) ||
                    c.Cpf.Contains(s) ||
                    c.Cnpj.Contains(s));
            }

            var total = await query.CountAsync(ct);

            var items = await query
                .OrderBy(c => c.Fantasia)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(c => new ClienteListDto
                {
                    IdCliente = c.IdCliente,
                    Fantasia = c.Fantasia,
                    Nome = c.Nome,
                    Contato = c.Contato,
                    Cnpj = c.Cnpj,
                    Cpf = c.Cpf,
                    Segmento = c.Segmento,

                    Municipio = (
                        from m in _db.Municipios
                        where m.IdMunicipio == c.IdMunicipio
                        select new MunicipioDto
                        {
                            Nome = m.Nome,
                            UF = m.Uf
                        }
                    ).First()
                })
                .ToListAsync(ct);

            return new PagedResult<ClienteListDto>
            {
                Page = page,
                PageSize = pageSize,
                TotalItems = total,
                Items = items
            };
        }

        public async Task<List<ClienteExcelDto>> GetListExcelAsync(string? search, CancellationToken ct)
        {
            var query = _db.Clientes.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(c =>
                    c.Fantasia.Contains(s) ||
                    c.Contato.Contains(s) ||
                    c.Nome.Contains(s) ||
                    c.Cpf.Contains(s) ||
                    c.Cnpj.Contains(s));
            }

            var total = await query.CountAsync(ct);

            var items = await (from c in query
                                join o in _db.OrigensCadastros on c.IdOrigem equals o.IdOrigem into oj
                                from o in oj.DefaultIfEmpty()
                                join m in _db.Municipios on c.IdMunicipio equals m.IdMunicipio
                                orderby c.Fantasia
                                select new ClienteExcelDto
                                {
                                    Nome = c.Nome,
                                    Fantasia = c.Fantasia,
                                    Contato = c.Contato,
                                    Cnpj = c.Cnpj,
                                    Cpf = c.Cpf,

                                    OrigemCadastro = o != null ? o.Descricao : null,
                                    Segmento = c.Segmento,

                                    Municipio = m.Nome,
                                    UF = m.Uf
                                }).ToListAsync(ct);
            return items;
        }

        public async Task<Cliente?> GetByIdAsync(int id, CancellationToken ct)
        {
            try
            {
                return await _db.Clientes.FirstOrDefaultAsync(x => x.IdCliente == id, CancellationToken.None);
            }
            catch (Exception ex)
            {
                throw;
            }
        }

        public async Task<ClienteDto?> GetClienteDtoByIdAsync(int id, CancellationToken ct)
        {

            return await _db.Clientes
            .AsNoTracking()
            .Where(c => c.IdCliente == id)
            .Select(c => new ClienteDto
            {
                IdCliente = c.IdCliente,
                IdTipodocumento = c.IdTipodocumento,
                Cpf = c.Cpf,
                Cnpj = c.Cnpj,
                InscricaoEstadual = c.InscricaoEstadual,

                Nome = c.Nome,
                Fantasia = c.Fantasia,
                Contato = c.Contato,
                Email = c.Email,

                Cep = c.Cep,
                Endereco = c.Endereco,
                Bairro = c.Bairro,
                Numero = c.Numero,
                Complemento = c.Complemento,
                IdMunicipio = c.IdMunicipio,

                CepCobranca = c.CepCobranca,
                EnderecoCobranca = c.EnderecoCobranca,
                BairroCobranca = c.BairroCobranca,
                NumeroCobranca = c.NumeroCobranca,
                ComplementoCobranca = c.ComplementoCobranca,
                IdMunicipioCobranca = c.IdMunicipioCobranca,

                IdVendedorinterno = c.IdVendedorinterno,
                IdVendedorexterno = c.IdVendedorexterno,
                IdTransportadora = c.IdTransportadora,
                IdOrigem = c.IdOrigem,
                Segmento = c.Segmento,
                IpiBc = c.IpiBc,
                Suframa = c.Suframa,
                Observacao = c.Observacao,
                ObservacaoNotaFiscal = c.ObservacaoNotaFiscal,
                ObservacaoOrdemExpedicao = c.ObservacaoOrdemExpedicao,
                IdPagamento = c.IdPagamento,

                // =========================
                // Subquery: Municipio
                // =========================
                Municipio = _db.Municipios
                    .Where(m => m.IdMunicipio == c.IdMunicipio)
                    .Select(m => new MunicipioDto
                    {
                        IdMunicipio = m.IdMunicipio,
                        Nome = m.Nome,
                        UF = m.Uf
                    })
                    .FirstOrDefault(),

                // =========================
                // Subquery: Tipo Documento (obrigatório)
                // =========================
                TipoDocumento = _db.Tipodocumentos
                    .Where(t => t.IdTipodocumento == c.IdTipodocumento)
                    .Select(t => new TipoDocumentoDto
                    {
                        IdTipoDocumento = t.IdTipodocumento,
                        Descricao = t.Descricao
                    })
                    .First(),

                // =========================
                // Subquery: Origem (obrigatório)
                // =========================
                OrigemCadastro = _db.OrigensCadastros
                    .Where(t => t.IdOrigem == c.IdOrigem)
                    .Select(t => new OrigemCadastroDto
                    {
                        IdOrigem = t.IdOrigem,
                        Descricao = t.Descricao
                    })
                    .First(),

                // =========================
                // Subquery: Vendedor Interno + Usuario
                // =========================
                VendedorInterno = _db.Vendedores
                    .Where(v => v.IdVendedor == c.IdVendedorinterno)
                    .Select(v => new VendedorDto
                    {
                        IdVendedor = v.IdVendedor,
                        IdUsuario = v.IdUsuario,
                        Interno = v.Interno,
                        Externo = v.Externo,
                        Observacao = v.Observacao ?? "",

                        Usuario = _db.Usuarios
                            .Where(u => u.IdUsuario == v.IdUsuario)
                            .Select(u => new UsuarioDto
                            {
                                IdUsuario = u.IdUsuario,
                                NomeCompleto = u.NomeCompleto,
                                NomeExibicao = u.NomeExibicao,
                                Login = u.Login,
                                Email = u.Email,
                                Ativo = u.Ativo
                            })
                            .FirstOrDefault()!
                    })
                    .FirstOrDefault(),

                // =========================
                // Subquery: Vendedor Externo + Usuario
                // =========================
                VendedorExterno = _db.Vendedores
                    .Where(v => v.IdVendedor == c.IdVendedorexterno)
                    .Select(v => new VendedorDto
                    {
                        IdVendedor = v.IdVendedor,
                        IdUsuario = v.IdUsuario,
                        Interno = v.Interno,
                        Externo = v.Externo,
                        Observacao = v.Observacao ?? "",

                        Usuario = _db.Usuarios
                            .Where(u => u.IdUsuario == v.IdUsuario)
                            .Select(u => new UsuarioDto
                            {
                                IdUsuario = u.IdUsuario,
                                NomeCompleto = u.NomeCompleto,
                                NomeExibicao = u.NomeExibicao,
                                Login = u.Login,
                                Email = u.Email,
                                Ativo = u.Ativo
                            })
                            .FirstOrDefault()!
                    })
                    .FirstOrDefault()
            })
            .FirstOrDefaultAsync(CancellationToken.None);
        }

        public Task AddAsync(Cliente entity, CancellationToken ct)
        {
            return _db.Clientes.AddAsync(entity).AsTask();
        }

        public async Task SaveAsync(CancellationToken ct)
        {
            try
            {
                await _db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException sql
                                               && (sql.Number == 2601 || sql.Number == 2627))
            {
                var msg = sql.Message;
                if (msg.Contains("CNPJ", StringComparison.OrdinalIgnoreCase))
                    throw new GrupoTecnofix_Api.Utils.ConflictException("Já existe um cliente cadastrado com este CNPJ.");
                if (msg.Contains("CPF", StringComparison.OrdinalIgnoreCase))
                    throw new GrupoTecnofix_Api.Utils.ConflictException("Já existe um cliente cadastrado com este CPF.");
                throw new GrupoTecnofix_Api.Utils.ConflictException("Já existe um cliente cadastrado com estes dados.");
            }
        }

        public Task<bool> ExisteCnpjAsync(string cnpj, int? excludeId, CancellationToken ct)
        {
            return _db.Clientes.AsNoTracking()
                .AnyAsync(c => c.Cnpj == cnpj && (excludeId == null || c.IdCliente != excludeId), ct);
        }

        public Task<bool> ExisteCondicaoPagamentoAsync(int idCondicaoPagamento, CancellationToken ct)
        {
            return _db.Condicoespagamentos.AsNoTracking()
                .AnyAsync(c => c.IdCondicoespagamento == idCondicaoPagamento, ct);
        }

        public Task<bool> ExisteCpfAsync(string cpf, int? excludeId, CancellationToken ct)
        {
            return _db.Clientes.AsNoTracking()
                .AnyAsync(c => c.Cpf == cpf && (excludeId == null || c.IdCliente != excludeId), ct);
        }

        public async Task<List<OrigemCadastroDto>> GetListOrigemAsync(string? search, CancellationToken ct)
        {
            var query = from t in _db.OrigensCadastros.AsNoTracking()
                        select new OrigemCadastroDto
                        {
                            IdOrigem = t.IdOrigem,
                            Descricao = t.Descricao,
                        };

            return await query.ToListAsync(ct);

        }

        public async Task<List<TipoDocumentoDto>> GetListTipoDocumentoAsync(string? search, CancellationToken ct)
        {
            var query = from t in _db.Tipodocumentos.AsNoTracking()
                        select new TipoDocumentoDto
                        {
                            IdTipoDocumento = t.IdTipodocumento,
                            Descricao = t.Descricao,
                        };

            return await query.ToListAsync(ct);

        }

        public async Task<List<ClienteFornecedor>> GetListRestricaoFornecedorAsync(int idCliente, CancellationToken ct)
        {
            var query = (from cf in _db.ClienteFornecedors.AsNoTracking()
                         where cf.IdCliente == idCliente
                         select new ClienteFornecedor
                         {
                             IdCliente = cf.IdCliente,
                             IdFornecedor = cf.IdFornecedor,
                             Tipo = cf.Tipo,
                             Obs = cf.Obs,
                             DataCadastro = cf.DataCadastro,
                             IdUsuarioCadastro = cf.IdUsuarioCadastro,
                             DataAlteracao = cf.DataAlteracao,
                             IdUsuarioAlteracao = cf.IdUsuarioAlteracao,
                             FornecedorNome = (from f in _db.Fornecedores
                                               where f.IdFornecedor == cf.IdFornecedor
                                               select f.Fantasia).FirstOrDefault() ?? ""
                         });
            return await query.ToListAsync(ct);
        }

        public Task AddAsync(ClienteFornecedor entity, CancellationToken ct)
        {
            return _db.ClienteFornecedors.AddAsync(entity).AsTask();
        }

        public async Task DeleteRestricaoFornecedorAsync(ClienteFornecedor cf, CancellationToken ct)
        {
            _db.Remove(cf);
            await _db.SaveChangesAsync(ct);
        }

        public async Task<List<ClienteListDto>> GetListAsync(string? search, CancellationToken ct)
        {
            var query = _db.Clientes.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(c =>
                    (c.Fantasia ?? "").Contains(s) ||
                    (c.Nome ?? "").Contains(s) ||
                    (c.Contato ?? "").Contains(s) ||
                    (c.Cpf ?? "").Contains(s) ||
                    (c.Cnpj ?? "").Contains(s)
                );
            }

            var items = await query
                .OrderBy(c => c.Fantasia)
                .Select(c => new ClienteListDto
                {
                    IdCliente = c.IdCliente,
                    Fantasia = c.Fantasia,
                    Nome = c.Nome,
                    Contato = c.Contato,
                    Cnpj = c.Cnpj,
                    Cpf = c.Cpf,
                    Segmento = c.Segmento,
                    Municipio = _db.Municipios.Where(m => m.IdMunicipio == c.IdMunicipio)
                        .Select(m => new GrupoTecnofix_Api.Dtos.Municipios.MunicipioDto { Nome = m.Nome, UF = m.Uf })
                        .FirstOrDefault()
                })
                .ToListAsync(ct);

            return items;
        }

        public async Task<ClienteDefaultsDto?> GetDefaultsByIdAsync(int id, CancellationToken ct)
        {
            try
            {
                var cliente = await _db.Clientes.FirstOrDefaultAsync(x => x.IdCliente == id, CancellationToken.None);
                if (cliente == null) return null;

                return new ClienteDefaultsDto
                {
                    IdVendedorInterno = cliente.IdVendedorexterno,
                    IdTransportadora = cliente.IdTransportadora,
                    IdCondicaoPagamento = cliente.IdPagamento
                };
            }
            catch (Exception ex)
            {
                throw;
            }
        }
    }
}
