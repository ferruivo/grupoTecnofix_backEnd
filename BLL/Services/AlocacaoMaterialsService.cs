using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Data.Repositories;
using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.Estoque;
using GrupoTecnofix_Api.Models;

namespace GrupoTecnofix_Api.BLL.Services
{
    public class AlocacaoMaterialsService : IAlocacaoMaterialsService
    {
        private readonly IAlocacaoMaterialsRepository _repo;
        private readonly IRecebimentoRepository _recebimentoRepo;

        private readonly IPrateleirasRepository _prateleiraRepo;

        public AlocacaoMaterialsService(IAlocacaoMaterialsRepository repo, IRecebimentoRepository recebimentoRepo, IPrateleirasRepository prateleiraRepo)
        {
            _repo = repo;
            _recebimentoRepo = recebimentoRepo;
            _prateleiraRepo = prateleiraRepo;
        }

        public async Task<PagedResult<AlocacaoMaterialListDto>> GetPagedAsync(int page, int pageSize, int idLote, CancellationToken ct)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 200) pageSize = 200;

            var lista = await _repo.GetListPagedAsync(page, pageSize, idLote, ct);
            lista.TotalItems = Convert.ToInt32(await _recebimentoRepo.CountByLoteAsync(idLote, ct));


            return  lista;
        }

        public async Task<List<AlocacaoMaterialListDto>> SalvarAlocacoesAsync(AlocacaoMaterialSalvarDto dto, CancellationToken ct)
        {
            if (dto.IdLote <= 0)
                throw new InvalidOperationException("Lote inválido.");

            if (dto.Alocacoes == null || dto.Alocacoes.Count == 0)
                throw new InvalidOperationException("Informe ao menos uma alocação.");

            // Lança KeyNotFoundException("Lote não encontrado.") se não existir
            var lote = await _recebimentoRepo.GetLoteEtiquetaByIdAsync(dto.IdLote, ct);

            var etiquetasVistas = new HashSet<int>();
            var prateleirasValidas = new HashSet<int>();
            decimal soma = 0;

            // Nº de etiquetas do lote; só valida se o fator de embalagem for válido (legado pode ter 0)
            decimal? totalEtiquetas = lote.Fator > 0 && lote.QuantidadeTotal > 0
                ? Math.Ceiling(lote.QuantidadeTotal / Math.Min(lote.Fator, 9999))
                : null;

            foreach (var item in dto.Alocacoes)
            {
                if (item.Etq <= 0)
                    throw new InvalidOperationException("A etiqueta deve ser maior que zero.");

                if (totalEtiquetas.HasValue && item.Etq > totalEtiquetas.Value)
                    throw new InvalidOperationException($"A etiqueta {item.Etq} não existe no lote (total de {totalEtiquetas.Value:0} etiquetas).");

                if (!etiquetasVistas.Add(item.Etq))
                    throw new InvalidOperationException($"A etiqueta {item.Etq} está repetida.");

                if (item.Qtd <= 0)
                    throw new InvalidOperationException("A quantidade deve ser maior que zero.");

                if (item.IdPrateleira <= 0)
                    throw new InvalidOperationException($"Prateleira {item.IdPrateleira} não encontrada.");

                if (!prateleirasValidas.Contains(item.IdPrateleira))
                {
                    var prateleira = await _prateleiraRepo.GetByIdAsync(item.IdPrateleira, ct);
                    if (prateleira == null)
                        throw new InvalidOperationException($"Prateleira {item.IdPrateleira} não encontrada.");
                    prateleirasValidas.Add(item.IdPrateleira);
                }

                soma += item.Qtd;
            }

            var disponivel = lote.QuantidadeTotal - lote.QuantidadeUtilizada;
            if (soma > disponivel)
                throw new InvalidOperationException($"Total alocado ({soma:0.####}) ultrapassa a quantidade disponível do lote ({disponivel:0.####}).");

            var todas = await _repo.GetByLoteAsync(dto.IdLote, ct);

            // Etiquetas totalmente consumidas (Qtd = 0) ficam preservadas (necessárias ao estorno) e fora desta operação.
            var consumidas = todas.Where(x => x.Qtd <= 0).Select(x => x.Etq).ToHashSet();
            foreach (var item in dto.Alocacoes)
            {
                if (consumidas.Contains(item.Etq))
                    throw new InvalidOperationException($"A etiqueta {item.Etq} foi totalmente consumida por liberação; estorne antes de realocar.");
            }
            var atuais = todas.Where(x => x.Qtd > 0).ToList();

            foreach (var item in dto.Alocacoes)
            {
                var existente = atuais.FirstOrDefault(x => x.Etq == item.Etq);

                if (existente == null)
                {
                    var nova = new AlocacaoMaterial
                    {
                        IdLote = dto.IdLote,
                        Etq = item.Etq,
                        IdPrateleira = item.IdPrateleira.ToString(),
                        Qtd = item.Qtd,
                        //Reservado = item.Reservado,
                        DataAlocacao = item.DataAlocacao ?? DateTime.Now
                    };

                    await _repo.AddAsync(nova, ct);
                    continue;
                }

                existente.IdPrateleira = item.IdPrateleira.ToString();
                existente.Qtd = item.Qtd;
                //existente.Reservado = item.Reservado;
                existente.DataAlocacao = item.DataAlocacao ?? existente.DataAlocacao ?? DateTime.Now;
            }

            var etiquetasRecebidas = dto.Alocacoes.Select(x => x.Etq).ToHashSet();

            var paraRemover = atuais
                .Where(x => !etiquetasRecebidas.Contains(x.Etq))
                .ToList();

            foreach (var item in paraRemover)
                _repo.Remove(item);

            await _repo.SaveAsync(ct);

            var atualizadas = await _repo.GetByLoteAsync(dto.IdLote, ct);

            return atualizadas
                .Where(x => x.Qtd > 0)
                .OrderBy(x => x.Etq)
                .Select(x => new AlocacaoMaterialListDto
                {
                    IdAlocacaoMaterial = x.IdAlocacaoMaterial,
                    IdLote = x.IdLote,
                    Etq = x.Etq,
                    IdPrateleira = Convert.ToInt32(x.IdPrateleira),
                    Qtd = x.Qtd,
                    Reservado = 0,
                    DataAlocacao = x.DataAlocacao
                })
                .ToList();
        }
    }
}