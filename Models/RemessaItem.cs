using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Models;

[Table("RemessaItem")]
[Index("IdParcelaReceber", Name = "IX_RemessaItem_IdParcelaReceber")]
[Index("IdRemessa", "IdParcelaReceber", Name = "UX_RemessaItem_Remessa_Parcela", IsUnique = true)]
public partial class RemessaItem
{
    [Key]
    public int IdRemessaItem { get; set; }

    public int IdRemessa { get; set; }

    public int IdParcelaReceber { get; set; }

    [StringLength(20)]
    [Unicode(false)]
    public string NossoNumero { get; set; } = null!;

    [StringLength(5)]
    [Unicode(false)]
    public string OcorrenciaEnviada { get; set; } = null!;

    public DateTime DataCadastro { get; set; }

    public int? IdUsuarioCadastro { get; set; }

    public DateTime? DataAlteracao { get; set; }

    public int? IdUsuarioAlteracao { get; set; }

    [ForeignKey("IdParcelaReceber")]
    [InverseProperty("RemessaItems")]
    public virtual ParcelaReceber IdParcelaReceberNavigation { get; set; } = null!;

    [ForeignKey("IdRemessa")]
    [InverseProperty("RemessaItems")]
    public virtual Remessa IdRemessaNavigation { get; set; } = null!;
}
