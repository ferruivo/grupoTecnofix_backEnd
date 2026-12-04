namespace GrupoTecnofix_Api.Dtos.Relatorios
{
    /// <summary>
    /// Filtro do IQF. Ano/MesInicial/MesFinal (1..12) obrigatorios (padrao legado: ano corrente, jan..dez).
    /// IdFornecedor so e usado na visao individual (obrigatorio la).
    /// </summary>
    public class IqfFiltroDto
    {
        public int? Ano { get; set; }
        public int MesInicial { get; set; } = 1;
        public int MesFinal { get; set; } = 12;
        public int? IdFornecedor { get; set; }
    }

    /// <summary>Contagem bruta de lotes por fornecedor/mes/status (uso interno repositorio -> servico).</summary>
    public class IqfContagemDto
    {
        public int IdFornecedor { get; set; }
        public string Fornecedor { get; set; } = "";
        public int Mes { get; set; }
        public string Status { get; set; } = "";
        public int Total { get; set; }
    }

    /// <summary>Linha da matriz: Indices[0..11] = jan..dez (null = sem lotes no mes/fora do periodo).</summary>
    public class IqfGeralLinhaDto
    {
        public int IdFornecedor { get; set; }
        public string Fornecedor { get; set; } = "";
        public decimal?[] Indices { get; set; } = new decimal?[12];
        /// <summary>Media dos indices dos meses com lotes (mesma regra do legado).</summary>
        public decimal Media { get; set; }
        public int TotalLotes { get; set; }
    }

    /// <summary>Totalizacao por mes (posicao 0..11) e geral (Total).</summary>
    public class IqfTotaisDto
    {
        public int[] Aprovados { get; set; } = new int[12];
        public int[] Condicionais { get; set; } = new int[12];
        public int[] Reprovados { get; set; } = new int[12];
        public decimal?[] Indices { get; set; } = new decimal?[12];
        public int TotalAprovados { get; set; }
        public int TotalCondicionais { get; set; }
        public int TotalReprovados { get; set; }
        public decimal? IndiceGeral { get; set; }
    }

    public class IqfGeralDto
    {
        public int Ano { get; set; }
        public int MesInicial { get; set; }
        public int MesFinal { get; set; }
        public List<IqfGeralLinhaDto> Linhas { get; set; } = new();
        public IqfTotaisDto Totais { get; set; } = new();
    }

    public class IqfIndividualMesDto
    {
        public int Mes { get; set; }
        public string Rotulo { get; set; } = "";   // "Jan"
        public int Aprovado { get; set; }
        public int Condicional { get; set; }
        public int Reprovado { get; set; }
        public int Total { get; set; }
        /// <summary>null quando o mes nao teve lotes.</summary>
        public decimal? Indice { get; set; }
    }

    public class IqfIndividualDto
    {
        public int Ano { get; set; }
        public int MesInicial { get; set; }
        public int MesFinal { get; set; }
        public int IdFornecedor { get; set; }
        public string Fornecedor { get; set; } = "";
        public List<IqfIndividualMesDto> Meses { get; set; } = new();
        public int TotalAprovados { get; set; }
        public int TotalCondicionais { get; set; }
        public int TotalReprovados { get; set; }
        public int TotalLotes { get; set; }
        public decimal? IndiceGeral { get; set; }
        public decimal? Media { get; set; }
    }
}
