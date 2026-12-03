namespace GrupoTecnofix_Api.Dtos.Financeiro
{
    public class ResumoTitulosFiltro
    {
        public DateOnly? De { get; set; }
        public DateOnly? Ate { get; set; }
        /// <summary>Cliente (receber) ou fornecedor (pagar).</summary>
        public int? IdParceiro { get; set; }
        public int? IdEmpresa { get; set; }
        public string? Status { get; set; }
        public bool SomenteEmAberto { get; set; }
    }

    public class ResumoTituloLinhaDto
    {
        public int IdTitulo { get; set; }
        public int NumeroParcela { get; set; }
        public string? Documento { get; set; }
        public string Parceiro { get; set; } = "";
        public DateOnly Vencimento { get; set; }
        public decimal ValorOriginal { get; set; }
        public decimal Saldo { get; set; }
        public string Status { get; set; } = "";
        public bool Vencido { get; set; }
        /// <summary>Somente receber: vencimento original (legado: vencimento_inicial), base do calculo de dias de atraso.</summary>
        public DateOnly VencimentoInicial { get; set; }
        /// <summary>Somente receber: data do pagamento da parcela PAGA (ultima baixa nao estornada).</summary>
        public DateOnly? DataPagamento { get; set; }
        public int DiasAtraso { get; set; }
        /// <summary>Somente receber (legado): EM_DIA, ATRASO ou ABERTO; vazio no pagar.</summary>
        public string ClasseLegado { get; set; } = "";
    }

    public class ResumoTitulosDto
    {
        public bool Receber { get; set; }
        public DateOnly Hoje { get; set; }
        public DateOnly? De { get; set; }
        public DateOnly? Ate { get; set; }
        public string Filtros { get; set; } = "";
        public List<ResumoTituloLinhaDto> Linhas { get; set; } = new();
        public decimal TotalOriginal { get; set; }
        public decimal TotalSaldo { get; set; }
        public decimal TotalVencido { get; set; }
        public decimal TotalAVencer { get; set; }
        /// <summary>Contagens do legado (somente receber): pagas ate 5 dias do vencimento, pagas com mais de 5 dias, em aberto.</summary>
        public int QtdPagasEmDia { get; set; }
        public int QtdPagasEmAtraso { get; set; }
        public int QtdEmAberto { get; set; }
    }

    public class ResumoTituloExcelDto
    {
        public string Documento { get; set; } = "";
        public string Parcela { get; set; } = "";
        public string Parceiro { get; set; } = "";
        public string Vencimento { get; set; } = "";
        public decimal ValorOriginal { get; set; }
        public decimal Saldo { get; set; }
        public string Status { get; set; } = "";
        public string Situacao { get; set; } = "";
        public int DiasAtraso { get; set; }
        public string ClasseLegado { get; set; } = "";
    }
}
