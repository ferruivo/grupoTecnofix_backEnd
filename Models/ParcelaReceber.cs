using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Models;

[Table("ParcelaReceber")]
[Index("IdContaBancaria", Name = "IX_ParcelaReceber_IdContaBancaria")]
[Index("IdRemessaVigente", Name = "IX_ParcelaReceber_IdRemessaVigente")]
[Index("Status", "VencimentoOriginal", Name = "IX_ParcelaReceber_Status_Vencimento")]
[Index("ChaveIdempotencia", Name = "UX_ParcelaReceber_ChaveIdempotencia", IsUnique = true)]
[Index("IdTituloReceber", "Numero", Name = "UX_ParcelaReceber_Titulo_Numero", IsUnique = true)]
public partial class ParcelaReceber
{
    [Key]
    public int IdParcelaReceber { get; set; }

    public int IdTituloReceber { get; set; }

    public int? IdContaBancaria { get; set; }

    public byte Numero { get; set; }

    [StringLength(1)]
    [Unicode(false)]
    public string Desdobramento { get; set; } = null!;

    public DateOnly VencimentoOriginal { get; set; }

    public DateOnly? VencimentoAcordado { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal ValorOriginal { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal Saldo { get; set; }

    [StringLength(15)]
    [Unicode(false)]
    public string Status { get; set; } = null!;

    [StringLength(20)]
    [Unicode(false)]
    public string? NossoNumero { get; set; }

    public int? IdRemessaVigente { get; set; }

    [StringLength(60)]
    [Unicode(false)]
    public string ChaveIdempotencia { get; set; } = null!;

    public byte[] RowVersion { get; set; } = null!;

    public DateTime DataCadastro { get; set; }

    public int? IdUsuarioCadastro { get; set; }

    public DateTime? DataAlteracao { get; set; }

    public int? IdUsuarioAlteracao { get; set; }

    [InverseProperty("IdParcelaReceberNavigation")]
    public virtual ICollection<BaixaReceber> BaixaRecebers { get; set; } = new List<BaixaReceber>();

    [ForeignKey("IdContaBancaria")]
    [InverseProperty("ParcelaRecebers")]
    public virtual ContaBancarium? IdContaBancariaNavigation { get; set; }

    [ForeignKey("IdRemessaVigente")]
    [InverseProperty("ParcelaRecebers")]
    public virtual Remessa? IdRemessaVigenteNavigation { get; set; }

    [ForeignKey("IdTituloReceber")]
    [InverseProperty("ParcelaRecebers")]
    public virtual TituloReceber IdTituloReceberNavigation { get; set; } = null!;

    [InverseProperty("IdParcelaReceberNavigation")]
    public virtual ICollection<RemessaItem> RemessaItems { get; set; } = new List<RemessaItem>();

    [InverseProperty("IdParcelaReceberNavigation")]
    public virtual ICollection<RetornoItem> RetornoItems { get; set; } = new List<RetornoItem>();
}
