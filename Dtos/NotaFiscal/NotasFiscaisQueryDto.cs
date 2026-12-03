using System;

namespace GrupoTecnofix_Api.Dtos.NotaFiscal
{
    public class NotasFiscaisQueryDto
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string? Search { get; set; }
        public string? Status { get; set; }
        public DateTime? DataInicio { get; set; }
        public DateTime? DataFim { get; set; }
        /// <summary>Filtra pelo destinatário (busca de NF-e de origem para documento referenciado).</summary>
        public int? IdDestinatario { get; set; }
        /// <summary>'C' cliente (padrão) ou 'F' fornecedor; usado junto com IdDestinatario.</summary>
        public string? TipoDestinatario { get; set; }
        /// <summary>true = só notas com chave de acesso (autorizadas/canceladas).</summary>
        public bool? SomenteComChave { get; set; }
    }
}