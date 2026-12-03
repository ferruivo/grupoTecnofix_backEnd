using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Models;

[Table("Retorno")]
[Index("IdContaBancaria", "HashArquivo", Name = "UX_Retorno_Conta_Hash", IsUnique = true)]
public partial class Retorno
{
    [Key]
    public int IdRetorno { get; set; }

    public int IdContaBancaria { get; set; }

    [StringLength(100)]
    [Unicode(false)]
    public string? NomeArquivo { get; set; }

    [StringLength(64)]
    [Unicode(false)]
    public string HashArquivo { get; set; } = null!;

    public byte[]? Conteudo { get; set; }

    public DateTime ProcessadoEm { get; set; }

    public int? IdUsuario { get; set; }

    public int TotalItens { get; set; }

    public int TotalBaixados { get; set; }

    public int TotalDivergencias { get; set; }

    public DateTime DataCadastro { get; set; }

    public int? IdUsuarioCadastro { get; set; }

    public DateTime? DataAlteracao { get; set; }

    public int? IdUsuarioAlteracao { get; set; }

    [InverseProperty("IdRetornoNavigation")]
    public virtual ICollection<BaixaReceber> BaixaRecebers { get; set; } = new List<BaixaReceber>();

    [ForeignKey("IdContaBancaria")]
    [InverseProperty("Retornos")]
    public virtual ContaBancarium IdContaBancariaNavigation { get; set; } = null!;

    [InverseProperty("IdRetornoNavigation")]
    public virtual ICollection<RetornoItem> RetornoItems { get; set; } = new List<RetornoItem>();
}
