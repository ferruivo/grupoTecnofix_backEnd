using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Models;

[Table("Remessa")]
[Index("IdEmpresa", Name = "IX_Remessa_IdEmpresa")]
[Index("IdContaBancaria", "Sequencial", Name = "UX_Remessa_Conta_Sequencial", IsUnique = true)]
public partial class Remessa
{
    [Key]
    public int IdRemessa { get; set; }

    public int IdContaBancaria { get; set; }

    public int IdEmpresa { get; set; }

    public int Sequencial { get; set; }

    public DateTime GeradaEm { get; set; }

    public int? IdUsuario { get; set; }

    [StringLength(100)]
    [Unicode(false)]
    public string? NomeArquivo { get; set; }

    public byte[]? Conteudo { get; set; }

    [StringLength(64)]
    [Unicode(false)]
    public string? HashArquivo { get; set; }

    public int QuantidadeItens { get; set; }

    [Column(TypeName = "decimal(18, 2)")]
    public decimal ValorTotal { get; set; }

    [StringLength(15)]
    [Unicode(false)]
    public string Status { get; set; } = null!;

    public DateTime DataCadastro { get; set; }

    public int? IdUsuarioCadastro { get; set; }

    public DateTime? DataAlteracao { get; set; }

    public int? IdUsuarioAlteracao { get; set; }

    [ForeignKey("IdContaBancaria")]
    [InverseProperty("Remessas")]
    public virtual ContaBancarium IdContaBancariaNavigation { get; set; } = null!;

    [InverseProperty("IdRemessaVigenteNavigation")]
    public virtual ICollection<ParcelaReceber> ParcelaRecebers { get; set; } = new List<ParcelaReceber>();

    [InverseProperty("IdRemessaNavigation")]
    public virtual ICollection<RemessaItem> RemessaItems { get; set; } = new List<RemessaItem>();
}
