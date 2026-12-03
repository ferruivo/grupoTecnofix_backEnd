using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Models;

[Table("TituloPagar")]
[Index("IdEmpresa", Name = "IX_TituloPagar_IdEmpresa")]
[Index("IdFornecedor", Name = "IX_TituloPagar_IdFornecedor")]
[Index("IdPlanoConta", Name = "IX_TituloPagar_IdPlanoConta")]
[Index("IdTipoPagamento", Name = "IX_TituloPagar_IdTipoPagamento")]
[Index("Status", Name = "IX_TituloPagar_Status")]
public partial class TituloPagar
{
    [Key]
    public int IdTituloPagar { get; set; }

    public int IdFornecedor { get; set; }

    public int IdEmpresa { get; set; }

    public int? IdPlanoConta { get; set; }

    public int? IdTipoPagamento { get; set; }

    [StringLength(30)]
    [Unicode(false)]
    public string? NumeroDocumento { get; set; }

    [StringLength(60)]
    [Unicode(false)]
    public string? DocPagamento { get; set; }

    public DateOnly DataEmissao { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal ValorTotal { get; set; }

    public bool ForaDoFluxo { get; set; }

    public int? IdPedidoCompra { get; set; }

    public int? IdNotaFiscalEntrada { get; set; }

    [StringLength(15)]
    [Unicode(false)]
    public string Status { get; set; } = null!;

    [StringLength(500)]
    [Unicode(false)]
    public string? Observacao { get; set; }

    public DateTime DataCadastro { get; set; }

    public int? IdUsuarioCadastro { get; set; }

    public DateTime? DataAlteracao { get; set; }

    public int? IdUsuarioAlteracao { get; set; }

    [ForeignKey("IdPlanoConta")]
    [InverseProperty("TituloPagars")]
    public virtual PlanoContum? IdPlanoContaNavigation { get; set; }

    [ForeignKey("IdTipoPagamento")]
    [InverseProperty("TituloPagars")]
    public virtual TipoPagamento? IdTipoPagamentoNavigation { get; set; }

    [InverseProperty("IdTituloPagarNavigation")]
    public virtual ICollection<ParcelaPagar> ParcelaPagars { get; set; } = new List<ParcelaPagar>();
}
