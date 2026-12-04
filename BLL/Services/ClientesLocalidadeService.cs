using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Relatorios;
using GrupoTecnofix_Api.Utils;
using static GrupoTecnofix_Api.Utils.RelatorioExcel;

namespace GrupoTecnofix_Api.BLL.Services
{
    public class ClientesLocalidadeService : IClientesLocalidadeService
    {
        private readonly IClientesLocalidadeRepository _repo;

        public ClientesLocalidadeService(IClientesLocalidadeRepository repo) => _repo = repo;

        public async Task<ClientesLocalidadeDto> GetAsync(ClientesLocalidadeFiltroDto filtro, CancellationToken ct)
        {
            var itens = await _repo.GetClientesAsync(filtro, ct);
            var resumo = itens
                .GroupBy(i => new { i.Uf, i.IdMunicipio, i.Cidade })
                .Select(g => new ClientesLocalidadeResumoDto { Uf = g.Key.Uf, IdMunicipio = g.Key.IdMunicipio, Cidade = g.Key.Cidade, QtdClientes = g.Count() })
                .OrderBy(r => r.Uf).ThenBy(r => r.Cidade).ToList();
            return new ClientesLocalidadeDto
            {
                Itens = itens,
                Resumo = resumo,
                Totais = new ClientesLocalidadeTotaisDto
                {
                    QtdClientes = itens.Count,
                    QtdCidades = resumo.Count,
                    QtdUfs = resumo.Select(r => r.Uf).Distinct().Count()
                }
            };
        }

        public async Task<byte[]> ExportAsync(ClientesLocalidadeFiltroDto filtro, CancellationToken ct)
        {
            var r = await GetAsync(filtro, ct);
            var colunas = new List<Coluna<ClientesLocalidadeItemDto>>
            {
                Coluna<ClientesLocalidadeItemDto>.Texto("UF", x => x.Uf),
                Coluna<ClientesLocalidadeItemDto>.Texto("Cidade", x => x.Cidade),
                Coluna<ClientesLocalidadeItemDto>.Inteiro("Código", x => x.IdCliente),
                Coluna<ClientesLocalidadeItemDto>.Texto("Cliente", x => x.Nome),
                Coluna<ClientesLocalidadeItemDto>.Texto("Fantasia", x => x.Fantasia),
                Coluna<ClientesLocalidadeItemDto>.Texto("CNPJ/CPF", x => x.Documento),
                Coluna<ClientesLocalidadeItemDto>.Texto("Contato", x => x.Contato),
                Coluna<ClientesLocalidadeItemDto>.Texto("E-mail", x => x.Email),
                Coluna<ClientesLocalidadeItemDto>.Texto("Endereço", x => x.Endereco),
                Coluna<ClientesLocalidadeItemDto>.Texto("Bairro", x => x.Bairro),
                Coluna<ClientesLocalidadeItemDto>.Texto("CEP", x => x.Cep),
                Coluna<ClientesLocalidadeItemDto>.Texto("Vendedor", x => x.Vendedor)
            };
            var totais = new object?[] { "TOTAL", $"{r.Totais.QtdCidades} cidade(s)", r.Totais.QtdClientes, "", "", "", "", "", "", "", "", "" };
            return RelatorioExcel.Gerar("Clientes por Localidade", colunas, r.Itens, totais);
        }
    }
}
