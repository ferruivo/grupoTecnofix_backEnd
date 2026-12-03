using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Models;

[Table("TipoPagamento")]
[Index("Descricao", Name = "UX_TipoPagamento_Descricao", IsUnique = true)]
public partial class TipoPagamento
{
    [Key]
    public int IdTipoPagamento { get; set; }

    [StringLength(60)]
    [Unicode(false)]
    public string Descricao { get; set; } = null!;

    public bool Ativo { get; set; }

    public DateTime DataCadastro { get; set; }

    public int? IdUsuarioCadastro { get; set; }

    public DateTime? DataAlteracao { get; set; }

    public int? IdUsuarioAlteracao { get; set; }

    [InverseProperty("IdTipoPagamentoNavigation")]
    public virtual ICollection<TituloPagar> TituloPagars { get; set; } = new List<TituloPagar>();
}
