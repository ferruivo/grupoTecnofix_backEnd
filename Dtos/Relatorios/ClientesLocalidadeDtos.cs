namespace GrupoTecnofix_Api.Dtos.Relatorios
{
    /// <summary>Clientes por localidade (legado URelClientesLocalidade): Uf e/ou IdMunicipio (cidade); IdVendedor = vendedor interno.</summary>
    public class ClientesLocalidadeFiltroDto
    {
        public string? Uf { get; set; }
        public int? IdMunicipio { get; set; }
        public int? IdVendedor { get; set; }
    }

    public class ClientesLocalidadeItemDto
    {
        public int IdCliente { get; set; }
        public string Nome { get; set; } = "";
        public string Fantasia { get; set; } = "";
        public string Documento { get; set; } = "";
        public string Contato { get; set; } = "";
        public string Email { get; set; } = "";
        public string Endereco { get; set; } = "";
        public string Bairro { get; set; } = "";
        public string Cep { get; set; } = "";
        public int IdMunicipio { get; set; }
        public string Cidade { get; set; } = "";
        public string Uf { get; set; } = "";
        public string Vendedor { get; set; } = "";
    }

    public class ClientesLocalidadeResumoDto
    {
        public string Uf { get; set; } = "";
        public int IdMunicipio { get; set; }
        public string Cidade { get; set; } = "";
        public int QtdClientes { get; set; }
    }

    public class ClientesLocalidadeTotaisDto
    {
        public int QtdClientes { get; set; }
        public int QtdCidades { get; set; }
        public int QtdUfs { get; set; }
    }

    public class ClientesLocalidadeDto
    {
        public ClientesLocalidadeTotaisDto Totais { get; set; } = new();
        public List<ClientesLocalidadeResumoDto> Resumo { get; set; } = new();
        public List<ClientesLocalidadeItemDto> Itens { get; set; } = new();
    }
}
