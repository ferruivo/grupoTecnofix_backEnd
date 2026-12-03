using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Models;

[Table("TituloReceber")]
[Index("IdCliente", Name = "IX_TituloReceber_IdCliente")]
[Index("IdEmpresa", Name = "IX_TituloReceber_IdEmpresa")]
[Index("IdNotaFiscal", Name = "IX_TituloReceber_IdNotaFiscal")]
[Index("Status", Name = "IX_TituloReceber_Status")]
public partial class TituloReceber
{
    [Key]
    public int IdTituloReceber { get; set; }

    public int IdCliente { get; set; }

    public int IdEmpresa { get; set; }

    public long? IdNotaFiscal { get; set; }

    [StringLength(20)]
    [Unicode(false)]
    public string NumeroDocumento { get; set; } = null!;

    public DateOnly DataEmissao { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal ValorTotal { get; set; }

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

    [InverseProperty("IdTituloReceberNavigation")]
    public virtual ICollection<ParcelaReceber> ParcelaRecebers { get; set; } = new List<ParcelaReceber>();
}
