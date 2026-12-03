using System.Globalization;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;

namespace GrupoTecnofix_Api.BLL.Cobranca
{
    /// <summary>
    /// Posicoes do retorno Itau CNAB 400 (1-based). TODAS as posicoes do parser vivem aqui.
    /// ATENCAO: layout NAO VALIDADO contra arquivo real de retorno (nao havia amostra): baseado no legado
    /// (UBaixaBanco.pas RetornoItau) e no layout CNAB 400 Itau de cobranca. Validar com o primeiro arquivo real.
    /// Legado le: ocorrencia 109-110, data 111-116, documento 117-126, vencimento 147-152, desconto 241-253,
    /// valor pago 254-266, juros 267-279, data de credito 296-301 (empresa 1), erro 378-379.
    /// </summary>
    internal static class Cnab400ItauRetornoLayout
    {
        public readonly record struct Campo(int Pos, int Len)
        {
            public string De(string linha) => linha.Substring(Pos - 1, Len);
        }

        // Header (registro 0)
        public static readonly Campo HeaderTipo = new(1, 1);          // '0'
        public static readonly Campo HeaderOperacaoLiteral = new(2, 8); // '2RETORNO' (pos 2 = '2' retorno, 3-9 'RETORNO')
        public static readonly Campo HeaderBanco = new(77, 3);        // '341'
        public const string HeaderOperacaoEsperada = "2RETORNO";
        public const string CodigoBancoItau = "341";

        // Detalhe (registro 1)
        public static readonly Campo DetalheTipo = new(1, 1);         // '1'
        public static readonly Campo UsoEmpresaNossoNumero = new(38, 7); // eco do 38-44 da remessa (NF 6 + parcela 1) = nosso numero da parcela. UNICA chave (sem fallback: 63-70 vai zerado na remessa)
        public static readonly Campo SeuNumero = new(117, 10);       // documento (legado 117-126)
        public static readonly Campo Vencimento = new(147, 6);        // ddMMyy
        public static readonly Campo ValorTitulo = new(153, 13);      // centavos
        public static readonly Campo Ocorrencia = new(109, 2);
        public static readonly Campo DataOcorrencia = new(111, 6);    // ddMMyy
        public static readonly Campo Desconto = new(241, 13);         // centavos
        public static readonly Campo ValorPago = new(254, 13);        // centavos
        public static readonly Campo Juros = new(267, 13);            // centavos (juros de mora/multa)
        public static readonly Campo DataCredito = new(296, 6);       // ddMMyy
        public static readonly Campo Motivos = new(378, 8);           // ate 4 codigos de 2 posicoes

        // Trailer (registro 9)
        public static readonly Campo TrailerTipo = new(1, 1);         // '9'

        public const int TamanhoLinha = 400;
    }

    public partial class Cnab400Itau
    {
        /// <summary>Chave de configuracao (appsettings) com os ids de empresa que usam a data de credito. Default: [1] (legado).</summary>
        public const string ChaveEmpresasDataCredito = "Financeiro:EmpresasDataCredito";
        private readonly HashSet<int> _empresasDataCredito;

        public Cnab400Itau(Microsoft.Extensions.Configuration.IConfiguration? configuration = null)
        {
            _empresasDataCredito = new HashSet<int> { 1 };
            var secao = configuration?.GetSection(ChaveEmpresasDataCredito);
            if (secao is not null && secao.Exists())
            {
                var ids = secao.GetChildren().Select(c => int.TryParse(c.Value, out var v) ? v : (int?)null)
                    .Where(v => v.HasValue).Select(v => v!.Value).ToList();
                if (ids.Count > 0) _empresasDataCredito = new HashSet<int>(ids);
            }
        }

