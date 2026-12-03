using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Models;

[Table("BaixaReceber")]
[Index("DataPagamento", Name = "IX_BaixaReceber_DataPagamento")]
[Index("IdParcelaReceber", Name = "IX_BaixaReceber_IdParcelaReceber")]
public partial class BaixaReceber
{
    [Key]
    public int IdBaixaReceber { get; set; }

    public int IdParcelaReceber { get; set; }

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

    public int? IdRetorno { get; set; }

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
    public virtual BaixaReceber? IdBaixaEstornadaNavigation { get; set; }

    [ForeignKey("IdParcelaReceber")]
    [InverseProperty("BaixaRecebers")]
    public virtual ParcelaReceber IdParcelaReceberNavigation { get; set; } = null!;

    [ForeignKey("IdRetorno")]
    [InverseProperty("BaixaRecebers")]
    public virtual Retorno? IdRetornoNavigation { get; set; }

    [InverseProperty("IdBaixaEstornadaNavigation")]
    public virtual ICollection<BaixaReceber> InverseIdBaixaEstornadaNavigation { get; set; } = new List<BaixaReceber>();
}
