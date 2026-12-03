using GrupoTecnofix_Api.Models;

namespace GrupoTecnofix_Api.BLL.Cobranca
{
    [Flags]
    public enum ProvedorCapacidades
    {
        Nenhuma = 0,
        RemessaArquivo = 1,
        RetornoArquivo = 2,
        RegistroOnline = 4
    }

    public enum TipoOcorrencia { Liquidado, EntradaConfirmada, Rejeitado, Baixado, Protestado, Outra }

    /// <summary>Contexto da geração: conta + dados da empresa (cedente) + sequencial do arquivo.</summary>
    public class ContextoRemessa
    {
        public ContaBancarium Conta { get; init; } = null!;
        public string RazaoSocial { get; init; } = "";
        public string Cnpj { get; init; } = "";
        public int Sequencial { get; init; }
        public DateTime GeradoEm { get; init; }
    }

    /// <summary>Dados do sacado impressos no detalhe (legado: cobrança do cliente + município).</summary>
    public record SacadoRemessa(string Nome, string? Cpf, string? Cnpj, string Endereco, string Bairro, string Cep, string Cidade, string Uf);

    /// <param name="Emissao">Emissão da NF (legado imprime pos. 151-156).</param>
    public record ParcelaParaRemessa(int IdParcelaReceber, long NumeroNota, int NumeroParcela, char Desdobramento, DateOnly Emissao,
        DateOnly Vencimento, decimal Valor, SacadoRemessa Sacado, string? NossoNumeroPreDefinido);

    public record RemessaItemInfo(int IdParcelaReceber, string NossoNumero, string Ocorrencia);
    public record ArquivoRemessa(string NomeArquivo, byte[] Conteudo, IReadOnlyList<RemessaItemInfo> Itens);

    public record OcorrenciaRetorno(string NossoNumero, TipoOcorrencia Tipo, decimal ValorPago, decimal Juros, decimal Desconto, DateOnly? DataPagamento, string? Erro,
        string? CodigoOcorrencia = null, DateOnly? DataOcorrencia = null, int Linha = 0,
        string? SeuNumero = null, decimal? ValorTitulo = null, DateOnly? Vencimento = null);
    public record ResultadoRetorno(IReadOnlyList<OcorrenciaRetorno> Ocorrencias);

    public interface IProvedorCobranca
    {
        string Codigo { get; }
        ProvedorCapacidades Capacidades { get; }
        ArquivoRemessa GerarRemessa(ContextoRemessa ctx, IReadOnlyList<ParcelaParaRemessa> parcelas);
        ResultadoRetorno LerRetorno(ContaBancarium conta, Stream arquivo);
    }
}
