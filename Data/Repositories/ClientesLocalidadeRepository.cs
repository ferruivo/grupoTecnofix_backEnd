using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Data.Repositories
{
    public class ClientesLocalidadeRepository : IClientesLocalidadeRepository
    {
        private readonly AppDbContext _db;

        public ClientesLocalidadeRepository(AppDbContext db) => _db = db;

        public async Task<List<ClientesLocalidadeItemDto>> GetClientesAsync(ClientesLocalidadeFiltroDto f, CancellationToken ct)
        {
            var clientes = _db.Clientes.AsNoTracking().AsQueryable();
            if (f.IdVendedor.HasValue) clientes = clientes.Where(c => c.IdVendedorinterno == f.IdVendedor.Value);
            if (f.IdMunicipio.HasValue) clientes = clientes.Where(c => c.IdMunicipio == f.IdMunicipio.Value);
            var municipios = _db.Municipios.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(f.Uf))
            {
                var uf = f.Uf.Trim().ToUpper();
                municipios = municipios.Where(m => m.Uf == uf);
            }

            return await (from c in clientes
                          join m in municipios on c.IdMunicipio equals m.IdMunicipio
                          join v in _db.Vendedores.AsNoTracking() on c.IdVendedorinterno equals v.IdVendedor into vj
                          from v in vj.DefaultIfEmpty()
                          join u in _db.Usuarios.AsNoTracking() on (v == null ? 0 : v.IdUsuario) equals u.IdUsuario into uj
                          from u in uj.DefaultIfEmpty()
                          orderby m.Uf, m.Nome, c.Nome
                          select new ClientesLocalidadeItemDto
                          {
                              IdCliente = c.IdCliente,
                              Nome = c.Nome,
                              Fantasia = c.Fantasia,
                              Documento = c.Cnpj ?? c.Cpf ?? "",
                              Contato = c.Contato,
                              Email = c.Email,
                              Endereco = c.Endereco,
                              Bairro = c.Bairro,
                              Cep = c.Cep,
                              IdMunicipio = m.IdMunicipio,
                              Cidade = m.Nome,
                              Uf = m.Uf,
                              Vendedor = u == null ? "" : (u.NomeExibicao ?? u.NomeCompleto)
                          }).ToListAsync(ct);
        }
    }
}
