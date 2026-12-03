using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Models;

[Table("PendenciaFinanceira")]
[Index("IdNotaFiscal", "Tipo", Name = "IX_PendenciaFinanceira_NF_Tipo")]
[Index("Resolvida", "Tipo", Name = "IX_PendenciaFinanceira_Resolvida")]
public partial class PendenciaFinanceira
{
    [Key]
    public int IdPendenciaFinanceira { get; set; }

    public long IdNotaFiscal { get; set; }

    [StringLength(25)]
    [Unicode(false)]
    public string Tipo { get; set; } = null!;

    [StringLength(1000)]
    [Unicode(false)]
    public string Motivo { get; set; } = null!;

    public int Tentativas { get; set; }

    public bool Resolvida { get; set; }

    public DateTime? DataResolucao { get; set; }

    public DateTime DataCadastro { get; set; }

    public int? IdUsuarioCadastro { get; set; }

    public DateTime? DataAlteracao { get; set; }

    public int? IdUsuarioAlteracao { get; set; }
}
