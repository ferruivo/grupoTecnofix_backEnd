using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Models;

[Table("BaixaPagar")]
[Index("DataPagamento", Name = "IX_BaixaPagar_DataPagamento")]
[Index("IdParcelaPagar", Name = "IX_BaixaPagar_IdParcelaPagar")]
public partial class BaixaPagar
{
    [Key]
    public int IdBaixaPagar { get; set; }

    public int IdParcelaPagar { get; set; }

    [StringLength(10)]
    [Unicode(false)]
    public string Tipo { get; set; } = null!;

    [Column(TypeName = "decimal(18, 2)")]
    public decimal Valor { get; set; }

    public DateOnly DataPagamento { get; set; }

    public DateTime DataBaixa { get; set; }

    public int IdUsuario { get; set; }

    [StringLength(10)]
    [Unicode(false)]
    public string Origem { get; set; } = null!;

    [StringLength(255)]
    [Unicode(false)]
    public string? Motivo { get; set; }

    public int? IdBaixaEstornada { get; set; }

    public DateTime DataCadastro { get; set; }

    public int? IdUsuarioCadastro { get; set; }

    public DateTime? DataAlteracao { get; set; }

    public int? IdUsuarioAlteracao { get; set; }

    [ForeignKey("IdBaixaEstornada")]
    [InverseProperty("InverseIdBaixaEstornadaNavigation")]
    public virtual BaixaPagar? IdBaixaEstornadaNavigation { get; set; }

    [ForeignKey("IdParcelaPagar")]
    [InverseProperty("BaixaPagars")]
    public virtual ParcelaPagar IdParcelaPagarNavigation { get; set; } = null!;

    [InverseProperty("IdBaixaEstornadaNavigation")]
    public virtual ICollection<BaixaPagar> InverseIdBaixaEstornadaNavigation { get; set; } = new List<BaixaPagar>();
}
