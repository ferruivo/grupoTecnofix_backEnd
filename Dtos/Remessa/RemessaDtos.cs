using System.ComponentModel.DataAnnotations;

namespace GrupoTecnofix_Api.Dtos.Remessa
{
    public class RemessaCreateDto
    {
        [Required] public int IdContaBancaria { get; set; }
        [Required] public List<int> IdsParcela { get; set; } = new();
    }

    public class RemessaCancelarDto
    {
        [Required, StringLength(300)] public string Motivo { get; set; } = "";
    }

    public class RemessaGeradaDto
    {
        public int IdRemessa { get; set; }
        public int Sequencial { get; set; }
        public string NomeArquivo { get; set; } = "";
        public int QuantidadeItens { get; set; }
        public decimal ValorTotal { get; set; }
        public string HashArquivo { get; set; } = "";
    }

    public class RemessaListDto
    {
        public int IdRemessa { get; set; }
        public int IdContaBancaria { get; set; }
        public string? ContaDescricao { get; set; }
        public int Sequencial { get; set; }
        public DateTime GeradaEm { get; set; }
        public string? NomeArquivo { get; set; }
        public int QuantidadeItens { get; set; }
        public decimal ValorTotal { get; set; }
        public string Status { get; set; } = "";
    }

    public class RemessaItemDto
    {
        public int IdRemessaItem { get; set; }
        public int IdParcelaReceber { get; set; }
        public string NossoNumero { get; set; } = "";
        public string OcorrenciaEnviada { get; set; } = "";
        public string? NumeroDocumento { get; set; }
        public string? Desdobramento { get; set; }
        public decimal Saldo { get; set; }
    }

    public class RemessaDetalheDto : RemessaListDto
    {
        public int IdEmpresa { get; set; }
        public int? IdUsuario { get; set; }
        public string? HashArquivo { get; set; }
        public List<RemessaItemDto> Itens { get; set; } = new();
    }

    public class RemessaArquivoDto
    {
        public string NomeArquivo { get; set; } = "";
        public byte[] Conteudo { get; set; } = Array.Empty<byte>();
    }

    public class ParcelaElegivelDto
    {
        public int IdParcelaReceber { get; set; }
        public int IdTituloReceber { get; set; }
        public string NumeroDocumento { get; set; } = "";
        public int IdCliente { get; set; }
        public string? ClienteNome { get; set; }
        public byte Numero { get; set; }
        public string Desdobramento { get; set; } = "";
        public DateOnly Vencimento { get; set; }
        public decimal Saldo { get; set; }
    }
}
