namespace GrupoTecnofix_Api.Models;

// Adicionado manualmente (nao scaffoldado) - reaplicar apos re-scaffold. Ver Scripts/SQL/20261204_nao_conformidade.sql
public partial class NaoConformidade
{
    public int IdNaoConformidade { get; set; }
    public DateTime? Prazo { get; set; }
    public string Origem { get; set; } = null!;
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
    public int? IdUsuarioCadastro { get; set; }
    public DateTime DataCadastro { get; set; }
    public int? IdUsuarioAlteracao { get; set; }
    public DateTime? DataAlteracao { get; set; }

    public virtual ICollection<NaoConformidadeAcao> Acoes { get; set; } = new List<NaoConformidadeAcao>();
}
