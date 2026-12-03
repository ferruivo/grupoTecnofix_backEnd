namespace GrupoTecnofix_Api.Dtos.Financeiro
{
    public class FluxoFiltro
    {
        public DateOnly De { get; set; }
        public DateOnly Ate { get; set; }
        public int? IdEmpresa { get; set; }
        public int? IdContaBancaria { get; set; }
        public bool IncluirForaDoFluxo { get; set; } = false;
    }

    /// <summary>Soma de Saldo e quantidade de parcelas abertas de um lado (receber ou pagar) em uma data efetiva.</summary>
    public class FluxoDiaAgregado
    {
        public DateOnly Data { get; set; }
        public decimal Soma { get; set; }
        public int Qtd { get; set; }
    }

    /// <summary>Bloco "em atraso" (vencimento efetivo &lt; De), agregado no banco.</summary>
    public class FluxoAtrasoAgregado
    {
        public decimal Soma { get; set; }
        public int Qtd { get; set; }
    }

    public class FluxoAgregado
    {
        public List<FluxoDiaAgregado> DiasReceber { get; set; } = new();
        public List<FluxoDiaAgregado> DiasPagar { get; set; } = new();
        public FluxoAtrasoAgregado AtrasoReceber { get; set; } = new();
        public FluxoAtrasoAgregado AtrasoPagar { get; set; } = new();
    }

    /// <summary>Projecao interna (vencimento efetivo + saldo) das parcelas abertas.</summary>
    public class FluxoParcelaBase
    {
        public DateOnly Data { get; set; }
        public decimal Saldo { get; set; }
    }

    public class FluxoTotalDto
    {
        public decimal Entradas { get; set; }
        public decimal Saidas { get; set; }
        public decimal Saldo { get; set; }
        public int QtdParcelasReceber { get; set; }
        public int QtdParcelasPagar { get; set; }
    }

    public class FluxoDiaDto
    {
        public DateOnly Data { get; set; }
        public decimal Entradas { get; set; }
        public decimal Saidas { get; set; }
        public decimal SaldoDia { get; set; }
        public decimal SaldoAcumulado { get; set; }
        public int QtdParcelasReceber { get; set; }
        public int QtdParcelasPagar { get; set; }
    }

    public class FluxoDto
    {
        public DateOnly De { get; set; }
        public DateOnly Ate { get; set; }
        /// <summary>Sempre 0: nao existe tabela de saldo bancario; o acumulado parte de zero em De.</summary>
        public decimal SaldoInicial { get; set; }
        public FluxoTotalDto EmAtraso { get; set; } = new();
        public List<FluxoDiaDto> Dias { get; set; } = new();
        public FluxoTotalDto Totais { get; set; } = new();
    }

    public class FluxoExcelDto
    {
        public string Data { get; set; } = "";
        public decimal Entradas { get; set; }
        public decimal Saidas { get; set; }
        public decimal SaldoDia { get; set; }
        public decimal SaldoAcumulado { get; set; }
        public int ParcelasReceber { get; set; }
        public int ParcelasPagar { get; set; }
        /// <summary>Saldo acumulado somando o saldo "Em atraso" (a coluna SaldoAcumulado o exclui).</summary>
        public decimal SaldoAcumuladoComAtraso { get; set; }
    }
}
