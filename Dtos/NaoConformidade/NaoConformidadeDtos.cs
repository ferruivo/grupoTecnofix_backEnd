namespace GrupoTecnofix_Api.Dtos.NaoConformidade
{
    public class NaoConformidadeAcaoDto
    {
        public int? IdAcao { get; set; }
        public string OQue { get; set; } = "";
        public string? Como { get; set; }
        public string? Quem { get; set; }
        public string? Quando { get; set; }
    }

    /// <summary>Campos editaveis (base de Create/Update).</summary>
    public class NaoConformidadeSaveDto
    {
        public DateTime? Prazo { get; set; }
        public string Origem { get; set; } = "";
        /// <summary>C = cliente, F = fornecedor.</summary>
        public string TipoDestinatario { get; set; } = "C";
        public int? IdDestinatario { get; set; }
        public int? IdLote { get; set; }
        public decimal? Qtd { get; set; }
        public long? Nf { get; set; }
        public string? TipoAcao { get; set; }
        public string? Classe { get; set; }
        public bool Recorrencia { get; set; }
        public string? NumOcorrenciaAnterior { get; set; }
        public string? Descricao { get; set; }
        public string? Parecer { get; set; }
        public decimal? QtdParecer { get; set; }
        public string? AutorizadoPor { get; set; }
        public DateTime? DtAutorizacao { get; set; }
        public string? Contencao { get; set; }
        public string? MaoObra { get; set; }
        public string? Maquina { get; set; }
        public string? Metodo { get; set; }
        public string? MeioAmbiente { get; set; }
        public string? Medicao { get; set; }
        public string? Materiais { get; set; }
        public string? AnaliseEficacia { get; set; }
        public DateTime? DataVerificacaoEficacia { get; set; }
        public string Status { get; set; } = "ABERTA";
        public string? SetorPreenchimento { get; set; }
        public List<NaoConformidadeAcaoDto> Acoes { get; set; } = new();
    }

    public class NaoConformidadeCreateDto : NaoConformidadeSaveDto { }
    public class NaoConformidadeUpdateDto : NaoConformidadeSaveDto { }

    /// <summary>Detalhe (GET /{id}) com nomes resolvidos.</summary>
    public class NaoConformidadeDto : NaoConformidadeSaveDto
    {
        public int IdNaoConformidade { get; set; }
        public string? DestinatarioNome { get; set; }
        public string? LoteProdutoCodigo { get; set; }
        public string? LoteProdutoDescricao { get; set; }
        public DateTime DataCadastro { get; set; }
        public string? UsuarioCadastro { get; set; }
        public DateTime? DataAlteracao { get; set; }
    }

    public class NaoConformidadeListDto
    {
        public int IdNaoConformidade { get; set; }
        public DateTime? Prazo { get; set; }
        public string Origem { get; set; } = "";
        public string TipoDestinatario { get; set; } = "";
        public int? IdDestinatario { get; set; }
        public string? DestinatarioNome { get; set; }
        public int? IdLote { get; set; }
        public string? TipoAcao { get; set; }
        public string? Classe { get; set; }
        public string Status { get; set; } = "";
        public DateTime DataCadastro { get; set; }
    }

    public class NaoConformidadeExcelDto
    {
        public int Documento { get; set; }
        public string Emissao { get; set; } = "";
        public string Prazo { get; set; } = "";
        public string TipoDestinatario { get; set; } = "";
        public string Destinatario { get; set; } = "";
        public string Origem { get; set; } = "";
        public string TipoAcao { get; set; } = "";
        public string Classe { get; set; } = "";
        public string Status { get; set; } = "";
        public string Descricao { get; set; } = "";
    }

    public class NaoConformidadeFiltro
    {
        public DateTime? DataIni { get; set; }
        public DateTime? DataFim { get; set; }
        /// <summary>C ou F.</summary>
        public string? TipoDestinatario { get; set; }
        public int? IdDestinatario { get; set; }
        public string? Origem { get; set; }
        public string? Status { get; set; }
        public int? IdLote { get; set; }
        /// <summary>Numero do documento ou trecho da descricao.</summary>
        public string? Search { get; set; }
    }
}
