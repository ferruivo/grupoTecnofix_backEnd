using AutoMapper;
using GrupoTecnofix_Api.BLL.Financeiro;
using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.TituloReceber;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;

namespace GrupoTecnofix_Api.BLL.Services
{
    public class TitulosReceberService : ITitulosReceberService
    {
        private readonly ITitulosReceberRepository _repo;
        private readonly IContasBancariasService _contas;
        private readonly ICurrentUserService _currentUser;
        private readonly IMapper _mapper;

        public TitulosReceberService(ITitulosReceberRepository repo, IContasBancariasService contas,
            ICurrentUserService currentUser, IMapper mapper)
        {
            _repo = repo;
            _contas = contas;
            _currentUser = currentUser;
            _mapper = mapper;
        }

        private static (int page, int pageSize) Normalizar(int page, int pageSize)
        {
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 20;
            if (pageSize > 200) pageSize = 200;
            return (page, pageSize);
        }

        public Task<PagedResult<TituloReceberListDto>> GetPagedAsync(int page, int pageSize, string? search, string? status, CancellationToken ct)
        {
            (page, pageSize) = Normalizar(page, pageSize);
            return _repo.GetListPagedAsync(page, pageSize, search, status, ct);
        }

        public async Task<TituloReceberDetalheDto> GetByIdAsync(int id, CancellationToken ct)
            => await _repo.GetDetalheAsync(id, ct) ?? throw new KeyNotFoundException("Título não encontrado.");

        public Task<PagedResult<ParcelaReceberListDto>> GetParcelasPagedAsync(int page, int pageSize, int? idCliente, string? status, DateOnly? vencimentoDe, DateOnly? vencimentoAte, CancellationToken ct)
        {
            (page, pageSize) = Normalizar(page, pageSize);
            return _repo.GetParcelasPagedAsync(page, pageSize, idCliente, status, vencimentoDe, vencimentoAte, ct);
        }

        public Task<List<BaixaReceberItemDto>> GetBaixasAsync(int idParcela, CancellationToken ct)
            => _repo.GetBaixasDaParcelaAsync(idParcela, ct);

        public async Task<byte[]> ExportListToExcelAsync(string? search, string? status, CancellationToken ct)
        {
            var list = await _repo.GetListExcelAsync(search, status, ct);
            return await Task.Run(() => Helpers.ExcelExporter.ExportToExcel(list, "titulos-receber"), ct);
        }

        // ---------------- CRUD de titulo (manual) ----------------

        public async Task<int> CreateAsync(TituloReceberCreateDto dto, CancellationToken ct)
        {
            if (dto.Parcelas == null || dto.Parcelas.Count < 1 || dto.Parcelas.Count > 6)
                throw new BadRequestException("Informe de 1 a 6 parcelas.");
            if (dto.Parcelas.Any(p => p.Valor <= 0))
                throw new BadRequestException("O valor de cada parcela deve ser maior que zero.");
            foreach (var p in dto.Parcelas) ValidarEscala(p.Valor, "Valor da parcela");
            if (!await _repo.ClienteExisteAsync(dto.IdCliente, ct))
                throw new BadRequestException("Cliente não encontrado.");
            if (!await _repo.EmpresaExisteAsync(dto.IdEmpresa, ct))
                throw new BadRequestException("Empresa não encontrada.");

            var titulo = _mapper.Map<TituloReceber>(dto);
            titulo.IdNotaFiscal = null;
            titulo.Status = "ABERTO";
            titulo.ValorTotal = dto.Parcelas.Sum(p => p.Valor);
            titulo.EnsureCreationAudit(_currentUser);

            var guid = Guid.NewGuid();
            byte n = 0;
            foreach (var p in dto.Parcelas)
            {
                n++;
                var parcela = new ParcelaReceber
                {
                    Numero = n,
                    Desdobramento = ((char)('A' + n - 1)).ToString(),
                    VencimentoOriginal = p.Vencimento,
                    ValorOriginal = p.Valor,
                    Saldo = p.Valor,
                    Status = "ABERTA",
                    ChaveIdempotencia = $"MAN:{guid}:{n}"
                };
                parcela.EnsureCreationAudit(_currentUser);
                titulo.ParcelaRecebers.Add(parcela);
            }

            await _repo.AddTituloAsync(titulo, ct);
            await _repo.SaveAsync(ct);
            return titulo.IdTituloReceber;
        }

