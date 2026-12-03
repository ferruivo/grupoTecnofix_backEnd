using System.Text.Json.Serialization;
using System;
using System.Collections.Generic;

namespace GrupoTecnofix_Api.Dtos.Acbr;

public class EmitirNfeRequestLocal
{
    [JsonPropertyName("ambiente")] public string Ambiente { get; set; } = "homologacao";
    [JsonPropertyName("referencia")] public string Referencia { get; set; } = string.Empty;
    [JsonPropertyName("infNFe")] public InfNFe InfNFe { get; set; } = new();
}

public class InfNFe
{
    [JsonPropertyName("versao")] public string Versao { get; set; } = "4.00";
    [JsonPropertyName("ide")] public Ide Ide { get; set; } = new();
    [JsonPropertyName("emit")] public Emit Emit { get; set; } = new();
    [JsonPropertyName("dest")] public Dest Dest { get; set; } = new();
    [JsonPropertyName("det")] public List<Det> Det { get; set; } = new();
    [JsonPropertyName("total")] public Total Total { get; set; } = new();
    [JsonPropertyName("transp")] public Transp Transp { get; set; } = new();
    [JsonPropertyName("pag")] public Pag Pag { get; set; } = new();
    // Presente somente quando ha cobranca (saida de venda); omitido caso contrario.
    [JsonPropertyName("cobr")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Cobr? Cobr { get; set; }
    [JsonPropertyName("infAdic")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public InfAdic? InfAdic { get; set; }
    /// <summary>Exportação (CFOP 7xxx): UF e local de embarque/transposição de fronteira.</summary>
    [JsonPropertyName("exporta")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Exporta? Exporta { get; set; }
}

public class Exporta
{
    public string UFSaidaPais { get; set; } = string.Empty;
    public string xLocExporta { get; set; } = string.Empty;
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? xLocDespacho { get; set; }
}

public class Ide
{
    public int cUF { get; set; }
    public string cNF { get; set; } = string.Empty;
    public string natOp { get; set; } = string.Empty;
    public int mod { get; set; } = 55;
    public int serie { get; set; }
    public int nNF { get; set; }
    public DateTimeOffset dhEmi { get; set; }
    public int tpNF { get; set; }
    public int idDest { get; set; }
    public string cMunFG { get; set; } = string.Empty;
    public int tpImp { get; set; }
    public int tpEmis { get; set; }
    public int tpAmb { get; set; }
    public int finNFe { get; set; }
    public int indFinal { get; set; }
    public int indPres { get; set; }
    public int procEmi { get; set; }
    public string verProc { get; set; } = "1.0";
    /// <summary>Documentos referenciados (devolução, retorno, complementar, ajuste). Omitido quando vazio.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<NFref>? NFref { get; set; }
}

/// <summary>Documento fiscal referenciado: NF-e (refNFe = chave de 44 posições).</summary>
public class NFref
{
    public string refNFe { get; set; } = string.Empty;
}

public class Emit
{
    public string CNPJ { get; set; } = string.Empty;
    public string xNome { get; set; } = string.Empty;
    public string xFant { get; set; } = string.Empty;
    public Endereco enderEmit { get; set; } = new();
    public string IE { get; set; } = string.Empty;
    public int CRT { get; set; }
}

public class Dest
{
    public string? CPF { get; set; }
    public string? CNPJ { get; set; }
    public string? IE { get; set; }
    public string xNome { get; set; } = string.Empty;
    public int indIEDest { get; set; }
    public Endereco enderDest { get; set; } = new();
    /// <summary>Comprador estrangeiro (pode ir vazio, como nas NF de importação/exportação autorizadas).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? idEstrangeiro { get; set; }
    /// <summary>Inscrição SUFRAMA (obrigatória nas vendas com benefício ZFM/ALC).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ISUF { get; set; }
}

public class Endereco
{
    public string xLgr { get; set; } = string.Empty;
    public string nro { get; set; } = string.Empty;
    public string xBairro { get; set; } = string.Empty;
    public string cMun { get; set; } = string.Empty;
    public string xMun { get; set; } = string.Empty;
    public string UF { get; set; } = string.Empty;
    /// <summary>Omitido no exterior (UF EX).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? CEP { get; set; } = string.Empty;
    public string cPais { get; set; } = "1058";
    public string xPais { get; set; } = "BRASIL";
    public string? fone { get; set; }
}

public class Det
{
    public int nItem { get; set; }
    public Prod prod { get; set; } = new();
    public Imposto imposto { get; set; } = new();
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? infAdProd { get; set; }
    /// <summary>Valor total do item (regra VB01-10); a soma dos itens é o vNFTot. Enviado quando há IBS/CBS.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public decimal? vItem { get; set; }
}

public class Prod
{
    public string cProd { get; set; } = string.Empty;
    public string cEAN { get; set; } = "SEM GTIN";
    public string xProd { get; set; } = string.Empty;
    public string NCM { get; set; } = string.Empty;
    public string CFOP { get; set; } = string.Empty;
    public string uCom { get; set; } = string.Empty;
    public decimal qCom { get; set; }
    public decimal vUnCom { get; set; }
    public decimal vProd { get; set; }
    public string cEANTrib { get; set; } = "SEM GTIN";
    public string uTrib { get; set; } = string.Empty;
    public decimal qTrib { get; set; }
    public decimal vUnTrib { get; set; }
    // Rateio do item (a SEFAZ confere os totais vFrete/vSeg/vDesc/vOutro com a soma dos itens). Omitidos quando zero.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public decimal? vFrete { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public decimal? vSeg { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public decimal? vDesc { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public decimal? vOutro { get; set; }
    public int indTot { get; set; } = 1;
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? CEST { get; set; }
    /// <summary>Código de benefício fiscal da UF (ex.: SP010840 na SUFRAMA).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? cBenef { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? xPed { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? nItemPed { get; set; }
    /// <summary>Importação: declaração de importação (DI/DUIMP) com as adições do item.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<DI>? DI { get; set; }
    /// <summary>Simples Nacional (NT 2026.005): atividade do item — 01 revenda/industrializada; 90 não tributável.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? cAtivSN { get; set; }
}

// ---- Impostos do item. Nomes = schemas NfeSefaz* do swagger da ACBr API. Exatamente UM grupo de ICMS/PIS/COFINS
// ---- é preenchido (os demais ficam null e não são serializados). Montados por BLL/Tributacao/NfeImpostoMapper.

public class Imposto
{
    public ICMS ICMS { get; set; } = new();
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public IPI? IPI { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public II? II { get; set; }
    public PIS PIS { get; set; } = new();
    public COFINS COFINS { get; set; } = new();
    /// <summary>DIFAL: venda interestadual a consumidor final não contribuinte (EC 87/2015).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public ICMSUFDest? ICMSUFDest { get; set; }
    // Reforma tributaria (item): so enviado quando ha IBS/CBS a informar (>= 2027-01-01 e valor > 0).
    [JsonPropertyName("IBSCBS")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IbsCbsItem? IBSCBS { get; set; }
}

public class DI
{
    public string nDI { get; set; } = string.Empty;
    public DateOnly dDI { get; set; }
    public string xLocDesemb { get; set; } = string.Empty;
    public string UFDesemb { get; set; } = string.Empty;
    public DateOnly dDesemb { get; set; }
    public int tpViaTransp { get; set; }
    /// <summary>AFRMM: obrigatório na via marítima (tpViaTransp = 1).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public decimal? vAFRMM { get; set; }
    public int tpIntermedio { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? CNPJ { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? UFTerceiro { get; set; }
    public string cExportador { get; set; } = string.Empty;
    public List<Adi> adi { get; set; } = new();
}

public class Adi
{
    public int nAdicao { get; set; }
    public int nSeqAdic { get; set; }
    public string cFabricante { get; set; } = string.Empty;
}

/// <summary>Imposto de Importação do item.</summary>
public class II
{
    public decimal vBC { get; set; }
    public decimal vDespAdu { get; set; }
    public decimal vII { get; set; }
    public decimal vIOF { get; set; }
}

public class IPI
{
    public string cEnq { get; set; } = "999";
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public IPITrib? IPITrib { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public IPINT? IPINT { get; set; }
}

/// <summary>IPI tributado/com valor: CST 00, 49, 50, 99.</summary>
public class IPITrib
{
    public string CST { get; set; } = string.Empty;
    public decimal vBC { get; set; }
    public decimal pIPI { get; set; }
    public decimal vIPI { get; set; }
}

/// <summary>IPI não tributado: CST 01-05, 51-55.</summary>
public class IPINT
{
    public string CST { get; set; } = string.Empty;
}

public class ICMS
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public ICMS00? ICMS00 { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public ICMS10? ICMS10 { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public ICMS40? ICMS40 { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public ICMS90? ICMS90 { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public ICMSSN101? ICMSSN101 { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public ICMSSN102? ICMSSN102 { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public ICMSSN900? ICMSSN900 { get; set; }
}

/// <summary>CST 00 - tributada integralmente.</summary>
public class ICMS00
{
    public int orig { get; set; }
    public string CST { get; set; } = "00";
    public int modBC { get; set; } = 3; // 3 = valor da operação
    public decimal vBC { get; set; }
    public decimal pICMS { get; set; }
    public decimal vICMS { get; set; }
}

/// <summary>CST 10 - tributada com cobrança do ICMS por substituição tributária (contribuinte substituto).</summary>
public class ICMS10
{
    public int orig { get; set; }
    public string CST { get; set; } = "10";
    public int modBC { get; set; } = 3;
    public decimal vBC { get; set; }
    public decimal pICMS { get; set; }
    public decimal vICMS { get; set; }
    public int modBCST { get; set; } = 4; // 4 = margem de valor agregado (MVA)
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public decimal? pMVAST { get; set; }
    public decimal vBCST { get; set; }
    public decimal pICMSST { get; set; }
    public decimal vICMSST { get; set; }
}

/// <summary>ICMS da UF de destino (DIFAL). Partilha 100% para o destino desde 2019; vICMSUFRemet = 0.</summary>
public class ICMSUFDest
{
    public decimal vBCUFDest { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public decimal? vBCFCPUFDest { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public decimal? pFCPUFDest { get; set; }
    public decimal pICMSUFDest { get; set; }
    public decimal pICMSInter { get; set; }
    public decimal pICMSInterPart { get; set; } = 100m;
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public decimal? vFCPUFDest { get; set; }
    public decimal vICMSUFDest { get; set; }
    public decimal vICMSUFRemet { get; set; }
}

/// <summary>CST 40 (isenta), 41 (não tributada), 50 (suspensão); desoneração SUFRAMA quando informada.</summary>
public class ICMS40
{
    public int orig { get; set; }
    public string CST { get; set; } = "40";
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public decimal? vICMSDeson { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? motDesICMS { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? indDeduzDeson { get; set; }
}

/// <summary>CST 90 - outras.</summary>
public class ICMS90
{
    public int orig { get; set; }
    public string CST { get; set; } = "90";
    public int modBC { get; set; } = 3;
    public decimal vBC { get; set; }
    public decimal pICMS { get; set; }
    public decimal vICMS { get; set; }
}

/// <summary>Simples - CSOSN 101 (com permissão de crédito, art. 23 LC 123).</summary>
public class ICMSSN101
{
    public int orig { get; set; }
    public string CSOSN { get; set; } = "101";
    public decimal pCredSN { get; set; }
    public decimal vCredICMSSN { get; set; }
}

/// <summary>Simples - CSOSN 102, 103, 300, 400.</summary>
public class ICMSSN102
{
    public int orig { get; set; }
    public string CSOSN { get; set; } = "102";
}

/// <summary>Simples - CSOSN 900 (outros; ex.: devolução com destaque).</summary>
public class ICMSSN900
{
    public int orig { get; set; }
    public string CSOSN { get; set; } = "900";
    public int modBC { get; set; } = 3;
    public decimal vBC { get; set; }
    public decimal pICMS { get; set; }
    public decimal vICMS { get; set; }
}

public class PIS
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public PISAliq? PISAliq { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public PISNT? PISNT { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public PISOutr? PISOutr { get; set; }
}

/// <summary>CST 01, 02.</summary>
public class PISAliq
{
    public string CST { get; set; } = "01";
    public decimal vBC { get; set; }
    public decimal pPIS { get; set; }
    public decimal vPIS { get; set; }
}

/// <summary>CST 04-09.</summary>
public class PISNT
{
    public string CST { get; set; } = "07";
}

/// <summary>CST 49-99.</summary>
public class PISOutr
{
    public string CST { get; set; } = "99";
    public decimal vBC { get; set; }
    public decimal pPIS { get; set; }
    public decimal vPIS { get; set; }
}

public class COFINS
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public COFINSAliq? COFINSAliq { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public COFINSNT? COFINSNT { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public COFINSOutr? COFINSOutr { get; set; }
}

public class COFINSAliq
{
    public string CST { get; set; } = "01";
    public decimal vBC { get; set; }
    public decimal pCOFINS { get; set; }
    public decimal vCOFINS { get; set; }
}

public class COFINSNT
{
    public string CST { get; set; } = "07";
}

public class COFINSOutr
{
    public string CST { get; set; } = "99";
    public decimal vBC { get; set; }
    public decimal pCOFINS { get; set; }
    public decimal vCOFINS { get; set; }
}

public class Total
{
    public ICMSTot ICMSTot { get; set; } = new();
    // Reforma tributaria (totais): omitidos quando nao ha IBS/CBS a informar.
    [JsonPropertyName("IBSCBSTot")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IbsCbsTot? IBSCBSTot { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public decimal? vNFTot { get; set; }
}

public class ICMSTot
{
    public decimal vBC { get; set; }
    public decimal vICMS { get; set; }
    public decimal vICMSDeson { get; set; }
    // DIFAL (totais): enviados só quando há ICMSUFDest nos itens.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public decimal? vFCPUFDest { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public decimal? vICMSUFDest { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public decimal? vICMSUFRemet { get; set; }
    public decimal vFCP { get; set; }
    public decimal vBCST { get; set; }
    public decimal vST { get; set; }
    public decimal vFCPST { get; set; }
    public decimal vFCPSTRet { get; set; }
    public decimal vProd { get; set; }
    public decimal vFrete { get; set; }
    public decimal vSeg { get; set; }
    public decimal vDesc { get; set; }
    public decimal vII { get; set; }
    public decimal vIPI { get; set; }
    public decimal vIPIDevol { get; set; }
    public decimal vPIS { get; set; }
    public decimal vCOFINS { get; set; }
    public decimal vOutro { get; set; }
    public decimal vNF { get; set; }
}

public class Transp
{
    public int modFrete { get; set; } = 9;
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public Transporta? transporta { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<Vol>? vol { get; set; }
}

public class Transporta
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? CNPJ { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? xNome { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? IE { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? xEnder { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? xMun { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? UF { get; set; }
}

public class Vol
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? qVol { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? esp { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public decimal? pesoL { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public decimal? pesoB { get; set; }
}

public class InfAdic
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? infCpl { get; set; }
}

public class Pag
{
    public List<DetPag> detPag { get; set; } = new();
}

public class DetPag
{
    // Omitido (null) quando tPag = 90 (sem pagamento).
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? indPag { get; set; }
    public string tPag { get; set; } = string.Empty;
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public decimal? vPag { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? xPag { get; set; } // descrição do pagamento (obrigatório para tPag=99)
}


/// <summary>Cobranca (fat + dup). Nomes = tags do XML da NF-e (mesma convencao dos demais grupos); NAO confirmado na doc da ACBr API.</summary>
public class Cobr
{
    public Fat fat { get; set; } = new();
    public List<Dup> dup { get; set; } = new();
}

public class Fat
{
    public string nFat { get; set; } = string.Empty;
    public decimal vOrig { get; set; }
    public decimal vDesc { get; set; }
    public decimal vLiq { get; set; }
}

public class Dup
{
    public string nDup { get; set; } = string.Empty;
    public DateOnly dVenc { get; set; }
    public decimal vDup { get; set; }
}

// ---- Reforma tributaria (IBS/CBS): nomes conforme swagger NfeSefazTribNFe/NfeSefazCIBSNFe/NfeSefazIBSCBSMonoTot ----
public class IbsCbsItem
{
    [JsonPropertyName("CST")] public string? CST { get; set; }
    public string? cClassTrib { get; set; }
    /// <summary>Valores do regime regular. Omitido quando o CST não admite (400/410: ind_gIBSCBS = 0) e no Simples.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public IbsCbsItemGrupo? gIBSCBS { get; set; }
    /// <summary>Simples Nacional sem regime regular (NT 2026.005): alíquotas efetivas do Simples.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public TribSnItem? gTribSN { get; set; }
}

public class TribSnItem
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public GIbsSn? gIBSSN { get; set; }
    public GCbsSn gCBSSN { get; set; } = new();
}

public class GIbsSn { public decimal pIBSSN { get; set; } public decimal vIBSSN { get; set; } }
public class GCbsSn { public decimal pCBSSN { get; set; } public decimal vCBSSN { get; set; } }
public class TribSnTot { public decimal vIBSSN { get; set; } public decimal vCBSSN { get; set; } }

public class IbsCbsItemGrupo
{
    public decimal vBC { get; set; }
    public GIbsUfItem gIBSUF { get; set; } = new();
    public GIbsMunItem gIBSMun { get; set; } = new();
    public decimal vIBS { get; set; }
    public GCbsItem gCBS { get; set; } = new();
    /// <summary>Tributação regular (ind_gTribRegular = 1: ZFM 200022 / ALC 200024): o que seria devido sem o benefício.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public TribRegularItem? gTribRegular { get; set; }
}

/// <summary>NfeSefazTribRegular (UB68-UB72d).</summary>
public class TribRegularItem
{
    public string CSTReg { get; set; } = string.Empty;
    public string cClassTribReg { get; set; } = string.Empty;
    public decimal pAliqEfetRegIBSUF { get; set; }
    public decimal vTribRegIBSUF { get; set; }
    public decimal pAliqEfetRegIBSMun { get; set; }
    public decimal vTribRegIBSMun { get; set; }
    public decimal pAliqEfetRegCBS { get; set; }
    public decimal vTribRegCBS { get; set; }
}

public class GIbsUfItem { public decimal pIBSUF { get; set; } public decimal vIBSUF { get; set; } }
public class GIbsMunItem { public decimal pIBSMun { get; set; } public decimal vIBSMun { get; set; } }
public class GCbsItem { public decimal pCBS { get; set; } public decimal vCBS { get; set; } }

public class IbsCbsTot
{
    public decimal vBCIBSCBS { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public GIbsTot? gIBS { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public GCbsTot? gCBS { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public TribSnTot? gTribSN { get; set; }
}

public class GIbsTot
{
    public GIbsUfTot gIBSUF { get; set; } = new();
    public GIbsMunTot gIBSMun { get; set; } = new();
    public decimal vIBS { get; set; }
    public decimal vCredPres { get; set; }
    public decimal vCredPresCondSus { get; set; }
}

public class GIbsUfTot { public decimal vDif { get; set; } public decimal vDevTrib { get; set; } public decimal vIBSUF { get; set; } }
public class GIbsMunTot { public decimal vDif { get; set; } public decimal vDevTrib { get; set; } public decimal vIBSMun { get; set; } }

public class GCbsTot
{
    public decimal vDif { get; set; }
    public decimal vDevTrib { get; set; }
    public decimal vCBS { get; set; }
    public decimal vCredPres { get; set; }
    public decimal vCredPresCondSus { get; set; }
}
