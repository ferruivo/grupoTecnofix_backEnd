namespace GrupoTecnofix_Api.Dtos.Relatorios
{
    /// <summary>Filtro: idNotaFiscal OU numeroNota (+ serie opcional; sem serie pega a NF mais recente com o numero).</summary>
    public class CertificadoQualidadeFiltroDto
    {
        public long? IdNotaFiscal { get; set; }
        public long? NumeroNota { get; set; }
        public int? Serie { get; set; }
    }

    public class CertificadoEmpresaDto
    {
        public string RazaoSocial { get; set; } = "";
        public string? Cnpj { get; set; }
        public string? InscricaoEstadual { get; set; }
        public string? Endereco { get; set; }
        public string? Cep { get; set; }
        public string? Telefone { get; set; }
    }

    public class CertificadoClienteDto
    {
        public int? IdCliente { get; set; }
        public string Nome { get; set; } = "";
        public string? CpfCnpj { get; set; }
    }

    public class CertificadoNotaDto
    {
        public long IdNotaFiscal { get; set; }
        public long NumeroNota { get; set; }
        public int Serie { get; set; }
        public DateOnly DataEmissao { get; set; }
        public string Status { get; set; } = "";
    }

    /// <summary>Linha especificacao x resultado. Conforme: true/false, ou null quando nao ha resultado medido.</summary>
    public class CertificadoEspecificacaoDto
    {
        public int IdEspecificacao { get; set; }
        public string Descricao { get; set; } = "";
        public decimal? EspecMinimo { get; set; }
        public decimal? EspecMaximo { get; set; }
        public decimal? EspecAproximado { get; set; }
        public decimal? MedidoMinimo { get; set; }
        public decimal? MedidoMaximo { get; set; }
        public decimal? MedidoAproximado { get; set; }
        /// <summary>Texto "min / max" (legado: concat(min,' / ',max)); aproximado quando for o unico valor.</summary>
        public string Verificado { get; set; } = "";
        public string? Observacao { get; set; }
        public bool? Conforme { get; set; }
        public bool SemResultado { get; set; }
    }

    /// <summary>Um certificado = item da NF x lote consumido, com as especificacoes inspecionadas do lote.</summary>
    public class CertificadoLoteDto
    {
        public int ItemNota { get; set; }
        public int IdProduto { get; set; }
        public string? CodigoProduto { get; set; }
        public string? DescricaoProduto { get; set; }
        public string? PedidoCliente { get; set; }
        public decimal Quantidade { get; set; }
        public string? Unidade { get; set; }
        public int IdLote { get; set; }
        public string? Fornecedor { get; set; }
        public DateOnly? DataEntradaLote { get; set; }
        /// <summary>Arquivo de certificado do fornecedor (Lote.Certificado), se houver.</summary>
        public string? CertificadoFornecedor { get; set; }
        public DateTime? DataInspecao { get; set; }
        public string? Observacao { get; set; }
        /// <summary>APROVADO (todas conformes), REPROVADO (alguma fora) ou PENDENTE (alguma sem resultado e nenhuma fora).</summary>
        public string Laudo { get; set; } = "";
        public List<CertificadoEspecificacaoDto> Especificacoes { get; set; } = new();
    }

    /// <summary>Item da NF que nao gera certificado (sem lote consumido, ou lote sem inspecao).</summary>
    public class CertificadoSemCertificadoDto
    {
        public int ItemNota { get; set; }
        public string? CodigoProduto { get; set; }
        public string? DescricaoProduto { get; set; }
        public int? IdLote { get; set; }
        public string Motivo { get; set; } = "";
    }

    public class CertificadoQualidadeDto
    {
        public CertificadoNotaDto Nota { get; set; } = new();
        public CertificadoEmpresaDto Empresa { get; set; } = new();
        public CertificadoClienteDto Cliente { get; set; } = new();
        public List<CertificadoLoteDto> Certificados { get; set; } = new();
        public List<CertificadoSemCertificadoDto> SemCertificado { get; set; } = new();
    }

    // ----- uso interno repositorio -> servico -----
    public class CertificadoBrutoDto
    {
        public CertificadoNotaDto Nota { get; set; } = new();
        public CertificadoEmpresaDto Empresa { get; set; } = new();
        public CertificadoClienteDto Cliente { get; set; } = new();
        public List<CertificadoBrutoItemDto> Itens { get; set; } = new();
    }

    public class CertificadoBrutoItemDto
    {
        public int ItemNota { get; set; }
        public int IdProduto { get; set; }
        public string? CodigoProduto { get; set; }
        public string? DescricaoProduto { get; set; }
        public string? PedidoCliente { get; set; }
        public string? Unidade { get; set; }
        public decimal QuantidadeItem { get; set; }
        /// <summary>Lotes consumidos (vazio = item sem rastro de lote).</summary>
        public List<CertificadoBrutoLoteDto> Lotes { get; set; } = new();
    }

    public class CertificadoBrutoLoteDto
    {
        public int IdLote { get; set; }
        public decimal Quantidade { get; set; }
        public string? Fornecedor { get; set; }
        public DateOnly? DataEntrada { get; set; }
        public string? Certificado { get; set; }
        public List<CertificadoBrutoInspecaoDto> Inspecoes { get; set; } = new();
    }

    public class CertificadoBrutoInspecaoDto
    {
        public int IdEspecificacao { get; set; }
        public string Descricao { get; set; } = "";
        public string? EspecMinimo { get; set; }
        public string? EspecMaximo { get; set; }
        public string? EspecAproximado { get; set; }
        public string? Minimo { get; set; }
        public string? Maximo { get; set; }
        public string? Aproximado { get; set; }
        public string? Observacao { get; set; }
        public DateTime? DataCadastro { get; set; }
        /// <summary>false = especificacao do produto sem linha de inspecao no lote.</summary>
        public bool Inspecionada { get; set; }
    }
}
