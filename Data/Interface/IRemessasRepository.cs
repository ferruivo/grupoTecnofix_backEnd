using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.Remessa;
using GrupoTecnofix_Api.Models;

namespace GrupoTecnofix_Api.Data.Interface
{
    /// <summary>Linha de leitura (sem tracking) com tudo que a remessa precisa de parcela/titulo/NF/cliente.</summary>
    public class ParcelaRemessaRow
    {
        public int IdParcelaReceber { get; set; }
        public string Status { get; set; } = "";
        public int? IdRemessaVigente { get; set; }
        public int? IdContaBancaria { get; set; }
        /// <summary>Titulo cancelado ou NF do titulo CANCELADA: parcela nao pode ir para remessa (ex.: estorno apos NF cancelada externamente).</summary>
        public bool TituloCancelado { get; set; }
        public byte Numero { get; set; }
        public string Desdobramento { get; set; } = "";
        public DateOnly VencimentoOriginal { get; set; }
        public DateOnly? VencimentoAcordado { get; set; }
        public decimal Saldo { get; set; }
        public int IdEmpresaTitulo { get; set; }
        public DateOnly DataEmissao { get; set; }
        public long? IdNotaFiscal { get; set; }
        public long? NumeroNota { get; set; }
        public bool ClienteExiste { get; set; }
        public string? Nome { get; set; }
        public string? Cpf { get; set; }
        public string? Cnpj { get; set; }
        public string? Endereco { get; set; }
        public int NumeroEndereco { get; set; }
        public string? Bairro { get; set; }
        public string? Cep { get; set; }
        public int IdMunicipio { get; set; }
        public string? EnderecoCob { get; set; }
        public int? NumeroCob { get; set; }
        public string? BairroCob { get; set; }
        public string? CepCob { get; set; }
        public int? IdMunicipioCob { get; set; }
    }

    public class EmpresaRemessaRow
    {
        public string RazaoSocial { get; set; } = "";
        public string Cnpj { get; set; } = "";
    }

    public interface IRemessasRepository
    {
        Task<PagedResult<RemessaListDto>> GetListPagedAsync(int page, int pageSize, int? idConta, string? status, DateOnly? de, DateOnly? ate, CancellationToken ct);
        Task<RemessaDetalheDto?> GetDetalheAsync(int id, CancellationToken ct);
        Task<RemessaArquivoDto?> GetArquivoAsync(int id, CancellationToken ct);
        Task<PagedResult<ParcelaElegivelDto>> GetElegiveisPagedAsync(ContaBancarium conta, int page, int pageSize, CancellationToken ct);

        /// <summary>Trava (UPDLOCK, ROWLOCK) a conta; no-op em provider nao relacional. Chamar dentro da transacao.</summary>
        Task LockContaAsync(int idConta, CancellationToken ct);
        Task<ContaBancarium?> GetContaAsync(int idConta, CancellationToken ct);
        Task<EmpresaRemessaRow?> GetEmpresaAsync(int idEmpresa, CancellationToken ct);
        Task<List<ParcelaRemessaRow>> GetParcelasRemessaAsync(IReadOnlyCollection<int> ids, CancellationToken ct);
        Task<Dictionary<int, (string Nome, string Uf)>> GetMunicipiosAsync(IEnumerable<int> ids, CancellationToken ct);
        Task<List<ParcelaReceber>> GetParcelasTrackedAsync(IReadOnlyCollection<int> ids, CancellationToken ct);
        Task<List<ParcelaReceber>> GetParcelasVigentesDaRemessaAsync(int idRemessa, CancellationToken ct);
        /// <summary>Trava (UPDLOCK, ROWLOCK) os titulos dessas parcelas em ordem de id (mesmo lock da baixa/retorno); no-op em provider nao relacional. Chamar dentro da transacao.</summary>
        Task LockTitulosDasParcelasAsync(IReadOnlyCollection<int> idsParcela, CancellationToken ct);
        /// <summary>true se alguma dessas parcelas tem item de retorno vinculado.</summary>
        Task<bool> ExisteRetornoItemDasParcelasAsync(IReadOnlyCollection<int> idsParcela, CancellationToken ct);
        Task<Remessa?> GetRemessaAsync(int id, CancellationToken ct);
        Task AddRemessaAsync(Remessa remessa, CancellationToken ct);
        /// <summary>ChangeTracker.Clear(): chamar no INICIO do delegate transacional (a estrategia de retry pode reexecuta-lo).</summary>
        void ResetTracking();
        Task ExecuteInTransactionAsync(Func<Task> action, CancellationToken ct);
        Task SaveAsync(CancellationToken ct);
    }
}