        public async Task UpdateAsync(int id, TituloReceberUpdateDto dto, CancellationToken ct)
        {
            var titulo = await _repo.GetTituloAsync(id, ct)
                ?? throw new KeyNotFoundException("Título não encontrado.");
            if (titulo.Status == "CANCELADO")
                throw new ConflictException("Título cancelado não pode ser alterado.");

            titulo.NumeroDocumento = dto.NumeroDocumento;
            titulo.Observacao = dto.Observacao;
            titulo.EnsureUpdateAudit(_currentUser);

            foreach (var u in dto.Parcelas ?? new())
            {
                var parcela = titulo.ParcelaRecebers.FirstOrDefault(p => p.IdParcelaReceber == u.IdParcelaReceber)
                    ?? throw new BadRequestException($"Parcela {u.IdParcelaReceber} não pertence ao título.");
                if (parcela.Status is "PAGA" or "CANCELADA")
                    throw new ConflictException($"Parcela {parcela.IdParcelaReceber} não pode ser alterada ({parcela.Status}).");
                if (u.VencimentoAcordado.HasValue && u.VencimentoAcordado.Value < titulo.DataEmissao)
                    throw new BadRequestException("VencimentoAcordado não pode ser anterior à data de emissão do título.");
                parcela.VencimentoAcordado = u.VencimentoAcordado;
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
            foreach (var p in titulo.ParcelaRecebers)
            {
                p.Status = "CANCELADA";
                p.EnsureUpdateAudit(_currentUser);
            }
            await _repo.SaveAsync(ct);
        }

        // ---------------- Baixa / estorno ----------------

        public async Task BaixarAsync(int idParcela, BaixaReceberDto dto, CancellationToken ct = default)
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
            var idTitulo = parcela.IdTituloReceber;
            // O delegate pode ser reexecutado pela estrategia de retry: reset do tracking, e a parcela e RECARREGADA (apos o lock)
            // com as checagens de status/saldo reavaliadas sobre o estado fresco; nada rastreado e reaproveitado entre tentativas.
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

        /// <summary>
        /// Baixa vinda do retorno bancario, pelo MESMO caminho (Aplicar) da baixa manual. Sem transacao e sem SaveChanges:
        /// o chamador (RetornosService) abre a transacao externa, trava os titulos, chama RecalcularTitulosAsync e salva.
        /// Devolve null se aplicou; senao o motivo da divergencia (nunca lanca por regra de negocio).
        /// </summary>
        public async Task<string?> BaixarPorRetornoAsync(ParcelaReceber parcela, Retorno retorno, decimal valorPago, decimal juros, decimal desconto,
            DateOnly dataPagamento, DateTime dataBaixa, CancellationToken ct = default)
        {
            if (parcela.Status is "PAGA" or "CANCELADA" || parcela.Saldo <= 0)
                return $"Parcela não aceita baixa (status {parcela.Status}).";
            if (valorPago <= 0 || juros < 0 || desconto < 0)
                return "Valor pago deve ser maior que zero; juros e desconto não podem ser negativos.";
            if (decimal.Round(valorPago, 2) != valorPago || decimal.Round(juros, 2) != juros || decimal.Round(desconto, 2) != desconto)
                return "Valores com mais de 2 casas decimais.";
            if (dataPagamento == default) return "Data de pagamento ausente.";
            if (dataPagamento > DateOnly.FromDateTime(DateTime.Today))
                return $"Data de pagamento futura ({dataPagamento:dd/MM/yyyy}).";

            var principal = valorPago - juros + desconto;
            if (principal <= 0)
                return $"Valor principal ({principal:N2} = pago {valorPago:N2} - juros {juros:N2} + desconto {desconto:N2}) deve ser maior que zero.";
            if (principal > parcela.Saldo)
                return $"Valor principal ({principal:N2} = pago {valorPago:N2} - juros {juros:N2} + desconto {desconto:N2}) excede o saldo da parcela ({parcela.Saldo:N2}).";

            await Aplicar(parcela, valorPago, juros, desconto, dataPagamento, "RETORNO", null, dataBaixa, ct, retorno);
            return null;
        }

        /// <summary>Recalcula o status dos titulos informados (chamar dentro da transacao, com os titulos ja travados).</summary>
        public async Task RecalcularTitulosAsync(IEnumerable<int> idsTitulo, CancellationToken ct = default)
        {
            foreach (var id in idsTitulo.Distinct().OrderBy(i => i))
                await RecalcularTituloAsync(id, ct);
        }

        public async Task BaixarLoteAsync(IEnumerable<int> idsParcela, DateOnly dataPagamento, int idContaBancaria, CancellationToken ct = default)
        {
            var ids = (idsParcela ?? Enumerable.Empty<int>()).Distinct().ToList();
            if (ids.Count == 0) throw new BadRequestException("Informe ao menos uma parcela.");
            if (ids.Count > MaxLote) throw new BadRequestException($"Máximo de {MaxLote} parcelas por lote.");
            ValidarDataPagamento(dataPagamento);
            if (!await _repo.ContaBancariaExisteAsync(idContaBancaria, ct))
                throw new BadRequestException("Conta bancária não encontrada.");

            var parcelas = await _repo.GetParcelasByIdsAsync(ids, ct);

            var faltando = ids.Except(parcelas.Select(p => p.IdParcelaReceber)).ToList();
            if (faltando.Count > 0)
                throw new KeyNotFoundException($"Parcelas não encontradas: {string.Join(", ", faltando)}.");

            var invalidas = parcelas.Where(p => p.Status is "PAGA" or "CANCELADA" || p.Saldo <= 0).Select(p => p.IdParcelaReceber).ToList();
            if (invalidas.Count > 0)
                throw new ConflictException($"Parcelas já pagas ou canceladas: {string.Join(", ", invalidas)}. Nenhuma baixa foi aplicada.");

            var agora = DateTime.Now;
            var idsTitulos = parcelas.Select(p => p.IdTituloReceber).Distinct().ToList();
            // Retry-safe: reset do tracking e parcelas recarregadas/revalidadas dentro do delegate (apos o lock dos titulos).
            await _repo.ExecuteInTransactionAsync(async () =>
            {
                _repo.ResetTracking();
                await _repo.LockTitulosAsync(idsTitulos, ct);
                var atuais = await _repo.GetParcelasByIdsAsync(ids, ct);
                var faltandoAgora = ids.Except(atuais.Select(p => p.IdParcelaReceber)).ToList();
                if (faltandoAgora.Count > 0)
                    throw new KeyNotFoundException($"Parcelas não encontradas: {string.Join(", ", faltandoAgora)}.");
                var invalidasAgora = atuais.Where(p => p.Status is "PAGA" or "CANCELADA" || p.Saldo <= 0).Select(p => p.IdParcelaReceber).ToList();
                if (invalidasAgora.Count > 0)
                    throw new ConflictException($"Parcelas já pagas ou canceladas: {string.Join(", ", invalidasAgora)}. Nenhuma baixa foi aplicada.");
                foreach (var p in atuais)
                {
                    // Conta so e trocada se a parcela ainda nao foi registrada no banco (sem nosso numero/remessa).
                    if (string.IsNullOrEmpty(p.NossoNumero) && p.IdRemessaVigente == null)
                        p.IdContaBancaria = idContaBancaria;
                    await Aplicar(p, p.Saldo, 0m, 0m, dataPagamento, "LOTE", null, agora, ct);
                }
                foreach (var idTitulo in atuais.Select(p => p.IdTituloReceber).Distinct())
                    await RecalcularTituloAsync(idTitulo, ct);
                await _repo.SaveAsync(ct);
            }, ct);
        }

        public async Task EstornarAsync(int idBaixa, string motivo, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(motivo))
                throw new BadRequestException("Motivo do estorno é obrigatório.");
            if (motivo.Length > 255)
                throw new BadRequestException("Motivo deve ter no máximo 255 caracteres.");

            var baixa = await _repo.GetBaixaAsync(idBaixa, ct)
                ?? throw new KeyNotFoundException("Baixa não encontrada.");
            if (baixa.Tipo != "PAGAMENTO")
                throw new BadRequestException("Somente lançamentos do tipo PAGAMENTO podem ser estornados.");
            if (await _repo.ExisteEstornoAsync(idBaixa, ct))
                throw new ConflictException("Baixa já estornada.");

            var parcelaPre = await _repo.GetParcelaAsync(baixa.IdParcelaReceber, ct)
                ?? throw new KeyNotFoundException("Parcela não encontrada.");
            if (parcelaPre.Status == "CANCELADA")
                throw new ConflictException("Parcela cancelada não admite estorno.");

            var agora = DateTime.Now;
            var idTitulo = parcelaPre.IdTituloReceber;
            // Retry-safe: tudo (baixa, estorno ja existente, parcela, saldo, operacao) e relido dentro do delegate, apos o lock.
            await _repo.ExecuteInTransactionAsync(async () =>
            {
                _repo.ResetTracking();
                await _repo.LockTitulosAsync(new[] { idTitulo }, ct);

                var baixaAtual = await _repo.GetBaixaAsync(idBaixa, ct)
                    ?? throw new KeyNotFoundException("Baixa não encontrada.");
                if (await _repo.ExisteEstornoAsync(idBaixa, ct))
                    throw new ConflictException("Baixa já estornada.");
                var parcela = await _repo.GetParcelaAsync(baixaAtual.IdParcelaReceber, ct)
                    ?? throw new KeyNotFoundException("Parcela não encontrada.");
                if (parcela.Status == "CANCELADA")
                    throw new ConflictException("Parcela cancelada não admite estorno.");

                var operacao = await _repo.GetBaixasDaOperacaoAsync(baixaAtual.IdParcelaReceber, baixaAtual.DataBaixa, ct);
                var juros = operacao.Where(b => b.Tipo == "JUROS").Sum(b => b.Valor);
                var desconto = operacao.Where(b => b.Tipo == "DESCONTO").Sum(b => b.Valor);
                var principal = baixaAtual.Valor - juros + desconto;

                if (parcela.Saldo + principal > parcela.ValorOriginal)
                    throw new ConflictException("Estorno inconsistente: o saldo restaurado excederia o valor original da parcela.");

                var estorno = new BaixaReceber
                {
                    IdParcelaReceber = parcela.IdParcelaReceber,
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
                parcela.Status = parcela.Saldo == parcela.ValorOriginal ? "ABERTA" : "PARCIAL";
                parcela.EnsureUpdateAudit(_currentUser);

                await RecalcularTituloAsync(parcela.IdTituloReceber, ct);
                await _repo.SaveAsync(ct);
            }, ct);
        }

        public async Task<decimal> CalcularSugestaoAsync(int idParcela, DateOnly dataPagamento, CancellationToken ct = default)
        {
            var parcela = await _repo.GetParcelaAsync(idParcela, ct)
                ?? throw new KeyNotFoundException("Parcela não encontrada.");
            ValidarDataPagamento(dataPagamento);
            if (parcela.Saldo <= 0) return 0m;

            var (jurosMes, multa, carencia) = await ObterParametrosAsync(parcela, ct);
            var venc = parcela.VencimentoAcordado ?? parcela.VencimentoOriginal;
            var (juros, multaValor) = JurosCalculator.Calcular(parcela.Saldo, venc, dataPagamento, carencia, jurosMes, multa);
            return Math.Round(parcela.Saldo + juros + multaValor, 2, MidpointRounding.AwayFromZero);
        }

        // ---------------- helpers ----------------

        private const int MaxLote = 500;

        private static void ValidarEscala(decimal valor, string nome)
        {
            if (decimal.Round(valor, 2) != valor)
                throw new BadRequestException($"{nome} deve ter no máximo 2 casas decimais.");
        }

        private static void ValidarDataPagamento(DateOnly data)
        {
            if (data == default)
                throw new BadRequestException("DataPagamento é obrigatória.");
            if (data > DateOnly.FromDateTime(DateTime.Today))
                throw new BadRequestException("DataPagamento não pode ser futura.");
        }

        private async Task<(decimal jurosMes, decimal multa, int carencia)> ObterParametrosAsync(ParcelaReceber parcela, CancellationToken ct)
        {
            try
            {
                if (parcela.IdContaBancaria.HasValue)
                {
                    var c = await _contas.GetByIdAsync(parcela.IdContaBancaria.Value, ct);
                    return (c.JurosMesPercentual, c.MultaPercentual, c.DiasCarencia);
                }
                var titulo = await _repo.GetTituloByIdSimplesAsync(parcela.IdTituloReceber, ct);
                if (titulo == null) return (0m, 0m, 0);
                var padrao = await _contas.GetContaPadraoAsync(titulo.IdEmpresa, ct);
                return (padrao.JurosMesPercentual, padrao.MultaPercentual, padrao.DiasCarencia);
            }
            catch (KeyNotFoundException)
            {
                return (0m, 0m, 0);   // sem conta: sem juros/multa
            }
        }

        private static void ValidarBaixavel(ParcelaReceber p)
        {
            if (p.Status is "PAGA" or "CANCELADA" || p.Saldo <= 0)
                throw new ConflictException($"Parcela {p.IdParcelaReceber} não aceita baixa (status {p.Status}).");
        }

        private async Task Aplicar(ParcelaReceber parcela, decimal valorPago, decimal juros, decimal desconto,
            DateOnly dataPagamento, string origem, string? motivo, DateTime dataBaixa, CancellationToken ct, Retorno? retorno = null)
        {
            var usuario = _currentUser.GetUsuarioLogadoId();
            BaixaReceber Nova(string tipo, decimal valor) => new()
            {
                IdParcelaReceber = parcela.IdParcelaReceber,
                Tipo = tipo,
                Valor = valor,
                DataPagamento = dataPagamento,
                DataBaixa = dataBaixa,
                IdUsuario = usuario,
                Origem = origem,
                IdRetornoNavigation = retorno,
                Motivo = motivo
            };

            var linhas = new List<BaixaReceber> { Nova("PAGAMENTO", valorPago) };
            if (juros > 0) linhas.Add(Nova("JUROS", juros));
            if (desconto > 0) linhas.Add(Nova("DESCONTO", desconto));
            foreach (var l in linhas) l.EnsureCreationAudit(_currentUser);
            await _repo.AddBaixasAsync(linhas, ct);

            parcela.Saldo -= valorPago - juros + desconto;
            parcela.Status = parcela.Saldo <= 0 ? "PAGA" : "PARCIAL";
            parcela.EnsureUpdateAudit(_currentUser);
        }

        // Status do titulo e derivado das parcelas irmas. Sem DDL (sem coluna de versao no titulo), a corrida entre
        // duas baixas de parcelas diferentes do mesmo titulo e evitada travando a linha do titulo (UPDLOCK, ROWLOCK)
        // dentro da transacao ANTES de ler as parcelas irmas: a segunda transacao espera a primeira commitar e entao
        // le o estado commitado + sua alteracao em andamento. Titulos sao travados em ordem de id (sem deadlock).
        private async Task RecalcularTituloAsync(int idTitulo, CancellationToken ct)
        {
            var titulo = await _repo.GetTituloByIdSimplesAsync(idTitulo, ct);
            if (titulo == null) return;
            var parcelas = (await _repo.GetParcelasDoTituloAsync(idTitulo, ct)).Where(p => p.Status != "CANCELADA").ToList();

            titulo.Status = parcelas.Count == 0 ? "CANCELADO"
                : parcelas.All(p => p.Status == "PAGA") ? "PAGO"
                : parcelas.Any(p => p.Status == "PAGA" || p.Status == "PARCIAL" || p.Saldo < p.ValorOriginal) ? "PARCIAL"
                : "ABERTO";
            titulo.EnsureUpdateAudit(_currentUser);
        }
    }
}
