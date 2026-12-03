using GrupoTecnofix_Api.Utils;

namespace GrupoTecnofix_Api.BLL.Cobranca
{
    public class ProvedorCobrancaFactory
    {
        private readonly Dictionary<string, IProvedorCobranca> _provedores;

        public ProvedorCobrancaFactory(IEnumerable<IProvedorCobranca> provedores)
            => _provedores = provedores.ToDictionary(p => p.Codigo, StringComparer.Ordinal);

        public IProvedorCobranca Obter(string codigo)
            => !string.IsNullOrWhiteSpace(codigo) && _provedores.TryGetValue(codigo, out var p)
                ? p
                : throw new BadRequestException($"Provedor de cobrança desconhecido: {codigo}.");
    }

    /// <summary>
    /// Nosso número de 7 dígitos.
    /// NF_PARCELA (igual ao legado, URemessaBanco.pas ~240-242): FormatFloat('000000', NF) + IntToStr(Ord(desdobramento)-64),
    /// ou seja NF com 6 dígitos (zeros à esquerda) + dígito da parcela (A=1..F=6; 1..9 aceitos).
    /// NF acima de 6 dígitos nunca é truncada: ConflictException.
    /// SEQUENCIAL: a sequência com zeros à esquerda na mesma largura (7).
    /// </summary>
    public static class NossoNumeroBuilder
    {
        public const int Largura = 7;

        public static string Montar(string estrategia, long numeroNf, int numeroParcela, long? sequencial)
        {
            switch (estrategia)
            {
                case "NF_PARCELA":
                    if (numeroNf < 1 || numeroNf > 999_999)
                        throw new ConflictException($"Número da NF {numeroNf} não cabe no nosso número (máx. 6 dígitos).");
                    if (numeroParcela < 1 || numeroParcela > 9)
                        throw new ConflictException($"Número da parcela {numeroParcela} inválido para o nosso número (1..9).");
                    return numeroNf.ToString("D6") + numeroParcela.ToString();
                case "SEQUENCIAL":
                    if (sequencial is null || sequencial < 1)
                        throw new BadRequestException("Sequência obrigatória para a estratégia SEQUENCIAL.");
                    if (sequencial > 9_999_999)
                        throw new ConflictException("Sequência excede a largura do nosso número (7 dígitos).");
                    return sequencial.Value.ToString("D7");
                default:
                    throw new BadRequestException($"Estratégia de nosso número desconhecida: {estrategia}.");
            }
        }
    }
}
