using AutoMapper;
using GrupoTecnofix_Api.BLL.Financeiro;
using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.TituloPagar;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;

namespace GrupoTecnofix_Api.BLL.Services
{
    public class TitulosPagarService : ITitulosPagarService
    {
        private const int MaxLote = 500;
        private const int MaxParcelas = 60;

        private readonly ITitulosPagarRepository _repo;
        private readonly ICurrentUserService _currentUser;
        private readonly IMapper _mapper;

        public TitulosPagarService(ITitulosPagarRepository repo, ICurrentUserService currentUser, IMapper mapper)
        {
            _repo = repo;
            _currentUser = currentUser;
            _mapper = mapper;
        }

        private static DateOnly Hoje => DateOnly.FromDateTime(DateTime.Today);

        private static (int page, int pageSize) Normalizar(int page, int pageSize)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 200) pageSize = 200;
            return (page, pageSize);
        }

        private static TituloPagarFiltro Preparar(TituloPagarFiltro? f)
        {
            f ??= new TituloPagarFiltro();
            f.Hoje = Hoje;
            if (f.AVencerDias is < 0) throw new BadRequestException("aVencer deve ser maior ou igual a zero.");
            return f;
        }

        // ---------------- consultas ----------------

        public Task<PagedResult<TituloPagarListDto>> GetPagedAsync(int page, int pageSize, TituloPagarFiltro filtro, CancellationToken ct)
        {
            (page, pageSize) = Normalizar(page, pageSize);
            return _repo.GetListPagedAsync(page, pageSize, Preparar(filtro), ct);
        }

        public async Task<TituloPagarDetalheDto> GetByIdAsync(int id, CancellationToken ct)
            => await _repo.GetDetalheAsync(id, ct) ?? throw new KeyNotFoundException("Título não encontrado.");

        public Task<PagedResult<ParcelaPagarListDto>> GetParcelasPagedAsync(int page, int pageSize, TituloPagarFiltro filtro, CancellationToken ct)
        {
            (page, pageSize) = Normalizar(page, pageSize);
            return _repo.GetParcelasPagedAsync(page, pageSize, Preparar(filtro), ct);
        }

        public Task<List<BaixaPagarItemDto>> GetBaixasAsync(int idParcela, CancellationToken ct)
            => _repo.GetBaixasDaParcelaAsync(idParcela, ct);

        public async Task<byte[]> ExportListToExcelAsync(TituloPagarFiltro filtro, CancellationToken ct)
        {
            var list = await _repo.GetListExcelAsync(Preparar(filtro), ct);
            return await Task.Run(() => Helpers.ExcelExporter.ExportToExcel(list, "titulos-pagar"), ct);
        }

        // ---------------- CRUD ----------------

        public async Task<int> CreateAsync(TituloPagarCreateDto dto, CancellationToken ct)
        {
            if (dto.ValorTotal <= 0) throw new BadRequestException("ValorTotal deve ser maior que zero.");
            ValidarEscala(dto.ValorTotal, "ValorTotal");

            var formas = (dto.Parcelas != null ? 1 : 0) + (dto.Geracao != null ? 1 : 0) + (dto.Condicao != null ? 1 : 0);
            if (formas != 1)
                throw new BadRequestException("Informe exatamente uma forma de parcelamento: Parcelas, Geracao ou Condicao.");

            if (!await _repo.FornecedorExisteAsync(dto.IdFornecedor, ct))
                throw new BadRequestException("Fornecedor não encontrado.");
            if (!await _repo.EmpresaExisteAsync(dto.IdEmpresa, ct))
                throw new BadRequestException("Empresa não encontrada.");
            await ValidarClassificacaoAsync(dto.IdPlanoConta, dto.IdTipoPagamento, ct);

            var parcelas = await MontarParcelasAsync(dto, ct);
            if (parcelas.Count < 1 || parcelas.Count > MaxParcelas)
                throw new BadRequestException($"Informe de 1 a {MaxParcelas} parcelas.");
            if (parcelas.Any(p => p.Valor <= 0))
                throw new BadRequestException("O valor de cada parcela deve ser maior que zero.");
            foreach (var p in parcelas) ValidarEscala(p.Valor, "Valor da parcela");
            if (parcelas.Sum(p => p.Valor) != dto.ValorTotal)
                throw new BadRequestException("A soma das parcelas deve ser igual ao ValorTotal.");

            var titulo = _mapper.Map<TituloPagar>(dto);
            titulo.Status = "ABERTO";
            titulo.EnsureCreationAudit(_currentUser);

            byte n = 0;
            foreach (var (venc, valor) in parcelas)
            {
                n++;
                var parcela = new ParcelaPagar { Numero = n, Vencimento = venc, Valor = valor, Saldo = valor, Status = "ABERTA" };
                parcela.EnsureCreationAudit(_currentUser);
                titulo.ParcelaPagars.Add(parcela);
            }

            await _repo.AddTituloAsync(titulo, ct);
            await _repo.SaveAsync(ct);
            return titulo.IdTituloPagar;
        }

        private async Task<List<(DateOnly Vencimento, decimal Valor)>> MontarParcelasAsync(TituloPagarCreateDto dto, CancellationToken ct)
        {
            if (dto.Parcelas != null)
                return dto.Parcelas.Select(p => (p.Vencimento, p.Valor)).ToList();

            if (dto.Geracao != null)
            {
                var g = dto.Geracao;
                if (g.Quantidade < 1 || g.Quantidade > MaxParcelas)
                    throw new BadRequestException($"Quantidade deve estar entre 1 e {MaxParcelas}.");
                if (g.IntervaloDias < 1 || g.IntervaloDias > 365)
                    throw new BadRequestException("IntervaloDias deve estar entre 1 e 365.");
                if (g.PrimeiroVencimento == default)
                    throw new BadRequestException("PrimeiroVencimento é obrigatório.");
                var n = g.Quantidade;
                var baseValor = Math.Floor(dto.ValorTotal / n * 100) / 100;
                var lista = new List<(DateOnly, decimal)>(n);
                decimal acumulado = 0;
                for (var i = 0; i < n; i++)
                {
                    var valor = i == n - 1 ? dto.ValorTotal - acumulado : baseValor;
                    acumulado += valor;
                    lista.Add((g.PrimeiroVencimento.AddDays(i * g.IntervaloDias), valor));
                }
                return lista;
            }

            var cond = await _repo.GetCondicaoAsync(dto.Condicao!.IdCondicaoPagamento, ct)
                ?? throw new BadRequestException("Condição de pagamento não encontrada.");
            try
            {
                return ParcelaCalculator.Calcular(new ParcelaInput(
                        dto.ValorTotal, dto.DataEmissao,
                        new[] { cond.Venc01, cond.Venc02, cond.Venc03, cond.Venc04, cond.Venc05, cond.Venc06 },
                        string.Equals(cond.Forames?.Trim(), "S", StringComparison.OrdinalIgnoreCase),
                        null))
                    .Select(c => (c.Vencimento, c.Valor)).ToList();
            }
            catch (ArgumentException ex)
            {
                throw new BadRequestException($"Condição de pagamento inválida: {ex.Message}");
            }
        }

        private async Task ValidarClassificacaoAsync(int? idPlano, int? idTipo, CancellationToken ct)
        {
            if (idPlano.HasValue)
            {
                if (!await _repo.PlanoContaExisteAsync(idPlano.Value, ct))
                    throw new BadRequestException("Plano de contas não encontrado.");
                if (!await _repo.PlanoContaAtivoAsync(idPlano.Value, ct))
                    throw new BadRequestException("Plano de contas inativo.");
            }
            if (idTipo.HasValue && !await _repo.TipoPagamentoExisteAsync(idTipo.Value, ct))
                throw new BadRequestException("Tipo de pagamento não encontrado.");
        }

        public async Task UpdateAsync(int id, TituloPagarUpdateDto dto, CancellationToken ct)
        {
            var titulo = await _repo.GetTituloAsync(id, ct)
                ?? throw new KeyNotFoundException("Título não encontrado.");
            if (titulo.Status == "CANCELADO")
                throw new ConflictException("Título cancelado não pode ser alterado.");

            // Valida classificacao apenas quando muda (um plano ja inativado pode permanecer).
            await ValidarClassificacaoAsync(dto.IdPlanoConta != titulo.IdPlanoConta ? dto.IdPlanoConta : null,
                dto.IdTipoPagamento != titulo.IdTipoPagamento ? dto.IdTipoPagamento : null, ct);

            // Edicao bloqueada se pago (regra legada): checa tudo antes de alterar qualquer coisa.
            var alvos = new List<(ParcelaPagar parcela, DateOnly venc)>();
            foreach (var u in dto.Parcelas ?? new())
            {
                var parcela = titulo.ParcelaPagars.FirstOrDefault(p => p.IdParcelaPagar == u.IdParcelaPagar)
                    ?? throw new BadRequestException($"Parcela {u.IdParcelaPagar} não pertence ao título.");
                if (parcela.Status is "PAGA" or "CANCELADA" || await _repo.ParcelaTemPagamentoAsync(parcela.IdParcelaPagar, ct))
                    throw new ConflictException($"Parcela {parcela.IdParcelaPagar} não pode ser alterada (possui pagamento ou está {parcela.Status}).");
                if (u.Vencimento < titulo.DataEmissao)
                    throw new BadRequestException("Vencimento não pode ser anterior à data de emissão do título.");
                alvos.Add((parcela, u.Vencimento));
            }

            titulo.NumeroDocumento = dto.NumeroDocumento;
            titulo.DocPagamento = dto.DocPagamento;
            titulo.Observacao = dto.Observacao;
            titulo.IdPlanoConta = dto.IdPlanoConta;
            titulo.IdTipoPagamento = dto.IdTipoPagamento;
            titulo.ForaDoFluxo = dto.ForaDoFluxo;
            titulo.EnsureUpdateAudit(_currentUser);

            foreach (var (parcela, venc) in alvos)
            {
                parcela.Vencimento = venc;
                parcela.EnsureUpdateAudit(_currentUser);
            }
            await _repo.SaveAsync(ct);
        }

        public async Task CancelAsync(int id, CancellationToken ct)
        {
            var titulo = await _repo.GetTituloAsync(id, ct)
                ?? throw new KeyNotFoundException("Título não encontrado.");
            if (titulo.Status == "CANCELADO") return;
            if (await _repo.TemPagamentoAsync(id, ct))
                throw new ConflictException("Título possui baixas; estorne os pagamentos antes de cancelar.");

            titulo.Status = "CANCELADO";
            titulo.EnsureUpdateAudit(_currentUser);
            foreach (var p in titulo.ParcelaPagars)
            {
                p.Status = "CANCELADA";
                p.EnsureUpdateAudit(_currentUser);
            }
            await _repo.SaveAsync(ct);
        }

        // ---------------- Baixa / estorno ----------------

        public async Task BaixarAsync(int idParcela, BaixaPagarDto dto, CancellationToken ct = default)
        {
            if (dto.ValorPago <= 0 || dto.Juros < 0 || dto.Desconto < 0)
                throw new BadRequestException("ValorPago deve ser maior que zero; Juros e Desconto não podem ser negativos.");
            ValidarEscala(dto.ValorPago, "ValorPago");
            ValidarEscala(dto.Juros, "Juros");
            ValidarEscala(dto.Desconto, "Desconto");
            ValidarDataPagamento(dto.DataPagamento);

            var parcela = await _repo.GetParcelaAsync(idParcela, ct)
                ?? throw new KeyNotFoundException("Parcela não encontrada.");
            ValidarBaixavel(parcela);

            var principal = dto.ValorPago - dto.Juros + dto.Desconto;
            if (principal <= 0)
                throw new BadRequestException("Valor principal (pago - juros + desconto) deve ser maior que zero.");
            if (principal > parcela.Saldo)
                throw new BadRequestException($"Valor principal ({principal:N2}) excede o saldo da parcela ({parcela.Saldo:N2}).");

            var agora = DateTime.Now;
            var idTitulo = parcela.IdTituloPagar;
            // Retry-safe: reset do tracking; parcela recarregada apos o lock e checagens de status/saldo reavaliadas sobre o estado fresco.
            await _repo.ExecuteInTransactionAsync(async () =>
            {
                _repo.ResetTracking();
                await _repo.LockTitulosAsync(new[] { idTitulo }, ct);
                var atual = await _repo.GetParcelaAsync(idParcela, ct)
                    ?? throw new KeyNotFoundException("Parcela não encontrada.");
                ValidarBaixavel(atual);
                if (principal > atual.Saldo)
                    throw new BadRequestException($"Valor principal ({principal:N2}) excede o saldo da parcela ({atual.Saldo:N2}).");
                await Aplicar(atual, dto.ValorPago, dto.Juros, dto.Desconto, dto.DataPagamento, "MANUAL", dto.Motivo, agora, ct);
                await RecalcularTituloAsync(idTitulo, ct);
                await _repo.SaveAsync(ct);
            }, ct);
        }

        public async Task BaixarLoteAsync(IEnumerable<int> idsParcela, DateOnly dataPagamento, int? idContaBancaria, CancellationToken ct = default)
        {
            var ids = (idsParcela ?? Enumerable.Empty<int>()).Distinct().ToList();
            if (ids.Count == 0) throw new BadRequestException("Informe ao menos uma parcela.");
            if (ids.Count > MaxLote) throw new BadRequestException($"Máximo de {MaxLote} parcelas por lote.");
            ValidarDataPagamento(dataPagamento);
            if (idContaBancaria.HasValue && !await _repo.ContaBancariaExisteAsync(idContaBancaria.Value, ct))
                throw new BadRequestException("Conta bancária não encontrada.");

            var parcelas = await _repo.GetParcelasByIdsAsync(ids, ct);

            var faltando = ids.Except(parcelas.Select(p => p.IdParcelaPagar)).ToList();
            if (faltando.Count > 0)
                throw new KeyNotFoundException($"Parcelas não encontradas: {string.Join(", ", faltando)}.");

            var invalidas = parcelas.Where(p => p.Status is "PAGA" or "CANCELADA" || p.Saldo <= 0).Select(p => p.IdParcelaPagar).ToList();
            if (invalidas.Count > 0)
                throw new ConflictException($"Parcelas já pagas ou canceladas: {string.Join(", ", invalidas)}. Nenhuma baixa foi aplicada.");

            var agora = DateTime.Now;
            var idsTitulos = parcelas.Select(p => p.IdTituloPagar).Distinct().ToList();
            // Retry-safe: reset do tracking e parcelas recarregadas/revalidadas dentro do delegate (apos o lock dos titulos).
            await _repo.ExecuteInTransactionAsync(async () =>
            {
                _repo.ResetTracking();
                await _repo.LockTitulosAsync(idsTitulos, ct);
                var atuais = await _repo.GetParcelasByIdsAsync(ids, ct);
                var faltandoAgora = ids.Except(atuais.Select(p => p.IdParcelaPagar)).ToList();
                if (faltandoAgora.Count > 0)
                    throw new KeyNotFoundException($"Parcelas não encontradas: {string.Join(", ", faltandoAgora)}.");
                var invalidasAgora = atuais.Where(p => p.Status is "PAGA" or "CANCELADA" || p.Saldo <= 0).Select(p => p.IdParcelaPagar).ToList();
                if (invalidasAgora.Count > 0)
                    throw new ConflictException($"Parcelas já pagas ou canceladas: {string.Join(", ", invalidasAgora)}. Nenhuma baixa foi aplicada.");
                foreach (var p in atuais)
                {
                    if (idContaBancaria.HasValue) p.IdContaBancaria = idContaBancaria;
                    await Aplicar(p, p.Saldo, 0m, 0m, dataPagamento, "LOTE", null, agora, ct);
                }
                foreach (var idTitulo in atuais.Select(p => p.IdTituloPagar).Distinct())
                    await RecalcularTituloAsync(idTitulo, ct);
                await _repo.SaveAsync(ct);
            }, ct);
        }

        public async Task EstornarAsync(int idBaixa, string motivo, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(motivo))
                throw new BadRequestException("Motivo do estorno é obrigatório.");
            if (motivo.Trim().Length > 255)
                throw new BadRequestException("Motivo deve ter no máximo 255 caracteres.");

            var baixa = await _repo.GetBaixaAsync(idBaixa, ct)
                ?? throw new KeyNotFoundException("Baixa não encontrada.");
            if (baixa.Tipo != "PAGAMENTO")
                throw new BadRequestException("Somente lançamentos do tipo PAGAMENTO podem ser estornados.");
            if (await _repo.ExisteEstornoAsync(idBaixa, ct))
                throw new ConflictException("Baixa já estornada.");

            var parcelaPre = await _repo.GetParcelaAsync(baixa.IdParcelaPagar, ct)
                ?? throw new KeyNotFoundException("Parcela não encontrada.");
            if (parcelaPre.Status == "CANCELADA")
                throw new ConflictException("Parcela cancelada não admite estorno.");

            var agora = DateTime.Now;
            var idTitulo = parcelaPre.IdTituloPagar;
            // Retry-safe: tudo (baixa, estorno ja existente, parcela, saldo, operacao) e relido dentro do delegate, apos o lock.
            await _repo.ExecuteInTransactionAsync(async () =>
            {
                _repo.ResetTracking();
                await _repo.LockTitulosAsync(new[] { idTitulo }, ct);

                var baixaAtual = await _repo.GetBaixaAsync(idBaixa, ct)
                    ?? throw new KeyNotFoundException("Baixa não encontrada.");
                if (await _repo.ExisteEstornoAsync(idBaixa, ct))
                    throw new ConflictException("Baixa já estornada.");
                var parcela = await _repo.GetParcelaAsync(baixaAtual.IdParcelaPagar, ct)
                    ?? throw new KeyNotFoundException("Parcela não encontrada.");
                if (parcela.Status == "CANCELADA")
                    throw new ConflictException("Parcela cancelada não admite estorno.");

                var operacao = await _repo.GetBaixasDaOperacaoAsync(baixaAtual.IdParcelaPagar, baixaAtual.DataBaixa, ct);
                var juros = operacao.Where(b => b.Tipo == "JUROS").Sum(b => b.Valor);
                var desconto = operacao.Where(b => b.Tipo == "DESCONTO").Sum(b => b.Valor);
                var principal = baixaAtual.Valor - juros + desconto;

                if (parcela.Saldo + principal > parcela.Valor)
                    throw new ConflictException("Estorno inconsistente: o saldo restaurado excederia o valor da parcela.");

                var estorno = new BaixaPagar
                {
                    IdParcelaPagar = parcela.IdParcelaPagar,
                    Tipo = "ESTORNO",
                    Valor = principal,
                    DataPagamento = DateOnly.FromDateTime(agora),
                    DataBaixa = agora,
                    IdUsuario = _currentUser.GetUsuarioLogadoId(),
                    Origem = "MANUAL",
                    Motivo = motivo.Trim(),
                    IdBaixaEstornada = idBaixa
                };
                estorno.EnsureCreationAudit(_currentUser);
                await _repo.AddBaixasAsync(new[] { estorno }, ct);

                parcela.Saldo += principal;
                parcela.Status = parcela.Saldo == parcela.Valor ? "ABERTA" : "PARCIAL";
                parcela.EnsureUpdateAudit(_currentUser);

                await RecalcularTituloAsync(parcela.IdTituloPagar, ct);
                await _repo.SaveAsync(ct);
            }, ct);
        }

        // ---------------- helpers ----------------

        private static void ValidarEscala(decimal valor, string nome)
        {
            if (decimal.Round(valor, 2) != valor)
                throw new BadRequestException($"{nome} deve ter no máximo 2 casas decimais.");
        }

        private static void ValidarDataPagamento(DateOnly data)
        {
            if (data == default)
                throw new BadRequestException("DataPagamento é obrigatória.");
            if (data > Hoje)
                throw new BadRequestException("DataPagamento não pode ser futura.");
        }

        private static void ValidarBaixavel(ParcelaPagar p)
        {
            if (p.Status is "PAGA" or "CANCELADA" || p.Saldo <= 0)
                throw new ConflictException($"Parcela {p.IdParcelaPagar} não aceita baixa (status {p.Status}).");
        }

        private async Task Aplicar(ParcelaPagar parcela, decimal valorPago, decimal juros, decimal desconto,
            DateOnly dataPagamento, string origem, string? motivo, DateTime dataBaixa, CancellationToken ct)
        {
            var usuario = _currentUser.GetUsuarioLogadoId();
            BaixaPagar Nova(string tipo, decimal valor) => new()
            {
                IdParcelaPagar = parcela.IdParcelaPagar,
                Tipo = tipo,
                Valor = valor,
                DataPagamento = dataPagamento,
                DataBaixa = dataBaixa,
                IdUsuario = usuario,
                Origem = origem,
                Motivo = motivo
            };

            var linhas = new List<BaixaPagar> { Nova("PAGAMENTO", valorPago) };
            if (juros > 0) linhas.Add(Nova("JUROS", juros));
            if (desconto > 0) linhas.Add(Nova("DESCONTO", desconto));
            foreach (var l in linhas) l.EnsureCreationAudit(_currentUser);
            await _repo.AddBaixasAsync(linhas, ct);

            parcela.Saldo -= valorPago - juros + desconto;
            parcela.Status = parcela.Saldo <= 0 ? "PAGA" : "PARCIAL";
            parcela.EnsureUpdateAudit(_currentUser);
        }

        // Status do titulo derivado das parcelas irmas; o titulo e travado (UPDLOCK) antes da leitura (ver Task 5).
        private async Task RecalcularTituloAsync(int idTitulo, CancellationToken ct)
        {
            var titulo = await _repo.GetTituloByIdSimplesAsync(idTitulo, ct);
            if (titulo == null) return;
            var parcelas = (await _repo.GetParcelasDoTituloAsync(idTitulo, ct)).Where(p => p.Status != "CANCELADA").ToList();

            titulo.Status = parcelas.Count == 0 ? "CANCELADO"
                : parcelas.All(p => p.Status == "PAGA") ? "PAGO"
                : parcelas.Any(p => p.Status == "PAGA" || p.Status == "PARCIAL" || p.Saldo < p.Valor) ? "PARCIAL"
                : "ABERTO";
            titulo.EnsureUpdateAudit(_currentUser);
        }
    }
}
