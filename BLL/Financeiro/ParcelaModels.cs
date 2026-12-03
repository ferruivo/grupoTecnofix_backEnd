namespace GrupoTecnofix_Api.BLL.Financeiro;

/// <summary>Venc: 6 posições (prazo em dias ou dia do mês). DiaSemanaPagamento: 1=domingo..7=sábado (Delphi).</summary>
public record ParcelaInput(
    decimal Total,
    DateOnly Emissao,
    string?[] Venc,
    bool VencimentoPorDiaDoMes,
    int? DiaSemanaPagamento);

public record ParcelaCalculada(int Numero, char Desdobramento, decimal Valor, DateOnly Vencimento);
