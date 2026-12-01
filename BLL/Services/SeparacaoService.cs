using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos.Estoque;
using GrupoTecnofix_Api.Utils;

namespace GrupoTecnofix_Api.BLL.Services
{
    public class SeparacaoService : ISeparacaoService
    {
        private const int MaxEtiquetasPdf = 200;

        private readonly ISeparacaoRepository _repo;
        private readonly ICurrentUserService _currentUser;
        private readonly IEmpresaRepository _empresaRepo;
        private readonly IRecebimentoService _recebimento;

        public SeparacaoService(
            ISeparacaoRepository repo,
            ICurrentUserService currentUser,
            IEmpresaRepository empresaRepo,
            IRecebimentoService recebimento)
        {
            _repo = repo;
            _currentUser = currentUser;
            _empresaRepo = empresaRepo;
            _recebimento = recebimento;
        }

        public async Task<SeparacaoItensResponseDto> GetItensAsync(int idCliente, CancellationToken ct)
        {
            if (idCliente <= 0) throw new InvalidOperationException("Cliente inválido.");
            return new SeparacaoItensResponseDto { Items = await _repo.GetItensAsync(idCliente, ct) };
        }

        public async Task<SeparacaoItensResponseDto> GetRealizadasAsync(int idCliente, CancellationToken ct)
        {
            if (idCliente <= 0) throw new InvalidOperationException("Cliente inválido.");
            return new SeparacaoItensResponseDto { Items = await _repo.GetRealizadasAsync(idCliente, ct) };
        }

        public Task<EtiquetaLiberacaoInfoDto> GetEtiquetaAsync(int idLote, int etq, int? idProduto, CancellationToken ct)
        {
            if (idLote <= 0) throw new InvalidOperationException("Lote inválido.");
            if (etq <= 0) throw new InvalidOperationException("Etiqueta inválida.");
            if (idProduto.HasValue && idProduto.Value <= 0) throw new InvalidOperationException("Produto inválido.");
            return _repo.GetEtiquetaAsync(idLote, etq, idProduto, ct);
        }

        public Task<SeparacaoConfirmarResponseDto> ConfirmarAsync(SeparacaoConfirmarRequestDto dto, CancellationToken ct)
        {
            if (dto?.Linhas is null || dto.Linhas.Count == 0)
                throw new InvalidOperationException("Informe ao menos uma linha para separar.");
            if (dto.Linhas.Any(l => l is null))
                throw new InvalidOperationException("Linha inválida.");
            if (dto.Linhas.GroupBy(l => l.IdConsumolote).Any(g => g.Count() > 1))
                throw new InvalidOperationException("Há linhas repetidas na separação.");

            return _repo.ConfirmarAsync(dto, _currentUser.GetUsuarioLogadoId().ToString(), ct);
        }

        public Task<SeparacaoEstornarResponseDto> EstornarAsync(SeparacaoEstornarRequestDto dto, CancellationToken ct)
        {
            if (dto is null || dto.IdConsumolote <= 0)
                throw new InvalidOperationException("Liberação inválida.");
            return _repo.EstornarAsync(dto.IdConsumolote, ct);
        }

        public async Task<byte[]?> GerarPdfEtiquetasAsync(IReadOnlyCollection<EtiquetaRefDto>? etiquetas, CancellationToken ct)
        {
            if (etiquetas is null || etiquetas.Count == 0)
                throw new InvalidOperationException("Informe ao menos uma etiqueta.");
            if (etiquetas.Count > MaxEtiquetasPdf)
                throw new InvalidOperationException($"Máximo de {MaxEtiquetasPdf} etiquetas por chamada.");
            if (etiquetas.Any(x => x.IdLote <= 0 || x.Etq <= 0))
                throw new InvalidOperationException("Lote e etiqueta devem ser maiores que zero.");

            var refs = etiquetas.Select(x => (x.IdLote, x.Etq)).Distinct().ToList();
            var saldos = await _repo.GetSaldosAsync(refs, ct);

            var itens = saldos
                .Where(s => s.Saldo > 0)
                .Select(s => new EtiquetaImpressao(s.IdLote.ToString(), s.ProdutoCodigo, s.ProdutoDescricao, s.Etq, s.Saldo))
                .ToList();
            if (itens.Count == 0) return null;

            var empresa = await _empresaRepo.GetAsync(null, ct);
            if (empresa is null)
                throw new InvalidOperationException("Empresa não cadastrada. Cadastre a empresa para gerar as etiquetas.");

            return _recebimento.GerarPdfEtiquetas(empresa.NomeFantasia, itens);
        }
    }
}