        /// <summary>
        /// Le o retorno CNAB 400 Itau. Parser NAO validado contra arquivo real (ver Cnab400ItauRetornoLayout).
        /// Arquivo estruturalmente invalido => BadRequestException. Linha de detalhe ruim => OcorrenciaRetorno com Erro (nunca lanca).
        /// </summary>
        public ResultadoRetorno LerRetorno(ContaBancarium conta, Stream arquivo)
        {
            using var ms = new MemoryStream();
            arquivo.CopyTo(ms);
            var texto = Windows1252.GetString(ms.ToArray());

            var linhas = texto.Split('\n').Select(l => l.EndsWith('\r') ? l[..^1] : l).ToList();
            if (linhas.Count > 0 && linhas[^1].Length == 0) linhas.RemoveAt(linhas.Count - 1); // so a ultima linha vazia e tolerada
            if (linhas.Count == 0) throw new BadRequestException("Arquivo de retorno vazio.");

            for (var i = 0; i < linhas.Count; i++)
                if (linhas[i].Length != Cnab400ItauRetornoLayout.TamanhoLinha)
                    throw new BadRequestException($"Arquivo de retorno inválido: linha {i + 1} tem {linhas[i].Length} colunas (esperado {Cnab400ItauRetornoLayout.TamanhoLinha}).");

            var h = linhas[0];
            if (Cnab400ItauRetornoLayout.HeaderTipo.De(h) != "0" || Cnab400ItauRetornoLayout.HeaderOperacaoLiteral.De(h) != Cnab400ItauRetornoLayout.HeaderOperacaoEsperada)
                throw new BadRequestException("Arquivo de retorno inválido: header '02RETORNO' não encontrado (é um arquivo de retorno?).");
            if (Cnab400ItauRetornoLayout.HeaderBanco.De(h) != Cnab400ItauRetornoLayout.CodigoBancoItau)
                throw new BadRequestException("Arquivo de retorno inválido: o arquivo não é do banco Itaú (341).");
            if (linhas.Count < 2 || Cnab400ItauRetornoLayout.TrailerTipo.De(linhas[^1]) != "9")
                throw new BadRequestException("Arquivo de retorno inválido: trailer (registro 9) não encontrado.");

            var ocorrencias = new List<OcorrenciaRetorno>();
            for (var i = 1; i < linhas.Count - 1; i++)
                ocorrencias.Add(LerDetalhe(conta, linhas[i], i + 1));
            return new ResultadoRetorno(ocorrencias);
        }

        private OcorrenciaRetorno LerDetalhe(ContaBancarium conta, string l, int numeroLinha)
        {
            var tipoReg = Cnab400ItauRetornoLayout.DetalheTipo.De(l);
            if (tipoReg != "1")
                return Falha("", null, null, $"Linha {numeroLinha}: tipo de registro '{tipoReg}' inesperado (esperado 1).", numeroLinha);

            var cod = Cnab400ItauRetornoLayout.Ocorrencia.De(l);
            var dataOco = ParseData(Cnab400ItauRetornoLayout.DataOcorrencia.De(l));

            var nosso = Cnab400ItauRetornoLayout.UsoEmpresaNossoNumero.De(l);
            if (nosso.Length != NossoNumeroBuilder.Largura || !nosso.All(char.IsAsciiDigit))
                return Falha("", cod, dataOco, $"Linha {numeroLinha}: nosso número ilegível.", numeroLinha);

            // Campos de conferencia (2o fator, usados pelo servico); nao parseavel = null = ignorado.
            var seu = Cnab400ItauRetornoLayout.SeuNumero.De(l).Trim();
            var valTit = Centavos(Cnab400ItauRetornoLayout.ValorTitulo.De(l));
            var venc = ParseData(Cnab400ItauRetornoLayout.Vencimento.De(l));
            var tipo = MapearOcorrencia(cod);
            var valores = (pago: Centavos(Cnab400ItauRetornoLayout.ValorPago.De(l)), juros: Centavos(Cnab400ItauRetornoLayout.Juros.De(l)),
                           desc: Centavos(Cnab400ItauRetornoLayout.Desconto.De(l)));

            if (tipo == TipoOcorrencia.Liquidado)
            {
                if (valores.pago is null || valores.juros is null || valores.desc is null)
                    return Falha(nosso, cod, dataOco, $"Linha {numeroLinha}: valores (pago/juros/desconto) não numéricos.", numeroLinha);
                var dataPgto = ResolverDataPagamento(conta, dataOco, ParseData(Cnab400ItauRetornoLayout.DataCredito.De(l)));
                if (dataPgto is null)
                    return Falha(nosso, cod, dataOco, $"Linha {numeroLinha}: data de pagamento inválida/ausente no arquivo.", numeroLinha);
                return new OcorrenciaRetorno(nosso, tipo, valores.pago.Value, valores.juros.Value, valores.desc.Value, dataPgto, null, cod, dataOco, numeroLinha, seu, valTit, venc);
            }

            string? erro = null;
            if (tipo == TipoOcorrencia.Rejeitado)
            {
                var motivos = LerMotivos(Cnab400ItauRetornoLayout.Motivos.De(l));
                erro = motivos.Count > 0 ? "Rejeitado pelo banco. Motivos: " + string.Join(", ", motivos) : "Rejeitado pelo banco (sem código de motivo).";
            }
            return new OcorrenciaRetorno(nosso, tipo, valores.pago ?? 0m, valores.juros ?? 0m, valores.desc ?? 0m, null, erro, cod, dataOco, numeroLinha, seu, valTit, venc);
        }

