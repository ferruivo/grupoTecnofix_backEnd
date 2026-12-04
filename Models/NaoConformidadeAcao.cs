namespace GrupoTecnofix_Api.Models;

// Adicionado manualmente (nao scaffoldado) - plano de acao 5W2H da NC (legado: tabela inc).
public partial class NaoConformidadeAcao
{
    public int IdAcao { get; set; }
    public int IdNaoConformidade { get; set; }
    public string OQue { get; set; } = null!;
    public string? Como { get; set; }
    public string? Quem { get; set; }
    public string? Quando { get; set; }

    public virtual NaoConformidade? NaoConformidade { get; set; }
}
