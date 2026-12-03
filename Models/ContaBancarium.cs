using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Models;

[Index("IdEmpresa", Name = "IX_ContaBancaria_IdEmpresa")]
public partial class ContaBancarium
{
    [Key]
    public int IdContaBancaria { get; set; }

    public int IdEmpresa { get; set; }

    [StringLength(100)]
    [Unicode(false)]
    public string Descricao { get; set; } = null!;

    [StringLength(5)]
    [Unicode(false)]
    public string CodigoBanco { get; set; } = null!;

    [StringLength(10)]
    [Unicode(false)]
    public string Agencia { get; set; } = null!;

    [StringLength(2)]
    [Unicode(false)]
    public string? AgenciaDigito { get; set; }

    [StringLength(20)]
    [Unicode(false)]
    public string Conta { get; set; } = null!;

    [StringLength(2)]
    [Unicode(false)]
    public string? ContaDigito { get; set; }

    [StringLength(10)]
    [Unicode(false)]
    public string? Carteira { get; set; }

    [StringLength(30)]
    [Unicode(false)]
    public string? ConvenioCedente { get; set; }

    [StringLength(30)]
    [Unicode(false)]
    public string Provedor { get; set; } = null!;

    public int ProximaSequenciaRemessa { get; set; }

    [StringLength(15)]
    [Unicode(false)]
    public string EstrategiaNossoNumero { get; set; } = null!;

    [Column(TypeName = "decimal(9, 4)")]
    public decimal JurosMesPercentual { get; set; }

    [Column(TypeName = "decimal(9, 4)")]
    public decimal MultaPercentual { get; set; }

    [Column(TypeName = "decimal(9, 4)")]
    public decimal DescontoPercentual { get; set; }

    public int DiasCarencia { get; set; }

    public int? DiasProtesto { get; set; }

    public int? DiasBaixa { get; set; }

    [StringLength(500)]
    [Unicode(false)]
    public string? Instrucoes { get; set; }

    public bool Padrao { get; set; }

    public bool Ativo { get; set; }

    public DateTime DataCadastro { get; set; }

    public int? IdUsuarioCadastro { get; set; }

    public DateTime? DataAlteracao { get; set; }

    public int? IdUsuarioAlteracao { get; set; }

    [InverseProperty("IdContaBancariaNavigation")]
    public virtual ICollection<ParcelaPagar> ParcelaPagars { get; set; } = new List<ParcelaPagar>();

    [InverseProperty("IdContaBancariaNavigation")]
    public virtual ICollection<ParcelaReceber> ParcelaRecebers { get; set; } = new List<ParcelaReceber>();

    [InverseProperty("IdContaBancariaNavigation")]
    public virtual ICollection<Remessa> Remessas { get; set; } = new List<Remessa>();

    [InverseProperty("IdContaBancariaNavigation")]
    public virtual ICollection<Retorno> Retornos { get; set; } = new List<Retorno>();
}
