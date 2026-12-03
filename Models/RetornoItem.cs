using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Models;

[Table("RetornoItem")]
[Index("IdParcelaReceber", Name = "IX_RetornoItem_IdParcelaReceber")]
[Index("IdRetorno", Name = "IX_RetornoItem_IdRetorno")]
[Index("NossoNumero", Name = "IX_RetornoItem_NossoNumero")]
public partial class RetornoItem
{
    [Key]
    public int IdRetornoItem { get; set; }

    public int IdRetorno { get; set; }

    public int? IdParcelaReceber { get; set; }

    [StringLength(20)]
    [Unicode(false)]
    public string? NossoNumero { get; set; }

    [StringLength(20)]
    [Unicode(false)]
    public string Ocorrencia { get; set; } = null!;

    [Column(TypeName = "decimal(18, 2)")]
    public decimal? ValorPago { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal? Juros { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal? Desconto { get; set; }

    public DateOnly? DataOcorrencia { get; set; }

    [StringLength(15)]
    [Unicode(false)]
    public string Resultado { get; set; } = null!;

    [StringLength(500)]
    [Unicode(false)]
    public string? Erro { get; set; }

    public DateTime DataCadastro { get; set; }

    public int? IdUsuarioCadastro { get; set; }

    public DateTime? DataAlteracao { get; set; }

    public int? IdUsuarioAlteracao { get; set; }

    [ForeignKey("IdParcelaReceber")]
    [InverseProperty("RetornoItems")]
    public virtual ParcelaReceber? IdParcelaReceberNavigation { get; set; }

    [ForeignKey("IdRetorno")]
    [InverseProperty("RetornoItems")]
    public virtual Retorno IdRetornoNavigation { get; set; } = null!;
}
