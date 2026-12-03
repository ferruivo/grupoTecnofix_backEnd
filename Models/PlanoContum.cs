using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Models;

[Index("IdPai", Name = "IX_PlanoConta_IdPai")]
[Index("Codigo", Name = "UX_PlanoConta_Codigo", IsUnique = true)]
public partial class PlanoContum
{
    [Key]
    public int IdPlanoConta { get; set; }

    public int? IdPai { get; set; }

    [StringLength(20)]
    [Unicode(false)]
    public string Codigo { get; set; } = null!;

    [StringLength(120)]
    [Unicode(false)]
    public string Descricao { get; set; } = null!;

    public byte Nivel { get; set; }

    [StringLength(1)]
    [Unicode(false)]
    public string Natureza { get; set; } = null!;

    public bool Ativo { get; set; }

    public DateTime DataCadastro { get; set; }

    public int? IdUsuarioCadastro { get; set; }

    public DateTime? DataAlteracao { get; set; }

    public int? IdUsuarioAlteracao { get; set; }

    [ForeignKey("IdPai")]
    [InverseProperty("InverseIdPaiNavigation")]
    public virtual PlanoContum? IdPaiNavigation { get; set; }

    [InverseProperty("IdPaiNavigation")]
    public virtual ICollection<PlanoContum> InverseIdPaiNavigation { get; set; } = new List<PlanoContum>();

    [InverseProperty("IdPlanoContaNavigation")]
    public virtual ICollection<TituloPagar> TituloPagars { get; set; } = new List<TituloPagar>();
}
