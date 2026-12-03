using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Models;

[Table("ParcelaPagar")]
[Index("IdContaBancaria", Name = "IX_ParcelaPagar_IdContaBancaria")]
[Index("Status", "Vencimento", Name = "IX_ParcelaPagar_Status_Vencimento")]
[Index("IdTituloPagar", "Numero", Name = "UX_ParcelaPagar_Titulo_Numero", IsUnique = true)]
public partial class ParcelaPagar
{
    [Key]
    public int IdParcelaPagar { get; set; }

    public int IdTituloPagar { get; set; }

    public int? IdContaBancaria { get; set; }

    public byte Numero { get; set; }

    public DateOnly Vencimento { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal Valor { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal Saldo { get; set; }

    [StringLength(15)]
    [Unicode(false)]
    public string Status { get; set; } = null!;

    public byte[] RowVersion { get; set; } = null!;

    public DateTime DataCadastro { get; set; }

    public int? IdUsuarioCadastro { get; set; }

    public DateTime? DataAlteracao { get; set; }

    public int? IdUsuarioAlteracao { get; set; }

    [InverseProperty("IdParcelaPagarNavigation")]
    public virtual ICollection<BaixaPagar> BaixaPagars { get; set; } = new List<BaixaPagar>();

    [ForeignKey("IdContaBancaria")]
    [InverseProperty("ParcelaPagars")]
    public virtual ContaBancarium? IdContaBancariaNavigation { get; set; }

    [ForeignKey("IdTituloPagar")]
    [InverseProperty("ParcelaPagars")]
    public virtual TituloPagar IdTituloPagarNavigation { get; set; } = null!;
}