        private static OcorrenciaRetorno Falha(string nosso, string? cod, DateOnly? dataOco, string erro, int linha)
            => new(nosso, TipoOcorrencia.Outra, 0m, 0m, 0m, null, erro, cod, dataOco, linha);

        /// <summary>Legado: 6..8 = baixa; 3 = rejeicao. 2 = entrada confirmada; 9/10 = baixado; 23/24 = protesto (conforme especificacao da tarefa).
        /// 15/16/17 (liquidacao em cartorio no Itau) NAO sao liquidacao no legado e ficam como Outra.</summary>
        private static TipoOcorrencia MapearOcorrencia(string cod) => cod switch
        {
            "02" => TipoOcorrencia.EntradaConfirmada,
            "03" => TipoOcorrencia.Rejeitado,
            "06" or "07" or "08" => TipoOcorrencia.Liquidado,
            "09" or "10" => TipoOcorrencia.Baixado,
            "23" or "24" => TipoOcorrencia.Protestado,
            _ => TipoOcorrencia.Outra
        };

        /// <summary>
        /// REGRA DO LEGADO (UBaixaBanco.pas ~175-190): "fPrincipal.zqryEmpresa.idempresa = 1" (empresa LOGADA no legado) usa a data de CREDITO (296-301);
        /// ASSUNCAO: aqui traduzido para conta.IdEmpresa (empresa dona da conta bancaria do retorno), por nao haver empresa logada;
        /// qualquer outra empresa usa a data da OCORRENCIA (111-116). Se a data escolhida for invalida, devolve null (nunca assume outra).
        /// Os ids das empresas que usam credito vem da configuracao (ChaveEmpresasDataCredito; default [1]).
        /// Credito FUTURO (ex.: boleto pago na sexta, credito no dia util seguinte; arquivo processado antes): a baixa usa a data da
        /// ocorrencia (ou hoje, se tambem futura), em vez de virar divergencia nao reprocessavel (o hash do arquivo ja foi consumido).
        /// </summary>
        private DateOnly? ResolverDataPagamento(ContaBancarium conta, DateOnly? dataOcorrencia, DateOnly? dataCredito)
        {
            if (!_empresasDataCredito.Contains(conta.IdEmpresa)) return dataOcorrencia;
            var hoje = DateOnly.FromDateTime(DateTime.Today);
            if (dataCredito is { } c && c > hoje)
                return dataOcorrencia is { } o ? (o > hoje ? hoje : o) : null;
            return dataCredito;
        }

        private static List<string> LerMotivos(string campo)
        {
            var lista = new List<string>();
            for (var i = 0; i + 2 <= campo.Length; i += 2)
            {
                var c = campo.Substring(i, 2).Trim();
                if (c.Length > 0 && c != "00") lista.Add(c);
            }
            return lista;
        }

        private static DateOnly? ParseData(string ddMMyy)
            => ddMMyy.Length == 6 && ddMMyy.All(char.IsAsciiDigit) && ddMMyy != "000000" && TryData(ddMMyy, out var d) ? d : null;

        private static bool TryData(string s, out DateOnly d)
        {
            d = default;
            int dd = int.Parse(s[..2]), mm = int.Parse(s.Substring(2, 2)), yy = 2000 + int.Parse(s.Substring(4, 2));
            if (mm < 1 || mm > 12 || dd < 1 || dd > DateTime.DaysInMonth(yy, mm)) return false;
            d = new DateOnly(yy, mm, dd);
            return true;
        }

        private static decimal? Centavos(string campo)
            => campo.All(char.IsAsciiDigit) && long.TryParse(campo, NumberStyles.None, CultureInfo.InvariantCulture, out var v) ? v / 100m : null;
    }
}
