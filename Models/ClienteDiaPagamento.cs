using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace GrupoTecnofix_Api.Models;

[Table("ClienteDiaPagamento")]
[Index("IdCliente", Name = "UX_ClienteDiaPagamento_IdCliente", IsUnique = true)]
public partial class ClienteDiaPagamento
{
    [Key]
    public int IdClienteDiaPagamento { get; set; }

    public int IdCliente { get; set; }

    public byte DiaSemana { get; set; }

    public DateTime DataCadastro { get; set; }

    public int? IdUsuarioCadastro { get; set; }

    public DateTime? DataAlteracao { get; set; }

    public int? IdUsuarioAlteracao { get; set; }
}
