using System;
using System.Collections.Generic;

namespace GrupoTecnofix_Api.Models;

// manual: re-scaffold sobrescreve
public partial class ConfiguracaoSmtp
{
    public int IdConfiguracaoSmtp { get; set; }

    public string Host { get; set; } = null!;

    public int Porta { get; set; }

    public bool UsarSsl { get; set; }

    public string? Usuario { get; set; }

    public string? SenhaCript { get; set; }

    public string RemetenteEmail { get; set; } = null!;

    public string? RemetenteNome { get; set; }

    public string UrlBaseFront { get; set; } = null!;

    public DateTime DataAlteracao { get; set; }

    public int? IdUsuarioAlteracao { get; set; }
}
