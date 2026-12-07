using AutoMapper;
using GrupoTecnofix_Api.BLL.Financeiro;
using GrupoTecnofix_Api.BLL.Interfaces;
using GrupoTecnofix_Api.BLL.Tributacao;
using GrupoTecnofix_Api.Data.Interface;
using GrupoTecnofix_Api.Dtos;
using GrupoTecnofix_Api.Dtos.Acbr;
using GrupoTecnofix_Api.Dtos.NotaFiscal;
using GrupoTecnofix_Api.Dtos.TipoDocumento;
using GrupoTecnofix_Api.Models;
using GrupoTecnofix_Api.Utils;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace GrupoTecnofix_Api.BLL.Services
{
    public class NotaFiscalService : INotaFiscalService
    {
        private readonly INotaFiscalRepository _repo;
        private readonly ICurrentUserService _currentUser;
        private readonly IMapper _mapper;
        private readonly INotaFiscalCalculoService _calculoService;
        private readonly IHttpClientFactory _httpFactory;
        private readonly IConfiguration _configuration;
        private readonly IEmpresaService _empresaService;
        private readonly IClientesService _clientesService;
        private readonly IFornecedoresService _fornecedoresService;
        private readonly IMunicipiosRepository _municipiosRepo;
        private readonly IProdutosService _produtosService;
        private readonly INotaFiscalPreviewService _previewService;
        private readonly IReceberGeradorService _receberGerador;
        private readonly ICobrancaNfeService _cobrancaNfe;
        private readonly ITransportadorasService _transportadorasService;

        /// <summary>
        /// Serialização do request para a AcbrApi_integration (que repassa o JSON sem alteração à ACBr API):
        /// nomes exatamente como no C# (tags da NF-e: CNPJ, ICMS00, vBC...) e grupos null omitidos.
        /// </summary>
        internal static readonly JsonSerializerOptions JsonEnvioAcbr = new()
        {
            PropertyNamingPolicy = null,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };

        public NotaFiscalService(
            INotaFiscalRepository repo,
            ICurrentUserService currentUser,
            IMapper mapper,
            INotaFiscalCalculoService calculoService,
            IHttpClientFactory httpFactory,
            IConfiguration configuration,
            IEmpresaService empresaService,
            IClientesService clientesService,
            IFornecedoresService fornecedoresService,
            IMunicipiosRepository municipiosRepo,
            IProdutosService produtosService,
            INotaFiscalPreviewService previewService,
            IReceberGeradorService receberGerador,
            ICobrancaNfeService cobrancaNfe,
            ITransportadorasService transportadorasService)
        {
            _transportadorasService = transportadorasService;
            _cobrancaNfe = cobrancaNfe;
            _previewService = previewService;
            _receberGerador = receberGerador;
            _repo = repo;
            _currentUser = currentUser;
            _mapper = mapper;
            _calculoService = calculoService;
            _httpFactory = httpFactory;
            _configuration = configuration;
            _empresaService = empresaService;
            _clientesService = clientesService;
            _fornecedoresService = fornecedoresService;
            _municipiosRepo = municipiosRepo;
            _produtosService = produtosService;
        }

        public async Task<List<NotaFiscalEventoResponseDto>> GetEventosAsync(long idNotaFiscal, CancellationToken ct)
        {
            var nota = await _repo.GetByIdAsync(idNotaFiscal, ct);
            if (nota is null) throw new KeyNotFoundException("Nota fiscal não encontrada.");

            var result = new List<NotaFiscalEventoResponseDto>();

            foreach (var ev in nota.NotaFiscalEventos.OrderBy(e => e.DataEvento))
            {
                var dto = new NotaFiscalEventoResponseDto
                {
                    IdNotaFiscalEvento = ev.IdNotaFiscalEvento,
                    DataEvento = ev.DataEvento,
                    TipoEvento = MapTipoEvento(ev.TipoEvento),
                    Usuario = ev.Usuario,
                    XmlRetorno = ev.XmlRetorno
                };


                // try parse XmlRetorno as JSON returned by ACBr integration
                if (!string.IsNullOrWhiteSpace(ev.XmlRetorno))
                {
                    try
                    {
                        using var doc = JsonDocument.Parse(ev.XmlRetorno);
                        var root = doc.RootElement;

                        // collect details
                        var details = new Dictionary<string, string?>();
                        var errors = new List<string>();

                        // If contains top-level error object
                        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("error", out var err))
                        {
                            // err may contain message and errors[]
                            if (err.ValueKind == JsonValueKind.Object)
                            {
                                if (err.TryGetProperty("message", out var m) && m.ValueKind == JsonValueKind.String)
                                    errors.Add(m.GetString()!);

                                if (err.TryGetProperty("errors", out var errs) && errs.ValueKind == JsonValueKind.Array)
                                {
                                    foreach (var item in errs.EnumerateArray())
                                    {
                                        if (item.ValueKind == JsonValueKind.Object && item.TryGetProperty("message", out var im) && im.ValueKind == JsonValueKind.String)
                                            errors.Add(im.GetString()!);
                                    }
                                }
                                if (err.TryGetProperty("code", out var c) && c.ValueKind == JsonValueKind.String)
                                    details["error_code"] = c.GetString();
                            }

                            // also expose http_status or raw if present
                            if (root.TryGetProperty("http_status", out var hs) && hs.ValueKind == JsonValueKind.Number)
                                details["http_status"] = hs.GetRawText();

                            if (root.TryGetProperty("raw", out var raw) && raw.ValueKind == JsonValueKind.String)
                                details["raw"] = raw.GetString();
                        }

                        // Extrair motivo_status de autorizacao, mesmo sem error no topo
                        if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("autorizacao", out var autorizacao) && autorizacao.ValueKind == JsonValueKind.Object)
                        {
                            if (autorizacao.TryGetProperty("motivo_status", out var motivoStatus) && motivoStatus.ValueKind == JsonValueKind.String)
                            {
                                var motivo = motivoStatus.GetString();
                                if (!string.IsNullOrWhiteSpace(motivo))
                                    errors.Add(motivo);
                            }
                        }

                        // Extrair campos principais
                        if (root.ValueKind == JsonValueKind.Object)
                        {
                            if (root.TryGetProperty("chave", out var ch) && ch.ValueKind == JsonValueKind.String)
                                details["chave"] = ch.GetString();

                            if (root.TryGetProperty("numero", out var num) && (num.ValueKind == JsonValueKind.Number || num.ValueKind == JsonValueKind.String))
                                details["numero"] = num.GetRawText().Trim('"');

                            if (root.TryGetProperty("serie", out var ser) && (ser.ValueKind == JsonValueKind.Number || ser.ValueKind == JsonValueKind.String))
                                details["serie"] = ser.GetRawText().Trim('"');

                            if (root.TryGetProperty("valor_total", out var vt) && (vt.ValueKind == JsonValueKind.Number || vt.ValueKind == JsonValueKind.String))
                                details["valor_total"] = vt.GetRawText().Trim('"');

                            if (root.TryGetProperty("http_status", out var hs2) && hs2.ValueKind == JsonValueKind.Number)
                                details["http_status"] = hs2.GetRawText();
                        }

                        dto.Details = details.Count > 0 ? details : null;
                        dto.Errors = errors.Count > 0 ? errors : null;

                        // summary for human
                        if (dto.Errors != null && dto.Errors.Count > 0)
                        {
                            dto.Summary = string.Join("; ", dto.Errors);
                        }
                        else if (dto.Details != null && dto.Details.Count > 0)
                        {
                            // build small summary from details
                            var parts = new List<string>();
                            if (dto.Details.TryGetValue("chave", out var chv) && !string.IsNullOrWhiteSpace(chv)) parts.Add($"chave: {chv}");
                            if (dto.Details.TryGetValue("numero", out var nv) && !string.IsNullOrWhiteSpace(nv)) parts.Add($"numero: {nv}");
                            if (dto.Details.TryGetValue("serie", out var sv) && !string.IsNullOrWhiteSpace(sv)) parts.Add($"serie: {sv}");
                            if (dto.Details.TryGetValue("valor_total", out var vv) && !string.IsNullOrWhiteSpace(vv)) parts.Add($"valor_total: {vv}");
                            dto.Summary = parts.Count > 0 ? string.Join(", ", parts) : null;
                        }
                    }
                    catch
                    {
                        // not JSON: leave XmlRetorno as-is and set summary as first 200 chars
                        var raw = ev.XmlRetorno.Length > 200 ? ev.XmlRetorno.Substring(0, 200) + "..." : ev.XmlRetorno;
                        dto.Summary = raw;
                    }
                }

                result.Add(dto);
            }

            return result;
        }

        private static string MapTipoEvento(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return string.Empty;

            var v = raw.Trim();

            // if numeric code provided, map accordingly
            if (v == "1") return "AUTORIZADA";
            if (v == "2") return "REJEITADA";
            if (v == "3") return "CANCELADA";
            if (v == "4") return "CANCELAMENTO REJEITADO";
            if (v == "5") return "CARTA CORRECAO";

            // normalize textual values
            var up = v.ToUpperInvariant();
            if (up.Contains("AUTORIZ")) return "AUTORIZADA";
            if (up.Contains("REJEIT")) return "REJEITADA";
            if (up.Contains("CANCELAD")) return "CANCELADA";
            if (up.Contains("CANCELAMENTO")) return "CANCELAMENTO REJEITADO"; // assume cancelamento reject if mentions cancelamento
            if (up.Contains("CARTA")) return "CARTA CORRECAO";

            return v;
        }

        public async Task<PagedResult<NotaFiscalListDto>> GetPagedAsync(
            NotasFiscaisQueryDto query,
            CancellationToken ct)
        {
            if (query.Page < 1) query.Page = 1;
            if (query.PageSize < 1) query.PageSize = 20;
            if (query.PageSize > 200) query.PageSize = 200;

            return await _repo.GetListPagedAsync(query, ct);
        }

        public async Task<NotaFiscal?> GetByIdAsync(
            long idNotaFiscal,
            CancellationToken ct)
        {
            var nota = await _repo.GetByIdAsync(idNotaFiscal, ct);

            if (nota is null)
                throw new KeyNotFoundException("Nota fiscal não encontrada.");

            return nota;
        }

        public async Task<long> CreateAsync(
            NotaFiscalCreateDto dto,
            CancellationToken ct)
        {
            var nota = _mapper.Map<NotaFiscal>(dto);
            if (dto.ChavesReferenciadas != null) AplicarReferencias(nota, dto.ChavesReferenciadas);

            nota.Status = string.IsNullOrWhiteSpace(nota.Status)
                ? "DIGITADA"
                : nota.Status;

            nota.DataCadastro = DateTime.Now;

            nota.EnsureCreationAudit(_currentUser);

            var previewMotor = await AplicarTributosDoPreviewAsync(nota, ct);
            await _calculoService.CalcularAsync(nota, ct);
            AplicarTotaisIcmsDoMotor(nota, previewMotor);

            await _repo.AddAsync(nota, ct);
            await _repo.SaveAsync(ct);

            return nota.IdNotaFiscal;
        }

        public async Task UpdateAsync(
            long idNotaFiscal,
            NotaFiscalUpdateDto dto,
            CancellationToken ct)
        {
            var nota = await _repo.GetByIdForUpdateAsync(idNotaFiscal, ct);

            if (nota is null)
                throw new KeyNotFoundException("Nota fiscal não encontrada.");

            ValidarEditavel(nota);

            AplicarUpdate(nota, dto);

            nota.DataAlteracao = DateTime.Now;
            nota.EnsureUpdateAudit(_currentUser);

            var previewMotor = await AplicarTributosDoPreviewAsync(nota, ct);
            await _calculoService.CalcularAsync(nota, ct);
            AplicarTotaisIcmsDoMotor(nota, previewMotor);

            await _repo.SaveAsync(ct);
        }

        private static readonly string[] StatusNaoEditaveis = { "AUTORIZADA", "CANCELADA", "EM_PROCESSAMENTO" };

        /// <summary>Falso quando a nota já foi autorizada/cancelada/está em processamento (ou tem protocolo).</summary>
        internal static bool StatusEditavel(string? status, string? protocolo)
        {
            var st = (status ?? string.Empty).Trim().ToUpperInvariant();
            return !StatusNaoEditaveis.Contains(st) && string.IsNullOrWhiteSpace(protocolo);
        }

        private static void ValidarEditavel(NotaFiscal nota)
        {
            if (!StatusEditavel(nota.Status, nota.ProtocoloAutorizacao))
                throw new ConflictException(
                    $"Nota fiscal com status '{nota.Status}' não pode ser alterada (autorizada, cancelada ou em processamento).");
        }

        /// <summary>
        /// Aplica o DTO sobre a nota rastreada: cabeçalho só sobrescreve quando informado; itens por
        /// IdNotaFiscalItem (atualiza / adiciona / remove ausentes), sem Clear() em coleção rastreada com FK obrigatória.
        /// </summary>
        /// <summary>
        /// Substitui as chaves referenciadas (NFref) da nota pelas informadas (normalizadas e validadas).
        /// Relação obrigatória com cascade: removidas da coleção são excluídas pelo EF (órfãs).
        /// </summary>
        internal static void AplicarReferencias(NotaFiscal nota, IEnumerable<string?> chaves)
        {
            var novas = NfeCabecalhoRegras.NormalizarChaves(chaves);
            if (nota.ChaveAcesso != null && novas.Contains(nota.ChaveAcesso.Trim().ToUpperInvariant()))
                throw new BadRequestException("A nota não pode referenciar a própria chave de acesso.");
            nota.NotaFiscalReferencias ??= new List<NotaFiscalReferencia>();
            foreach (var r in nota.NotaFiscalReferencias.Where(r => !novas.Contains(r.ChaveAcesso)).ToList())
                nota.NotaFiscalReferencias.Remove(r);
            foreach (var c in novas.Where(c => nota.NotaFiscalReferencias.All(r => r.ChaveAcesso != c)))
                nota.NotaFiscalReferencias.Add(new NotaFiscalReferencia { ChaveAcesso = c });
        }

        internal void AplicarUpdate(NotaFiscal nota, NotaFiscalUpdateDto dto)
        {
            static string? Txt(string? v) => string.IsNullOrWhiteSpace(v) ? null : v;

            if (Txt(dto.Status) is { } st) nota.Status = st.Trim().ToUpperInvariant();
            if (Txt(dto.ChaveAcesso) is { } ch) nota.ChaveAcesso = ch;
            if (Txt(dto.ProtocoloAutorizacao) is { } pr) nota.ProtocoloAutorizacao = pr;
            if (dto.DataAutorizacao.HasValue) nota.DataAutorizacao = dto.DataAutorizacao;

            if (Txt(dto.TipoMovimento) is { } tm) nota.TipoMovimento = tm;
            if (dto.Finalidade.HasValue) nota.Finalidade = dto.Finalidade.Value;
            if (dto.ChavesReferenciadas != null) AplicarReferencias(nota, dto.ChavesReferenciadas);
            if (dto.ComercioExterior != null)
            {
                if (nota.ComercioExterior == null) nota.ComercioExterior = _mapper.Map<NotaFiscalComercioExterior>(dto.ComercioExterior);
                else _mapper.Map(dto.ComercioExterior, nota.ComercioExterior);
            }
            if (Txt(dto.TipoOperacao) is { } top) nota.TipoOperacao = top;
            if (dto.DataEmissao.HasValue && dto.DataEmissao.Value != default) nota.DataEmissao = dto.DataEmissao.Value;
            if (dto.DataSaidaEntrada.HasValue) nota.DataSaidaEntrada = dto.DataSaidaEntrada;
            if (dto.IdDestinatario.HasValue) nota.IdDestinatario = dto.IdDestinatario;
            if (dto.TipoDestinatario != null) nota.TipoDestinatario = Txt(dto.TipoDestinatario);
            if (dto.IdPagamento.HasValue) nota.IdPagamento = dto.IdPagamento;
            if (dto.IdNaturezaOperacao is > 0) nota.IdNaturezaOperacao = dto.IdNaturezaOperacao.Value;
            if (dto.IdTransportadora.HasValue) nota.IdTransportadora = dto.IdTransportadora;
            if (dto.TipoFrete != null) nota.TipoFrete = Txt(dto.TipoFrete);
            if (dto.Antt != null) nota.Antt = Txt(dto.Antt);
            if (dto.Placa != null) nota.Placa = Txt(dto.Placa);
            if (dto.UfPlaca != null) nota.UfPlaca = Txt(dto.UfPlaca);
            if (dto.PesoLiquido.HasValue) nota.PesoLiquido = dto.PesoLiquido.Value;
            if (dto.PesoBruto.HasValue) nota.PesoBruto = dto.PesoBruto.Value;

            nota.ValorFrete = dto.ValorFrete;
            nota.ValorSeguro = dto.ValorSeguro;
            nota.ValorDesconto = dto.ValorDesconto;
            nota.ValorDespesasAcessorias = dto.ValorDespesasAcessorias;
            if (dto.Observacao != null) nota.Observacao = dto.Observacao;
            if (dto.ObservacaoAdicional != null) nota.ObservacaoAdicional = dto.ObservacaoAdicional;

            nota.NotaFiscalItems ??= new List<NotaFiscalItem>();
            var existentes = nota.NotaFiscalItems
                .Where(i => i.IdNotaFiscalItem > 0)
                .ToDictionary(i => i.IdNotaFiscalItem);
            var mantidos = new HashSet<long>();

            foreach (var d in dto.Itens)
            {
                NotaFiscalItem item;
                if (d.IdNotaFiscalItem > 0)
                {
                    if (!existentes.TryGetValue(d.IdNotaFiscalItem, out item!))
                        throw new ConflictException($"Item {d.IdNotaFiscalItem} não pertence a esta nota fiscal.");
                    if (!mantidos.Add(d.IdNotaFiscalItem))
                        throw new ConflictException($"Item {d.IdNotaFiscalItem} informado em duplicidade.");
                }
                else
                {
                    item = new NotaFiscalItem();
                    nota.NotaFiscalItems.Add(item);
                }

                if (d.IdProduto > 0) item.IdProduto = d.IdProduto;
                if (d.Item > 0) item.Item = d.Item;
                if (d.CodigoProduto != null) item.CodigoProduto = Txt(d.CodigoProduto);
                if (d.DescricaoProduto != null) item.DescricaoProduto = Txt(d.DescricaoProduto);
                if (d.Ncm != null) item.Ncm = Txt(d.Ncm);
                if (d.Cest != null) item.Cest = Txt(d.Cest);
                if (d.Cfop != null) item.Cfop = Txt(d.Cfop);
                if (d.Unidade != null) item.Unidade = Txt(d.Unidade);
                if (d.PedidoCliente != null) item.PedidoCliente = Txt(d.PedidoCliente);
                if (d.ItemPedidoCliente != null) item.ItemPedidoCliente = Txt(d.ItemPedidoCliente);
                if (d.IdConsumo.HasValue) item.IdConsumo = d.IdConsumo;
                if (d.Importacao != null)
                {
                    if (item.Importacao == null) item.Importacao = _mapper.Map<NotaFiscalItemImportacao>(d.Importacao);
                    else _mapper.Map(d.Importacao, item.Importacao);
                }

                item.Quantidade = d.Quantidade;
                item.PrecoUnitario = d.PrecoUnitario;
                item.PercentualIpi = d.PercentualIpi;
                item.PercentualIcms = d.PercentualIcms;
                item.ValorProduto = d.ValorProduto;
                item.ValorDesconto = d.ValorDesconto;
                item.ValorFrete = d.ValorFrete;
                item.ValorSeguro = d.ValorSeguro;
                item.ValorOutrasDespesas = d.ValorOutrasDespesas;
                item.ValorTotal = d.ValorTotal;

                // Tributos enviados substituem os atuais (o preview recalcula em seguida quando há IdProduto).
                if (d.Tributos.Count > 0)
                {
                    item.NotaFiscalItemTributos ??= new List<NotaFiscalItemTributo>();
                    var persistidos = item.NotaFiscalItemTributos.Where(t => t.IdNotaFiscalItemTributo > 0).ToList();
                    if (persistidos.Count > 0) _repo.RemoverTributos(persistidos);
                    foreach (var t in item.NotaFiscalItemTributos.Where(t => t.IdNotaFiscalItemTributo <= 0).ToList())
                        item.NotaFiscalItemTributos.Remove(t);
                    foreach (var t in persistidos)
                        item.NotaFiscalItemTributos.Remove(t);
                    foreach (var t in d.Tributos)
                        item.NotaFiscalItemTributos.Add(_mapper.Map<NotaFiscalItemTributo>(t));
                }
            }

            // Itens ausentes do payload são removidos (tributos primeiro); sem itens no payload, preserva os atuais.
            if (dto.Itens.Count > 0)
            {
                var remover = nota.NotaFiscalItems
                    .Where(i => i.IdNotaFiscalItem > 0 && !mantidos.Contains(i.IdNotaFiscalItem))
                    .ToList();
                foreach (var i in remover)
                {
                    var trib = i.NotaFiscalItemTributos?.ToList() ?? new List<NotaFiscalItemTributo>();
                    if (trib.Count > 0) _repo.RemoverTributos(trib);
                    nota.NotaFiscalItems.Remove(i);
                }
                if (remover.Count > 0) _repo.RemoverItens(remover);
            }
        }

        /// <summary>
        /// Recalcula no servidor os tributos de cada item com o MESMO serviço do preview
        /// (não confia nos tributos enviados pelo cliente) e substitui NotaFiscalItemTributos.
        /// Itens sem IdProduto (ex.: PUT que não reenvia o produto) mantêm os tributos recebidos.
        /// </summary>
        private async Task<NotaFiscalPreviewResponseDto?> AplicarTributosDoPreviewAsync(NotaFiscal nota, CancellationToken ct)
        {
            var itens = nota.NotaFiscalItems.ToList();
            if (itens.Count == 0 || itens.Any(i => i.IdProduto <= 0))
                return null;

            static decimal Aliq(NotaFiscalItem i, string tipo) =>
                i.NotaFiscalItemTributos?
                    .FirstOrDefault(t => string.Equals(t.TipoTributo?.Trim(), tipo, StringComparison.OrdinalIgnoreCase))?
                    .Aliquota ?? 0m;

            var req = new NotaFiscalPreviewRequestDto
            {
                TipoMovimento = nota.TipoMovimento,
                TipoOperacao = nota.TipoOperacao,
                IdDestinatario = nota.IdDestinatario,
                TipoDestinatario = nota.TipoDestinatario,
                IdNaturezaOperacao = nota.IdNaturezaOperacao,
                DataEmissao = nota.DataEmissao,
                ValorFrete = nota.ValorFrete,
                ValorSeguro = nota.ValorSeguro,
                ValorDesconto = nota.ValorDesconto,
                ValorDespesasAcessorias = nota.ValorDespesasAcessorias,
                Itens = itens.Select(i => new NotaFiscalPreviewItemRequestDto
                {
                    OrigemItem = i.IdConsumo.HasValue ? "CONSUMO_LOTE" : "MANUAL",
                    IdConsumo = i.IdConsumo,
                    IdProduto = i.IdProduto,
                    Quantidade = i.Quantidade,
                    PrecoUnitario = i.PrecoUnitario,
                    ValorDesconto = i.ValorDesconto,
                    ValorFrete = i.ValorFrete,
                    ValorSeguro = i.ValorSeguro,
                    ValorOutrasDespesas = i.ValorOutrasDespesas,
                    PercentualIcms = i.PercentualIcms != 0 ? i.PercentualIcms : Aliq(i, "ICMS"),
                    PercentualIpi = i.PercentualIpi != 0 ? i.PercentualIpi : Aliq(i, "IPI"),
                    Cfop = i.Cfop,
                    Importacao = i.Importacao == null ? null : _mapper.Map<NotaFiscalItemImportacaoDto>(i.Importacao)
                }).ToList()
            };

            var preview = await _previewService.GerarPreviewAsync(req, ct);

            for (var idx = 0; idx < itens.Count; idx++)
            {
                var item = itens[idx];
                var pv = preview.Itens[idx];

                // Valores do item já com o rateio de frete/seguro/despesas/desconto do cabeçalho (mesmo motor do preview).
                item.ValorDesconto = pv.ValorDesconto;
                item.ValorFrete = pv.ValorFrete;
                item.ValorSeguro = pv.ValorSeguro;
                item.ValorOutrasDespesas = pv.ValorOutrasDespesas;
                if (string.IsNullOrWhiteSpace(item.Cfop)) item.Cfop = pv.Cfop;

                item.NotaFiscalItemTributos ??= new List<NotaFiscalItemTributo>();

                // Tributos antigos já estão rastreados pelo EF (FK obrigatória, sem cascade): só Clear() "desassocia"
                // e o próximo SaveChanges falha ("association ... has been severed"). Exclui explicitamente.
                var tributosAntigos = item.NotaFiscalItemTributos.ToList();
                item.NotaFiscalItemTributos.Clear();
                _repo.RemoverTributos(tributosAntigos);

                foreach (var t in pv.Tributos)
                {
                    item.NotaFiscalItemTributos.Add(new NotaFiscalItemTributo
                    {
                        TipoTributo = t.TipoTributo,
                        Cst = t.Cst,
                        Csosn = t.Csosn,
                        CclassTrib = t.CClassTrib,
                        CodigoBeneficioFiscal = t.CodigoBeneficioFiscal,
                        Observacao = t.Observacao,
                        BaseCalculo = t.BaseCalculo,
                        Aliquota = t.Aliquota,
                        Valor = t.Valor
                    });
                }
            }

            return preview;
        }

        /// <summary>
        /// Totais de ICMS (vBC/vICMS) vêm do motor: ele aplica a regra do Simples (zera, exceto naturezas 1 e 5).
        /// </summary>
        internal static void AplicarTotaisIcmsDoMotor(NotaFiscal nota, NotaFiscalPreviewResponseDto? preview)
        {
            if (preview == null) return;
            nota.BaseIcms = preview.BaseIcms;
            nota.ValorIcms = preview.ValorIcms;
            // SUFRAMA: vNF deduz o vICMSDeson (CalcularAsync reinicia ValorNota a cada chamada, entao a deducao nao se acumula).
            nota.ValorNota = ReformaTributaria.DeduzirDesoneracaoIcms(nota.ValorNota, preview.ValorDesoneracaoIcms);
        }

        public async Task DeleteAsync(
            long idNotaFiscal,
            CancellationToken ct)
        {
            var nota = await _repo.GetByIdForUpdateAsync(idNotaFiscal, ct);

            if (nota is null)
                throw new KeyNotFoundException("Nota fiscal não encontrada.");

            var statusExcluiveis = new[]
            {
                "RASCUNHO", "DIGITADA", "SALVO", "PREVIEW_PENDENTE",
                "PREVIEW_GERADO", "VALIDADA", "REJEITADA"
            };

            var transmitida = !statusExcluiveis.Contains((nota.Status ?? string.Empty).Trim().ToUpperInvariant())
                || !string.IsNullOrWhiteSpace(nota.ProtocoloAutorizacao)
                || nota.DataAutorizacao.HasValue;

            if (transmitida)
                throw new ConflictException("Somente notas não transmitidas podem ser excluídas.");

            await _repo.DeleteELiberarConsumosAsync(nota, ct);
        }

        public async Task AddEventoAsync(
            NotaFiscalEventoCreateDto dto,
            CancellationToken ct)
        {
            var nota = await _repo.GetByIdForUpdateAsync(dto.IdNotaFiscal, ct);

            if (nota is null)
                throw new KeyNotFoundException("Nota fiscal não encontrada.");

            var evento = _mapper.Map<NotaFiscalEvento>(dto);

            evento.DataEvento = DateTime.Now;

            await _repo.AddEventoAsync(evento, ct);

            var transicionouParaCancelada = false;
            if (evento.TipoEvento.Equals("CANCELAMENTO", StringComparison.OrdinalIgnoreCase))
            {
                transicionouParaCancelada = !string.Equals(nota.Status, "CANCELADA", StringComparison.OrdinalIgnoreCase);
                nota.Status = "CANCELADA";
                nota.DataCancelamento = DateTime.Now;
                nota.UsuarioCancelamento = dto.Usuario;
                nota.MotivoCancelamento = dto.Justificativa;
                nota.DataAlteracao = DateTime.Now;

                nota.EnsureUpdateAudit(_currentUser);
            }

            await _repo.SaveAsync(ct);

            if (transicionouParaCancelada)
                await _receberGerador.AposCancelarAsync(nota.IdNotaFiscal, true);
        }

        public async Task EmitirAsync(
    long idNotaFiscal,
    CancellationToken ct)
        {
            // Status anterior (sem rastreamento) para pré-validar e para restaurar se a emissão não chegar a gravar o resultado.
            var estado = await _repo.GetEstadoEmissaoAsync(idNotaFiscal, ct);
            if (estado is null)
                throw new KeyNotFoundException("Nota fiscal não encontrada.");

            var statusAnterior = (estado.Value.Status ?? string.Empty).Trim();
            if (statusAnterior.Equals(NotaFiscalReservaEmissao.StatusEmProcessamento, StringComparison.OrdinalIgnoreCase))
                statusAnterior = "RASCUNHO"; // reserva vencida: o status original se perdeu

            var motivo = NotaFiscalReservaEmissao.Avaliar(estado.Value.Status, estado.Value.Protocolo, estado.Value.DataAlteracao, DateTime.Now);
            if (motivo != MotivoReservaEmissao.Permitida)
                throw new ConflictException(NotaFiscalReservaEmissao.Mensagem(motivo)!);

            // Reserva atômica no banco: apenas uma requisição concorrente consegue (evita transmitir duas vezes).
            var reservou = await _repo.TentarIniciarEmissaoAsync(
                idNotaFiscal, DateTime.Now - NotaFiscalReservaEmissao.TempoLimiteReserva, ct);
            if (!reservou)
            {
                var atual = await _repo.GetEstadoEmissaoAsync(idNotaFiscal, ct);
                if (atual is null)
                    throw new KeyNotFoundException("Nota fiscal não encontrada.");
                var m = NotaFiscalReservaEmissao.Avaliar(atual.Value.Status, atual.Value.Protocolo, atual.Value.DataAlteracao, DateTime.Now);
                throw new ConflictException(NotaFiscalReservaEmissao.Mensagem(m) ?? NotaFiscalReservaEmissao.MensagemEmAndamento);
            }

            var resultadoDefinido = false;
            try
            {
                var nota = await _repo.GetByIdForUpdateAsync(idNotaFiscal, ct);
                if (nota is null)
                    throw new KeyNotFoundException("Nota fiscal não encontrada.");

                await EmitirReservadaAsync(nota, () => resultadoDefinido = true, ct);
            }
            finally
            {
                // Qualquer saída sem resultado definido (exceção, timeout, falha de infra, cancelamento) devolve a nota ao status anterior.
                // Após a resposta da ACBr (sucesso/rejeição) NÃO restaura: se o save final falhar, fica EM_PROCESSAMENTO para 'Atualizar situação'.
                if (!resultadoDefinido)
                {
                    try { await _repo.LiberarReservaAsync(idNotaFiscal, statusAnterior, CancellationToken.None); }
                    catch { /* não mascara a exceção original */ }
                }
            }
        }

        private async Task EmitirReservadaAsync(NotaFiscal nota, Action marcarResultadoDefinido, CancellationToken ct)
        {
            // dhEmi que sera transmitido (legado: data da NF). A reforma (IBS/CBS no total) e decidida por ESTA data.
            var dhEmi = ResolverDhEmi(nota.DataEmissao, DateTimeOffset.Now);
            var dataTransmitida = DateOnly.FromDateTime(dhEmi.DateTime);
            ValidarMesmoRegimeDaReforma(nota.DataEmissao, dataTransmitida);

            var previewMotor = await AplicarTributosDoPreviewAsync(nota, ct);
            await _calculoService.CalcularAsync(nota, ct);
            AplicarTotaisIcmsDoMotor(nota, previewMotor);

            // Total autoritativo: o vNF efetivamente transmitido (mesmo numero em ICMSTot.vNF, vPag, fat e dup).
            // Precisa coincidir com ValorNota (base do contas a receber) - ValorNota nao e sobrescrito.
            var vNF = CalcularVNfTransmitida(nota, previewMotor?.ValorDesoneracaoIcms ?? 0m);
            var valorReforma = CalcularValorReforma(nota, dataTransmitida);
            ValidarReformaSuportada(previewMotor?.RegimeTributario, dataTransmitida, nota.NotaFiscalItems);
            ValidarTotalTransmitido(nota, vNF, dataTransmitida);
            // vNFTot (reforma) = vNF + IBS/CBS; coincide com ValorNota (validado acima). 0 antes de 2027 / sem IBS-CBS.

            // Build EmitirNfeRequest
            var request = await BuildEmitirRequestAsync(nota, previewMotor, vNF, valorReforma, dhEmi, ct);

            // Call Acbr API
            var client = _httpFactory.CreateClient("AcbrApi");

            var empresaKey = _configuration.GetAcbrEmpresaKey();

            HttpResponseMessage response;
            try
            {
                response = await client.PostAsJsonAsync($"api/nfe/{empresaKey}/emitir", request, JsonEnvioAcbr, ct);
            }
            catch (Exception ex) when (ex is HttpRequestException || (ex is TaskCanceledException && !ct.IsCancellationRequested))
            {
                // Timeout/falha de rede: não se sabe se a SEFAZ recebeu a nota. Não assume sucesso nem rejeição e
                // MANTÉM a reserva (EM_PROCESSAMENTO): reemitir às cegas pode duplicar; reconcilia com 'Atualizar situação'
                // (ou libera sozinha após o tempo limite da reserva).
                marcarResultadoDefinido();
                throw new ConflictException(
                    "Não foi possível confirmar a emissão (falha de comunicação com a NFE API). " +
                    "A nota ficou 'Em processamento': use 'Atualizar situação' para consultar antes de tentar emitir novamente.");
            }

            var responseBody = await response.Content.ReadAsStringAsync(ct);

            // A AcbrApi_integration repassa o status HTTP real da NFE API: erro = qualquer status fora de 2xx
            var httpStatus = (int)response.StatusCode;
            var isError = !response.IsSuccessStatusCode;

            // attempt to parse fields from JSON body
            string id = null;
            string chave = null;
            string protocolo = null;
            DateTime? dataAutorizacao = null;
            string motivoRejeicao = null;
            string statusRaiz = null;
            string statusAutorizacao = null;

            try
            {
                using var doc = JsonDocument.Parse(responseBody);
                var root = doc.RootElement;

                if (root.ValueKind == JsonValueKind.Object)
                {
                    // if response includes http_status, prefer it
                    if (root.TryGetProperty("http_status", out var hs) && hs.ValueKind == JsonValueKind.Number)
                    {
                        if (hs.TryGetInt32(out var v))
                        {
                            httpStatus = v;
                            isError = httpStatus is < 200 or >= 300;
                        }
                    }

                    if (root.TryGetProperty("error", out var _))
                        isError = true;

                    // Check for status: "rejeitado" at root
                    if (root.TryGetProperty("status", out var statusProp) && statusProp.ValueKind == JsonValueKind.String)
                    {
                        var statusVal = statusProp.GetString();
                        statusRaiz = statusVal;
                        if (!string.IsNullOrWhiteSpace(statusVal) && statusVal.Equals("rejeitado", StringComparison.OrdinalIgnoreCase))
                        {
                            isError = true;
                        }
                    }

                    if (root.TryGetProperty("id", out var idProp) && idProp.ValueKind == JsonValueKind.String)
                        id = idProp.GetString();

                    if (root.TryGetProperty("chave", out var chaveProp) && chaveProp.ValueKind == JsonValueKind.String)
                        chave = chaveProp.GetString();

                    if (root.TryGetProperty("autorizacao", out var auth) && auth.ValueKind == JsonValueKind.Object)
                    {
                        // Check for status: "rejeitado" in autorizacao
                        if (auth.TryGetProperty("status", out var authStatus) && authStatus.ValueKind == JsonValueKind.String)
                        {
                            var authStatusVal = authStatus.GetString();
                            statusAutorizacao = authStatusVal;
                            if (!string.IsNullOrWhiteSpace(authStatusVal) && authStatusVal.Equals("rejeitado", StringComparison.OrdinalIgnoreCase))
                            {
                                isError = true;
                            }
                        }
                        if (auth.TryGetProperty("motivo_status", out var motivoStatus) && motivoStatus.ValueKind == JsonValueKind.String)
                        {
                            motivoRejeicao = motivoStatus.GetString();
                        }
                        if (auth.TryGetProperty("numero_protocolo", out var np) && np.ValueKind == JsonValueKind.String)
                            protocolo = np.GetString();

                        if (auth.TryGetProperty("data_evento", out var dt) && dt.ValueKind == JsonValueKind.String)
                        {
                            if (DateTime.TryParse(dt.GetString(), out var dtv))
                                dataAutorizacao = dtv;
                        }
                    }
                }
            }
            catch
            {
                // ignore parse errors
            }

            // Falha de comunicação/cota/credenciais (não é rejeição da SEFAZ): o resultado real é desconhecido
            // ou a nota nem chegou à SEFAZ. Não marca REJEITADA; registra o evento e avisa o usuário.
            var falhaDeInfra = httpStatus is 401 or 402 or 403 or 429 or >= 500;
            if (falhaDeInfra)
            {
                string? usuarioInfra = null;
                try { usuarioInfra = _currentUser.GetUsuarioLogadoId().ToString(); } catch (UnauthorizedAccessException) { }

                await _repo.AddEventoAsync(new NotaFiscalEvento
                {
                    IdNotaFiscal = nota.IdNotaFiscal,
                    DataEvento = DateTime.Now,
                    TipoEvento = "2",
                    XmlRetorno = responseBody,
                    Usuario = usuarioInfra
                }, ct);
                await _repo.SaveAsync(ct);

                throw new ConflictException(httpStatus switch
                {
                    402 => "Créditos ou cota da NFE API insuficientes para emitir a nota.",
                    429 => "Limite de requisições da NFE API atingido. Aguarde alguns segundos e tente novamente.",
                    401 or 403 => "Credenciais/permissões da integração com a NFE API inválidas. Contate o suporte.",
                    _ => "A NFE API não respondeu corretamente. Consulte a situação da nota antes de tentar emitir novamente."
                });
            }

            // Resposta conclusiva da SEFAZ/ACBr: a partir daqui o status final é gravado abaixo; não restaurar a reserva.
            marcarResultadoDefinido();

            // Map event type codes
            // 1 - AUTORIZADA, 2 - REJEITADA, 3 - CANCELADA, 4 - CANCELAMENTO REJEITADO, 5 - CARTA CORRECAO
            // Só "autorizado" autoriza (e gera contas a receber). "pendente"/ausente mantém EM_PROCESSAMENTO; "denegado" = REJEITADA.
            var decisao = NotaFiscalRespostaEmissao.Decidir(isError, statusRaiz, statusAutorizacao);
            var autorizada = decisao.Status == "AUTORIZADA";
            var emProcessamento = decisao.TipoEvento is null;
            var tipoEvento = decisao.TipoEvento;

            // update nota
            nota.Status = decisao.Status;
            nota.DataAlteracao = DateTime.Now;
            if (!string.IsNullOrWhiteSpace(id)) nota.IdNfe = id;
            if (!string.IsNullOrWhiteSpace(chave)) nota.ChaveAcesso = chave;
            if (!emProcessamento && !string.IsNullOrWhiteSpace(protocolo)) nota.ProtocoloAutorizacao = protocolo;
            if (!emProcessamento && dataAutorizacao.HasValue) nota.DataAutorizacao = dataAutorizacao.Value;
            nota.EnsureUpdateAudit(_currentUser);

            // add event (safe: current user may be unavailable in some contexts)
            string usuario = null;
            try
            {
                usuario = _currentUser.GetUsuarioLogadoId().ToString();
            }
            catch (UnauthorizedAccessException)
            {
                // no user in context (e.g., called from background). leave usuario null.
                usuario = null;
            }

            var evento = new NotaFiscalEvento
            {
                IdNotaFiscal = nota.IdNotaFiscal,
                DataEvento = DateTime.Now,
                TipoEvento = tipoEvento,
                XmlRetorno = responseBody,
                Usuario = usuario
            };
            // Se rejeitado, incluir motivo no evento (se disponível)
            if (isError && !string.IsNullOrWhiteSpace(motivoRejeicao))
            {
                // Se houver campo Justificativa ou similar, pode ser salvo aqui
                // evento.Justificativa = motivoRejeicao; // descomente se existir o campo
            }

            // Em processamento (pendente/sem status): sem evento (nenhum tipo se aplica); 'Atualizar situação' registra o definitivo.
            if (!emProcessamento)
                await _repo.AddEventoAsync(evento, ct);
            await _repo.SaveAsync(ct);

            if (emProcessamento)
                throw new ConflictException(
                    "A SEFAZ ainda está processando a nota (situação 'Em processamento'). " +
                    "Use 'Atualizar situação' para consultar o resultado; as contas a receber só são geradas após a autorização.");

            // Contas a receber: nunca reverte a autorizacao (falha vira PendenciaFinanceira dentro do hook).
            if (autorizada)
                await _receberGerador.AoAutorizarAsync(nota.IdNotaFiscal);
        }

        private static readonly HashSet<string> StatusNaoTransmitida = new(StringComparer.OrdinalIgnoreCase)
        {
            "RASCUNHO", "DIGITADA", "SALVO", "PREVIEW_PENDENTE", "PREVIEW_GERADO", "VALIDADA"
        };

        private static string MensagemFalhaIntegracao(int httpStatus) => httpStatus switch
        {
            402 => "Créditos ou cota da NFE API insuficientes.",
            429 => "Limite de requisições da NFE API atingido. Aguarde alguns segundos e tente novamente.",
            401 or 403 => "Credenciais/permissões da integração com a NFE API inválidas. Contate o suporte.",
            _ => "A NFE API não respondeu corretamente. Tente novamente em instantes."
        };

        private async Task<string> ObterCnpjEmpresaAsync(CancellationToken ct)
        {
            var empresa = await _empresaService.GetAsync(null, ct);
            var cnpj = Regex.Replace(empresa?.Cnpj ?? string.Empty, "\\D", string.Empty);
            if (string.IsNullOrEmpty(cnpj))
                throw new ConflictException("CNPJ da empresa não cadastrado.");
            return cnpj;
        }

        // Falha de rede/timeout vira ConflictException (não assume nada sobre o estado da nota).
        private static async Task<HttpResponseMessage> ChamarAcbrAsync(Func<Task<HttpResponseMessage>> chamada, CancellationToken ct)
        {
            try
            {
                return await chamada();
            }
            catch (Exception ex) when (ex is HttpRequestException || (ex is TaskCanceledException && !ct.IsCancellationRequested))
            {
                throw new ConflictException("Falha de comunicação com a NFE API. Tente novamente em instantes.");
            }
        }

        private static string? JsonStr(JsonElement obj, string name) =>
            obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.String
                ? p.GetString() : null;

        private static DateTime? JsonDate(JsonElement obj, string name) =>
            DateTime.TryParse(JsonStr(obj, name), out var d) ? d : null;

        public async Task<SefazStatusDto> ObterStatusSefazAsync(CancellationToken ct)
        {
            var cnpj = await ObterCnpjEmpresaAsync(ct);
            var empresaKey = _configuration.GetAcbrEmpresaKey();
            var client = _httpFactory.CreateClient("AcbrApi");

            using var response = await ChamarAcbrAsync(
                () => client.GetAsync($"api/nfe/{empresaKey}/sefaz/status?cpfCnpj={cnpj}", ct), ct);

            if (!response.IsSuccessStatusCode)
                throw new ConflictException(MensagemFalhaIntegracao((int)response.StatusCode));

            var body = await response.Content.ReadAsStringAsync(ct);
            try
            {
                using var doc = JsonDocument.Parse(body);
                var r = doc.RootElement;
                return new SefazStatusDto
                {
                    Autorizador = JsonStr(r, "autorizador") ?? string.Empty,
                    Ambiente = JsonStr(r, "ambiente") ?? string.Empty,
                    CodigoStatus = r.TryGetProperty("codigo_status", out var cs) && cs.TryGetInt32(out var csv) ? csv : 0,
                    MotivoStatus = JsonStr(r, "motivo_status") ?? string.Empty,
                    DataHoraConsulta = JsonDate(r, "data_hora_consulta"),
                    TempoMedioResposta = r.TryGetProperty("tempo_medio_resposta", out var tm) && tm.TryGetInt32(out var tmv) ? tmv : null
                };
            }
            catch (JsonException)
            {
                throw new ConflictException("Resposta inválida da NFE API ao consultar o status da SEFAZ.");
            }
        }

        public async Task<NotaFiscalAtualizarSituacaoResponseDto> AtualizarSituacaoAsync(long idNotaFiscal, CancellationToken ct)
        {
            var nota = await _repo.GetByIdForUpdateAsync(idNotaFiscal, ct);
            if (nota is null)
                throw new KeyNotFoundException("Nota fiscal não encontrada.");

            var statusLocal = (nota.Status ?? string.Empty).Trim().ToUpperInvariant();
            var temIdNfe = !string.IsNullOrWhiteSpace(nota.IdNfe);

            if (!temIdNfe && StatusNaoTransmitida.Contains(statusLocal))
                throw new ConflictException("Nota ainda não foi transmitida.");

            var empresaKey = _configuration.GetAcbrEmpresaKey();
            var client = _httpFactory.CreateClient("AcbrApi");

            NotaFiscalAtualizarSituacaoResponseDto SemAlteracao(string msg) =>
                new() { Status = nota.Status ?? string.Empty, Alterou = false, Mensagem = msg };

            string? corpo = null;
            JsonDocument? docItem = null;

            try
            {
                if (temIdNfe)
                {
                    using var resp = await ChamarAcbrAsync(
                        () => client.GetAsync($"api/nfe/{empresaKey}/{Uri.EscapeDataString(nota.IdNfe!)}", ct), ct);

                    if (resp.StatusCode == System.Net.HttpStatusCode.NotFound)
                        return SemAlteracao("Nota não localizada na NFE API.");
                    if (!resp.IsSuccessStatusCode)
                        throw new ConflictException(MensagemFalhaIntegracao((int)resp.StatusCode));

                    corpo = await resp.Content.ReadAsStringAsync(ct);
                    docItem = JsonDocument.Parse(corpo);
                }
                else
                {
                    var cnpj = await ObterCnpjEmpresaAsync(ct);
                    var ambiente = _configuration.GetSection("AcbrApi")["Ambiente"] ?? "homologacao";
                    var filtro = new { Top = 100, Skip = 0, CpfCnpj = cnpj, Ambiente = ambiente };

                    using var resp = await ChamarAcbrAsync(
                        () => client.PostAsJsonAsync($"api/nfe/{empresaKey}/listar", filtro, ct), ct);

                    if (!resp.IsSuccessStatusCode)
                        throw new ConflictException(MensagemFalhaIntegracao((int)resp.StatusCode));

                    var lista = await resp.Content.ReadAsStringAsync(ct);
                    using var docLista = JsonDocument.Parse(lista);
                    var referencia = $"NF-{nota.NumeroNota}";

                    if (docLista.RootElement.ValueKind == JsonValueKind.Object &&
                        docLista.RootElement.TryGetProperty("data", out var data) && data.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var it in data.EnumerateArray())
                        {
                            if (string.Equals(JsonStr(it, "referencia"), referencia, StringComparison.OrdinalIgnoreCase))
                            {
                                corpo = it.GetRawText();
                                docItem = JsonDocument.Parse(corpo);
                                break;
                            }
                        }
                    }

                    if (docItem is null)
                        return SemAlteracao("Nota não localizada na NFE API.");
                }

                var item = docItem.RootElement;
                var decisao = NotaFiscalSituacaoMapper.Decidir(JsonStr(item, "status"), nota.Status);

                if (!decisao.Alterou)
                    return SemAlteracao(decisao.Mensagem);

                var id = JsonStr(item, "id");
                if (!string.IsNullOrWhiteSpace(id) && string.IsNullOrWhiteSpace(nota.IdNfe)) nota.IdNfe = id;

                string? motivo = null;
                if (item.TryGetProperty("autorizacao", out var auth) && auth.ValueKind == JsonValueKind.Object)
                {
                    motivo = JsonStr(auth, "motivo_status");
                    if (decisao.NovoStatus == "AUTORIZADA")
                    {
                        var protocolo = JsonStr(auth, "numero_protocolo");
                        if (!string.IsNullOrWhiteSpace(protocolo)) nota.ProtocoloAutorizacao = protocolo;
                        var dataAut = JsonDate(auth, "data_evento");
                        if (dataAut.HasValue) nota.DataAutorizacao = dataAut.Value;
                    }
                }

                if (decisao.NovoStatus == "AUTORIZADA")
                {
                    var chave = JsonStr(item, "chave");
                    if (!string.IsNullOrWhiteSpace(chave)) nota.ChaveAcesso = chave;
                }

                var agora = DateTime.Now;
                var statusAnterior = nota.Status;
                nota.Status = decisao.NovoStatus;
                if (decisao.NovoStatus == "CANCELADA") nota.DataCancelamento = agora;
                nota.DataAlteracao = agora;
                nota.EnsureUpdateAudit(_currentUser);

                string? usuario = null;
                try { usuario = _currentUser.GetUsuarioLogadoId().ToString(); } catch (UnauthorizedAccessException) { }

                await _repo.AddEventoAsync(new NotaFiscalEvento
                {
                    IdNotaFiscal = nota.IdNotaFiscal,
                    DataEvento = agora,
                    TipoEvento = decisao.TipoEvento,
                    XmlRetorno = corpo,
                    Usuario = usuario
                }, ct);
                await _repo.SaveAsync(ct);

                if (decisao.NovoStatus == "AUTORIZADA")
                    await _receberGerador.AoAutorizarAsync(nota.IdNotaFiscal);
                else if (decisao.NovoStatus == "CANCELADA" && !string.Equals(statusAnterior, "CANCELADA", StringComparison.OrdinalIgnoreCase))
                    await _receberGerador.AposCancelarAsync(nota.IdNotaFiscal, true);

                var mensagem = decisao.NovoStatus == "REJEITADA" && !string.IsNullOrWhiteSpace(motivo)
                    ? $"{decisao.Mensagem} Motivo: {motivo}"
                    : decisao.Mensagem;

                return new NotaFiscalAtualizarSituacaoResponseDto { Status = nota.Status, Alterou = true, Mensagem = mensagem };
            }
            catch (JsonException)
            {
                throw new ConflictException("Resposta inválida da NFE API ao consultar a nota.");
            }
            finally
            {
                docItem?.Dispose();
            }
        }

        /// <summary>
        /// Lê a planilha de importação do despachante (layout do leitor legado) e devolve os itens da nota de importação
        /// (CFOP da natureza escolhida na tela, ex.: 3102) com os valores da DI, sem recalcular. O produto é localizado
        /// pelo código da planilha sem pontos (006022240100 => 00.602.224.01.00).
        /// </summary>
        public async Task<NotaFiscalImportacaoPreviewDto> ImportarItensPreviewAsync(
            IFormFile arquivo,
            CancellationToken ct)
        {
            if (arquivo is null || arquivo.Length == 0)
                throw new BadRequestException("Envie a planilha de importação (.xlsx).");

            await using var stream = arquivo.OpenReadStream();
            var (linhas, erros) = BLL.Importacao.PlanilhaImportacaoLeitor.Ler(stream);
            var result = new NotaFiscalImportacaoPreviewDto { Erros = erros };
            if (linhas.Count == 0) return result;

            static string Chave(string s) => new string(s.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
            var produtos = (await _repo.ListProdutosPorCodigosAsync(linhas.Select(l => Chave(l.CodigoProduto)), ct))
                .GroupBy(p => Chave(p.Codigo)).ToDictionary(g => g.Key, g => g.ToList());

            var seq = 0;
            foreach (var l in linhas)
            {
                if (!produtos.TryGetValue(Chave(l.CodigoProduto), out var achados) || achados.Count == 0)
                {
                    result.Erros.Add(new NotaFiscalImportacaoErroDto { Linha = l.Linha, Mensagem = $"Produto {l.CodigoProduto} não cadastrado." });
                    continue;
                }
                if (achados.Count > 1)
                {
                    result.Erros.Add(new NotaFiscalImportacaoErroDto { Linha = l.Linha, Mensagem = $"Código {l.CodigoProduto} corresponde a mais de um produto." });
                    continue;
                }
                var p = achados[0];
                var v = l.Valores;
                result.ItensValidos.Add(new NotaFiscalItemCreateDto
                {
                    Item = ++seq,
                    IdProduto = p.IdProduto,
                    CodigoProduto = p.Codigo,
                    DescricaoProduto = p.Descricao,
                    Ncm = l.Ncm.Length == 8 ? l.Ncm : p.Ncm,
                    Unidade = p.Unidade,
                    Quantidade = l.Quantidade,
                    // vProd da importação = BASE IPI (aduaneiro + II); o preço só exibe (a emissão usa o valor da planilha).
                    PrecoUnitario = Math.Round(v.BaseIpi / l.Quantidade, 5, MidpointRounding.AwayFromZero),
                    ValorProduto = v.BaseIpi,
                    ValorFrete = v.Frete,
                    ValorSeguro = v.Seguro,
                    ValorTotal = v.BaseIpi + v.Frete + v.Seguro,
                    PercentualIpi = v.PercentualIpi,
                    PercentualIcms = v.PercentualIcms,
                    Importacao = v
                });
            }

            var itens = result.ItensValidos.Select(i => i.Importacao!).ToList();
            result.Resumo = new NotaFiscalImportacaoResumoDto
            {
                NumerosDi = itens.Select(i => i.NumeroDi).Distinct().ToList(),
                PesoBruto = itens.Sum(i => i.PesoBruto),
                PesoLiquido = itens.Sum(i => i.PesoLiquido),
                ValorFrete = itens.Sum(i => i.Frete),
                ValorSeguro = itens.Sum(i => i.Seguro),
                ValorProdutos = itens.Sum(i => i.BaseIpi),
                ValorIpi = itens.Sum(i => i.ValorIpi),
                BaseIcms = itens.Sum(i => i.BaseIcms),
                ValorIcms = itens.Sum(i => i.ValorIcms),
                ValorNota = itens.Sum(i => i.BaseIcms)
            };
            return result;
        }

        /// <summary>
        /// indIEDest do destinatário PJ conforme o cadastro: IE com dígitos = contribuinte (1, envia a IE),
        /// "ISENTO" = 2, sem IE = não contribuinte (9). Sem IE enviada, a SEFAZ rejeita o indIEDest=1.
        /// </summary>
        internal static int ResolverIndIeDest(string? inscricaoEstadual, out string? ieEnvio)
        {
            // Fonte única (também usada pelo motor para decidir o DIFAL).
            return NfeCabecalhoRegras.IndIeDest(false, inscricaoEstadual, out ieEnvio);
        }

        /// <summary>
        /// ide.dhEmi. LEGADO: dEmi/dSaiEnt = data da propria NF (ZqryNfemissao), a mesma que gera dVenc/parcelas.
        /// Espelha o legado: usa a data da NF (hora = agora) quando ela e hoje ou passada (ate 29 dias) (a SEFAZ rejeita
        /// emissao futura e muito atrasada, rej. 228; aqui so se atraso < 30 dias); fora dessa janela mantem agora (data da NF segue valendo p/ parcelas).
        /// </summary>
        internal static DateTimeOffset ResolverDhEmi(DateOnly dataEmissao, DateTimeOffset agora)
        {
            var hoje = DateOnly.FromDateTime(agora.DateTime);
            var atraso = hoje.DayNumber - dataEmissao.DayNumber;
            if (atraso < 0 || atraso >= 30) return agora;
            return new DateTimeOffset(dataEmissao.ToDateTime(TimeOnly.FromDateTime(agora.DateTime)), agora.Offset);
        }

        /// <summary>Valor da reforma (IBS/CBS/IS) no total da nota (0 antes de 2027-01-01): mesma funcao que compoe ValorNota.</summary>
        internal static decimal CalcularValorReforma(NotaFiscal nota) => CalcularValorReforma(nota, nota.DataEmissao);

        /// <summary>Idem, decidindo a reforma pela data efetivamente transmitida no dhEmi.</summary>
        internal static decimal CalcularValorReforma(NotaFiscal nota, DateOnly dataTransmitida)
            => ReformaTributaria.CalcularValorReforma(dataTransmitida, nota.ValorCbs, nota.ValorIbsUf, nota.ValorIbsMunicipio, nota.ValorIs);

        /// <summary>
        /// ValorNota/receber foram calculados com DataEmissao; o XML usa a data do dhEmi. Se as duas caem em regimes
        /// diferentes da reforma (antes/depois de 2027-01-01) os totais divergiriam: bloqueia, sem alterar datas.
        /// </summary>
        internal static void ValidarMesmoRegimeDaReforma(DateOnly dataEmissaoNf, DateOnly dataTransmitida)
        {
            if (ReformaTributaria.IbsCbsCompoeTotal(dataEmissaoNf) != ReformaTributaria.IbsCbsCompoeTotal(dataTransmitida))
                throw new BadRequestException(
                    $"A data de emissão da NF ({dataEmissaoNf:dd/MM/yyyy}) e a data transmitida ({dataTransmitida:dd/MM/yyyy}) ficam em regimes diferentes da reforma tributária; ajuste a data da NF.");
        }

        /// <summary>
        /// Reforma a partir de 2027 (pela data transmitida):
        ///  - Importação (planilha do despachante): bloqueada — a NF-e de importação passa a exigir IBS/CBS-importação
        ///    e o PIS/COFINS-importação deixa de existir; o layout da planilha não traz esses valores;
        ///  - Simples: exige IBS/CBS do Simples calculado em todos os itens (alíquotas efetivas do mês cadastradas);
        ///  - Regime normal: exige IBS/CBS (CBS plena) calculado em todos os itens (alíquotas do ano cadastradas) e
        ///    PIS/COFINS sem valor (extintos).
        /// Antes de 2027 não bloqueia (regime normal informa IBS/CBS de teste; Simples não informa).
        /// </summary>
        internal static void ValidarReformaSuportada(string? regimeTributario, DateOnly dataTransmitida, IEnumerable<NotaFiscalItem> itens)
        {
            if (!ReformaTributaria.IbsCbsCompoeTotal(dataTransmitida)) return;
            var lista = itens.ToList();
            if (lista.Count > 0 && lista.All(i => i.Importacao != null))
                throw new BadRequestException(
                    "Importação a partir de 2027 ainda não suportada: a NF-e de importação passa a exigir IBS/CBS-importação " +
                    "(e o PIS/COFINS-importação deixa de existir), valores que a planilha do despachante atual não traz.");
            static bool Tem(NotaFiscalItem i, string tipo) => (i.NotaFiscalItemTributos ?? new List<NotaFiscalItemTributo>())
                .Any(t => string.Equals(t.TipoTributo?.Trim(), tipo, StringComparison.OrdinalIgnoreCase));
            itens = lista;
            if (string.Equals(regimeTributario?.Trim(), "SIMPLES", StringComparison.OrdinalIgnoreCase))
            {
                var semIbsCbs = itens.Where(i => (i.NotaFiscalItemTributos ?? new List<NotaFiscalItemTributo>())
                        .All(t => !string.Equals(t.TipoTributo?.Trim(), "CBS_SN", StringComparison.OrdinalIgnoreCase)))
                    .ToList();
                if (semIbsCbs.Count > 0)
                    throw new BadRequestException(
                        "Simples Nacional a partir de 2027: cadastre as alíquotas efetivas de IBS/CBS do mês de emissão " +
                        "(PUT /api/tributacao/simples-aliquotas) e recalcule a nota.");
                return;
            }
            if (lista.Any(i => !Tem(i, "CBS")))
                throw new BadRequestException(
                    $"Regime normal a partir de 2027: cadastre as alíquotas de IBS/CBS de {dataTransmitida.Year} " +
                    "(PUT /api/tributacao/ibscbs-aliquotas) e recalcule a nota.");
            var comPisCofins = lista.FirstOrDefault(i => (i.NotaFiscalItemTributos ?? new List<NotaFiscalItemTributo>())
                .Any(t => (string.Equals(t.TipoTributo?.Trim(), "PIS", StringComparison.OrdinalIgnoreCase)
                           || string.Equals(t.TipoTributo?.Trim(), "COFINS", StringComparison.OrdinalIgnoreCase)) && t.Valor != 0m));
            if (comPisCofins != null)
                throw new BadRequestException(
                    $"Item {comPisCofins.Item}: PIS/COFINS com valor em nota de {dataTransmitida.Year} (extintos a partir de 2027). Recalcule a nota.");
        }

        /// <summary>
        /// vNF transmitido (regra SEFAZ W16): produtos - desconto + frete + seguro + outras + IPI + ICMS-ST,
        /// menos o vICMSDeson (SUFRAMA). Sem II (importação ainda não suportada) e sem IBS/CBS (vão no vNFTot).
        /// </summary>
        internal static decimal CalcularVNfTransmitida(NotaFiscal nota, decimal vICMSDeson)
            => EhImportacao(nota)
                ? Math.Round(nota.NotaFiscalItems.Sum(i => i.Importacao!.BaseIcms), 2, MidpointRounding.AwayFromZero)
                : ReformaTributaria.DeduzirDesoneracaoIcms(
                Math.Round((nota.ValorProdutos + nota.ValorIpi + nota.ValorFrete + nota.ValorSeguro + nota.ValorDespesasAcessorias + nota.ValorIcmsSt) - nota.ValorDesconto, 2),
                vICMSDeson);

        /// <summary>Nota de importação: todos os itens com valores da planilha (vNF = Σ base do ICMS, como o legado).</summary>
        internal static bool EhImportacao(NotaFiscal nota)
            => nota.NotaFiscalItems.Count > 0 && nota.NotaFiscalItems.All(i => i.Importacao != null);

        /// <summary>
        /// ValorNota (base do receber) tem de ser igual ao vNF transmitido (+ IBS/CBS a partir de 2027). Se divergirem
        /// (ex.: II de importação, ainda não suportado), bloqueia ANTES da SEFAZ para nao transmitir cobranca diferente.
        /// </summary>
        internal static void ValidarTotalTransmitido(NotaFiscal nota, decimal vNF) => ValidarTotalTransmitido(nota, vNF, nota.DataEmissao);

        internal static void ValidarTotalTransmitido(NotaFiscal nota, decimal vNF, DateOnly dataTransmitida)
        {
            // Reforma (>= 2027-01-01): a UNICA diferenca permitida entre ValorNota e o vNF (mundo ICMS) sao os valores
            // IBS/CBS (vNFTot = vNF + reforma, enviado no XML). A ST ja esta no vNF; II continua bloqueando (vII nao transmitido).
            // Imposto Seletivo: o motor nao o gera e nao ha grupo IS por item no request -> bloqueia se > 0.
            if (ReformaTributaria.IbsCbsCompoeTotal(dataTransmitida) && nota.ValorIs != 0m)
                throw new BadRequestException("Imposto Seletivo (IS) ainda não suportado na emissão.");
            var valorNota = Math.Round(nota.ValorNota, 2, MidpointRounding.AwayFromZero);
            var totalEsperado = Math.Round(vNF + CalcularValorReforma(nota, dataTransmitida), 2, MidpointRounding.AwayFromZero);
            if (valorNota != totalEsperado)
            {
                var pt = System.Globalization.CultureInfo.GetCultureInfo("pt-BR");
                throw new BadRequestException(
                    $"O valor da nota ({valorNota.ToString("N2", pt)}) difere do que será transmitido: o vNF mais IBS/CBS ({totalEsperado.ToString("N2", pt)}). Recalcule a nota; importação (II) ainda não é suportada na emissão.");
            }
        }

        private async Task<EmitirNfeRequestLocal> BuildEmitirRequestAsync(NotaFiscal nota, NotaFiscalPreviewResponseDto? previewMotor, decimal vNF, decimal valorReforma, DateTimeOffset dhEmi, CancellationToken ct)
        {
            var vICMSDeson = previewMotor?.ValorDesoneracaoIcms ?? 0m;
            // Flag SUFRAMA explicito (mesmo do motor: Cliente.Suframa) OU desoneracao calculada.
            var suframa = (previewMotor?.Suframa ?? false) || vICMSDeson > 0m;
            var req = new EmitirNfeRequestLocal();

            req.Ambiente = _configuration.GetSection("AcbrApi")["Ambiente"] ?? "homologacao"; // ou "PRODUCAO" dependendo do ambiente configurado
            req.Referencia = $"NF-{nota.NumeroNota}";

            // InfNFe
            req.InfNFe.Ide.nNF = (int)nota.NumeroNota;
            req.InfNFe.Ide.serie = nota.Serie;
            if (int.TryParse(nota.Modelo, out var modelo)) req.InfNFe.Ide.mod = modelo;

            // Empresa (emitente): o regime do cadastro define CRT e a forma de tributar (Simples x normal).
            var empresa = await _empresaService.GetAsync(null, ct)
                ?? throw new BadRequestException("Cadastro da empresa não encontrado.");
            var crt = NfeCabecalhoRegras.Crt(empresa.Regime);
            var simples = crt == 1;
            string? ufEmitente = null;
            {
                var munEmp = await _municipiosRepo.GetByIdAsync(empresa.IdMunicipio, ct);
                if (munEmp != null)
                {
                    // cUF is UF code (use CodIbgeUf)
                    req.InfNFe.Ide.cUF = munEmp.CodIbgeUf ?? 0;
                    req.InfNFe.Ide.cMunFG = (munEmp.CodIbge ?? 0).ToString().PadLeft(7, '0');
                }

                // emit
                req.InfNFe.Emit.CNPJ = Regex.Replace(empresa.Cnpj ?? string.Empty, "\\D", string.Empty);
                req.InfNFe.Emit.xNome = empresa.RazaoSocial ?? string.Empty;
                req.InfNFe.Emit.xFant = empresa.NomeFantasia ?? string.Empty;
                req.InfNFe.Emit.IE = empresa.InscricaoEstadual ?? "";
                // Antes: int.TryParse(empresa.Regime) falhava ('S'/'P'/'R') e todo emitente saía com CRT 1 (Simples).
                req.InfNFe.Emit.CRT = crt;
                if (munEmp != null)
                {
                    ufEmitente = munEmp.Uf;
                    req.InfNFe.Emit.enderEmit.xLgr = empresa.Endereco ?? string.Empty;
                    req.InfNFe.Emit.enderEmit.nro = empresa.Numero.ToString();
                    req.InfNFe.Emit.enderEmit.xBairro = empresa.Bairro ?? string.Empty;
                    req.InfNFe.Emit.enderEmit.cMun = (munEmp.CodIbge ?? 0).ToString().PadLeft(7, '0');
                    req.InfNFe.Emit.enderEmit.xMun = munEmp.Nome ?? string.Empty;
                    req.InfNFe.Emit.enderEmit.UF = munEmp.Uf ?? string.Empty;
                    req.InfNFe.Emit.enderEmit.CEP = Regex.Replace(empresa.Cep ?? string.Empty, "\\D", string.Empty);
                }
            }

            // required fields to satisfy ACBr validation
            // cNF (código numérico da chave): determinístico por nota. Aleatório a cada chamada gerava uma chave
            // de acesso diferente em cada reenvio da mesma nota, derrotando a idempotência.
            var cNF = 10000000L + (nota.IdNotaFiscal * 2654435761L) % 90000000L;
            if (cNF == nota.NumeroNota) cNF++; // cNF não pode ser igual ao nNF
            req.InfNFe.Ide.cNF = cNF.ToString();
            req.InfNFe.Ide.natOp = nota.TipoOperacao ?? "VENDA";
            req.InfNFe.Ide.dhEmi = dhEmi;
            // tpNF/idDest: definidos pelos CFOPs dos itens + UF do destinatário (ver final do método).
            req.InfNFe.Ide.tpEmis = 1;
            req.InfNFe.Ide.tpAmb = req.Ambiente.Equals("producao", StringComparison.OrdinalIgnoreCase) ? 1 : 2;
            // Finalidade pelo CFOP (devolução => 4) + documentos referenciados (obrigatórios em 2/3/4). A nota guarda o
            // finNFe efetivo (a cobrança/tPag usa nota.Finalidade logo abaixo).
            var referencias = (nota.NotaFiscalReferencias ?? new List<NotaFiscalReferencia>()).Select(r => r.ChaveAcesso).ToList();
            nota.Finalidade = NfeCabecalhoRegras.Finalidade(
                (int)nota.Finalidade, nota.NotaFiscalItems.Select(i => i.Cfop), referencias.Count);
            req.InfNFe.Ide.finNFe = (int)nota.Finalidade;
            if (referencias.Count > 0)
                req.InfNFe.Ide.NFref = referencias.Select(c => new NFref { refNFe = c }).ToList();
            
            req.InfNFe.Ide.indPres = 0;
            req.InfNFe.Ide.procEmi = 0;

            // Totais
            req.InfNFe.Total.ICMSTot.vProd = nota.ValorProdutos;
            req.InfNFe.Total.ICMSTot.vFrete = nota.ValorFrete;
            req.InfNFe.Total.ICMSTot.vSeg = nota.ValorSeguro;
            req.InfNFe.Total.ICMSTot.vDesc = nota.ValorDesconto;
            req.InfNFe.Total.ICMSTot.vIPI = nota.ValorIpi;
            req.InfNFe.Total.ICMSTot.vOutro = nota.ValorDespesasAcessorias;
            // Calcular vNF conforme regra SEFAZ: vNF = vProd + vFrete + vSeg + vOutro - vDesc
            req.InfNFe.Total.ICMSTot.vNF = vNF;
            // RISCO FISCAL SUFRAMA (decisao do usuario, opcao A): vNF = formula - vICMSDeson (mesma regra do ValorNota/receber).
            // PORÉM o Det abaixo e FIXO (ICMSSN102/CSOSN 102, PIS/COFINS NT 07): nao envia vICMSDeson/CST 40/cBenef/motDesICMS=7/
            // indDeduzDeson=1 por item. Sem isso a SEFAZ tende a rejeitar (610 e vICMSDeson do total != soma dos itens) ate o
            // mapeamento de itens SUFRAMA ser construido (ver task-10a-report.md, RISCO FISCAL SUFRAMA).
            req.InfNFe.Total.ICMSTot.vICMSDeson = vICMSDeson;

            // Pagamento (tPag por CFOP) e cobrança cobr/fat/dup: parcelas da fonte única (mesmas do contas a receber), total = vNF.
            // Lança BadRequestException (antes da SEFAZ) se a NF exige cobrança e a condição de pagamento é inválida.
            // Reforma: vPag/fat/dup/parcelas (e o receber, via ValorNota) usam vNFTot = vNF + reforma; ICMSTot.vNF continua o vNF.
            // (UNVERIFIED: a doc/swagger nao diz se a soma de detPag/cobr e conferida contra vNF ou vNFTot; ver task-10c-report.)
            var vNFTot = Math.Round(vNF + valorReforma, 2, MidpointRounding.AwayFromZero);
            var cobranca = await _cobrancaNfe.MontarAsync(nota, vNFTot, vICMSDeson, suframa, ct);
            req.InfNFe.Pag = cobranca.Pag;
            req.InfNFe.Cobr = cobranca.Cobr;
            // Sem ajuste silencioso: dVenc anterior ao dhEmi transmitido bloqueia ANTES da SEFAZ (NF antiga ou condicao incoerente).
            CobrancaNfeBuilder.ValidarVencimentos(cobranca.Cobr, DateOnly.FromDateTime(req.InfNFe.Ide.dhEmi.DateTime));

            // Destinatario
            if (nota.IdDestinatario.HasValue)
            {
                // TipoDestinatario pode ser 'C' cliente ou 'F' fornecedor
                if ((nota.TipoDestinatario ?? "C").Equals("C", StringComparison.OrdinalIgnoreCase))
                {
                    var cliente = await _clientesService.GetByIdAsync(nota.IdDestinatario.Value, ct);
                    if (cliente != null)
                    {
                        req.InfNFe.Dest.xNome = cliente.Nome;
                        if (cliente.IdTipodocumento == 1) // CPF
                        {
                            req.InfNFe.Dest.CPF = cliente.Cpf;
                            req.InfNFe.Ide.indFinal = 1;
                        }
                        else
                        {
                            req.InfNFe.Dest.CNPJ = cliente.Cnpj;
                            req.InfNFe.Ide.indFinal = 0;
                        }

                        string? ieCliente = null;
                        req.InfNFe.Dest.indIEDest = cliente.IdTipodocumento == 2
                            ? ResolverIndIeDest(cliente.InscricaoEstadual, out ieCliente)
                            : 9; // pessoa física: não contribuinte
                        req.InfNFe.Dest.IE = req.InfNFe.Dest.indIEDest == 1 ? ieCliente : null;
                        // SEFAZ: operação com destinatário não contribuinte deve indicar consumidor final
                        if (req.InfNFe.Dest.indIEDest == 9) req.InfNFe.Ide.indFinal = 1;
                        var isuf = Regex.Replace(cliente.Suframa ?? string.Empty, "\\D", string.Empty);
                        if (isuf.Length > 0) req.InfNFe.Dest.ISUF = isuf;
                        if (cliente.Municipio != null)
                        {
                            var mun = cliente.Municipio;
                            // buscar codigo IBGE do municipio
                            var munEntity = await _municipiosRepo.GetByIdAsync(cliente.IdMunicipio, ct);
                            req.InfNFe.Dest.enderDest.xLgr = cliente.Endereco ?? string.Empty;
                            req.InfNFe.Dest.enderDest.nro = cliente.Numero.ToString();
                            req.InfNFe.Dest.enderDest.xBairro = cliente.Bairro ?? string.Empty;
                            req.InfNFe.Dest.enderDest.cMun = (munEntity?.CodIbge ?? 0).ToString().PadLeft(7, '0');
                            req.InfNFe.Dest.enderDest.xMun = mun.Nome;
                            req.InfNFe.Dest.enderDest.UF = mun.UF;
                            req.InfNFe.Dest.enderDest.CEP = Regex.Replace(cliente.Cep ?? string.Empty, "\\D", string.Empty);
                        }
                    }
                }
                else
                {
                    var forn = await _fornecedoresService.GetByIdAsync(nota.IdDestinatario.Value, ct);
                    if (forn != null)
                    {
                        req.InfNFe.Ide.indFinal = 0;
                        req.InfNFe.Dest.xNome = forn.Fantasia ?? forn.RazaoSocial ?? string.Empty;
                        req.InfNFe.Dest.CNPJ = forn.CpfCnpj;
                        req.InfNFe.Dest.indIEDest = ResolverIndIeDest(forn.Ie, out var ieForn);
                        req.InfNFe.Dest.IE = req.InfNFe.Dest.indIEDest == 1 ? ieForn : null;
                        if (req.InfNFe.Dest.indIEDest == 9) req.InfNFe.Ide.indFinal = 1;
                        var munEntity = await _municipiosRepo.GetByIdAsync(forn.IdMunicipio, ct);
                        req.InfNFe.Dest.enderDest.xLgr = forn.Endereco ?? string.Empty;
                        req.InfNFe.Dest.enderDest.nro = forn.Numero ?? string.Empty;
                        req.InfNFe.Dest.enderDest.xBairro = forn.Bairro ?? string.Empty;
                        req.InfNFe.Dest.enderDest.cMun = (munEntity?.CodIbge ?? 0).ToString().PadLeft(7, '0');
                        req.InfNFe.Dest.enderDest.xMun = munEntity?.Nome ?? string.Empty;
                        req.InfNFe.Dest.enderDest.UF = munEntity?.Uf ?? string.Empty;
                        req.InfNFe.Dest.enderDest.CEP = Regex.Replace(forn.Cep ?? string.Empty, "\\D", string.Empty);
                    }
                }
            }

            // Items
            // nItem da NF-e: sequencial de 1 a 990 na ordem dos itens (o Item gravado pode vir 0/duplicado).
            var numeroItem = 0;
            foreach (var it in nota.NotaFiscalItems.OrderBy(x => x.Item))
            {
                numeroItem++;
                var prodDto = await _produtosService.GetByIdAsync(it.IdProduto, ct);

                // Definir unidade tributável igual à unidade comercial, a menos que haja diferença
                var unidade = prodDto?.Unidade ?? it.Unidade ?? string.Empty;
                var qCom = it.Quantidade;
                var vUnCom = it.PrecoUnitario;
                var qTrib = qCom;
                var vUnTrib = vUnCom;
                // vProd deve ser qTrib * vUnTrib, arredondado para 2 casas decimais
                var vProd = Math.Round(qTrib * vUnTrib, 2);

                // Impostos: exatamente o que o motor calculou e gravou, no grupo da ACBr correspondente ao CST/CSOSN.
                var impostoItem = NfeImpostoMapper.Mapear(numeroItem, it.NotaFiscalItemTributos, simples);
                NfeCabecalhoRegras.ValidarCfopSt(numeroItem, it.Cfop, impostoItem.Imposto.ICMS.ICMS10 != null);

                var det = new Det
                {
                    nItem = numeroItem,
                    prod = new Prod
                    {
                        // Código do produto (como o legado), não o id interno.
                        cProd = FirstNonEmpty(it.CodigoProduto, prodDto?.Codigo) ?? it.IdProduto.ToString(),
                        xProd = prodDto?.Descricao ?? it.DescricaoProduto ?? string.Empty,
                        NCM = prodDto?.Ncm ?? it.Ncm ?? string.Empty,
                        CFOP = it.Cfop ?? string.Empty,
                        uCom = unidade,
                        qCom = qCom,
                        vUnCom = vUnCom,
                        vProd = vProd,
                        uTrib = unidade,
                        qTrib = qTrib,
                        vUnTrib = vUnTrib,
                        // Rateio do motor (AplicarTributosDoPreviewAsync): a soma dos itens fecha com o cabeçalho.
                        vFrete = NuloSeZero(it.ValorFrete),
                        vSeg = NuloSeZero(it.ValorSeguro),
                        vDesc = NuloSeZero(it.ValorDesconto),
                        vOutro = NuloSeZero(it.ValorOutrasDespesas),
                        CEST = FirstNonEmpty(Regex.Replace(it.Cest ?? string.Empty, "\\D", string.Empty)),
                        cBenef = impostoItem.CodigoBeneficio,
                        xPed = FirstNonEmpty(it.PedidoCliente?.Trim()),
                        nItemPed = int.TryParse(it.ItemPedidoCliente?.Trim(), out var nItemPed) && nItemPed > 0 ? nItemPed : null
                    },
                    imposto = impostoItem.Imposto
                };

                // Reforma (IBS/CBS): mapeia o que o motor gravou (sem recalcular). Regime normal desde 2026 (dever
                // documental desde 03/08/2026, Ato Conjunto RFB/CGIBS 4); Simples a partir de 2027 (gTribSN + cAtivSN).
                det.imposto.IBSCBS = IbsCbsNfeMapper.MapearItem(it.NotaFiscalItemTributos);
                if (simples && det.imposto.IBSCBS != null)
                    det.prod.cAtivSN = IbsCbsNfeMapper.AtividadeSimples(it.NotaFiscalItemTributos);

                // Importação (planilha do despachante): vProd = BASE IPI, DI/adi e Imposto de Importação.
                if (it.Importacao != null)
                {
                    det.prod.vProd = Math.Round(it.Importacao.BaseIpi, 2, MidpointRounding.AwayFromZero);
                    det.prod.vUnCom = det.prod.vUnTrib = Math.Round(det.prod.vProd / det.prod.qCom, 10, MidpointRounding.AwayFromZero);
                    det.prod.DI = new List<DI> { NfeComercioExteriorRegras.MontarDi(numeroItem, it.Importacao, nota.ComercioExterior) };
                    det.imposto.II = NfeComercioExteriorRegras.MontarII(it.NotaFiscalItemTributos)
                        ?? throw new BadRequestException($"Item {numeroItem}: Imposto de Importação não calculado. Recalcule a nota.");
                }

                req.InfNFe.Det.Add(det);
            }

            // tpNF/idDest pelos CFOPs + UF do destinatário (bloqueia combinações que a SEFAZ rejeitaria).
            var (tpNF, idDest) = NfeCabecalhoRegras.TipoEDestino(
                req.InfNFe.Det.Select(d => d.prod.CFOP), ufEmitente, req.InfNFe.Dest.enderDest.UF);
            req.InfNFe.Ide.tpNF = tpNF;
            req.InfNFe.Ide.idDest = idDest;

            // Exterior: destinatário estrangeiro (EXTERIOR/EX/país); exportação com o grupo exporta; importação
            // (entrada) não é consumidor final. Itens de importação exigem CFOP 3xxx e vice-versa.
            if (idDest == 3)
            {
                NfeComercioExteriorRegras.AplicarDestinatarioExterior(req.InfNFe.Dest, nota.ComercioExterior);
                if (tpNF == 1) req.InfNFe.Exporta = NfeComercioExteriorRegras.MontarExporta(nota.ComercioExterior);
                else req.InfNFe.Ide.indFinal = 0;
            }
            var importacao = EhImportacao(nota);
            if (importacao != (tpNF == 0 && idDest == 3))
                throw new BadRequestException(importacao
                    ? "Itens da planilha de importação exigem CFOP de importação (3xxx)."
                    : "CFOP de importação (3xxx) exige os itens lidos da planilha do despachante.");
            // Entrada: CST do IPI de entrada (o cadastro do produto guarda o de saída).
            if (tpNF == 0)
                foreach (var d in req.InfNFe.Det)
                {
                    if (d.imposto.IPI?.IPITrib is { } t) t.CST = NfeComercioExteriorRegras.CstIpiEntrada(t.CST);
                    if (d.imposto.IPI?.IPINT is { } n) n.CST = NfeComercioExteriorRegras.CstIpiEntrada(n.CST);
                }

            // IBS/CBS: totais somados dos itens, vItem por item e vNFTot = soma dos vItem (= vNF + IBS/CBS a partir de 2027).
            req.InfNFe.Total.IBSCBSTot = IbsCbsNfeMapper.MapearTotais(req.InfNFe.Det);
            if (req.InfNFe.Total.IBSCBSTot != null)
            {
                var compoe = ReformaTributaria.IbsCbsCompoeTotal(DateOnly.FromDateTime(dhEmi.DateTime));
                foreach (var d in req.InfNFe.Det) d.vItem = IbsCbsNfeMapper.ValorItem(d, compoe);
                var somaItens = req.InfNFe.Det.Sum(d => d.vItem ?? 0m);
                if (somaItens != vNFTot)
                    throw new BadRequestException(
                        $"Soma dos valores dos itens ({somaItens:N2}) difere do total da nota com IBS/CBS ({vNFTot:N2}). Recalcule a nota antes de emitir.");
                req.InfNFe.Total.vNFTot = vNFTot;
            }

            // Totais de ICMS/PIS/COFINS = soma dos grupos enviados nos itens (a SEFAZ confere item x total).
            NfeImpostoMapper.PreencherTotais(req.InfNFe.Total.ICMSTot, req.InfNFe.Det);
            req.InfNFe.Total.ICMSTot.vII = Math.Round(req.InfNFe.Det.Sum(d => d.imposto.II?.vII ?? 0m), 2, MidpointRounding.AwayFromZero);
            var vIpiItens = NfeImpostoMapper.SomarIpi(req.InfNFe.Det);
            if (vIpiItens != Math.Round(nota.ValorIpi, 2, MidpointRounding.AwayFromZero))
                throw new BadRequestException(
                    $"IPI dos itens ({vIpiItens:N2}) difere do IPI da nota ({nota.ValorIpi:N2}). Recalcule a nota antes de emitir.");
            if (Math.Abs(req.InfNFe.Total.ICMSTot.vICMSDeson - Math.Round(vICMSDeson, 2)) > 0.01m)
                throw new BadRequestException("ICMS desonerado dos itens difere do total da nota. Recalcule a nota antes de emitir.");
            // vST dos itens = ICMS-ST da nota (que compõe o vNF/ValorNota e as parcelas).
            if (req.InfNFe.Total.ICMSTot.vST != Math.Round(nota.ValorIcmsSt, 2, MidpointRounding.AwayFromZero))
                throw new BadRequestException(
                    $"ICMS-ST dos itens ({req.InfNFe.Total.ICMSTot.vST:N2}) difere do ICMS-ST da nota ({nota.ValorIcmsSt:N2}). Recalcule a nota antes de emitir.");
            ValidarDifalObrigatorio(req, simples);

            // Transporte: modalidade, transportadora e volumes do cabeçalho da nota.
            req.InfNFe.Transp = await MontarTransporteAsync(nota, ct);

            // Informações complementares: texto obrigatório do Simples (com crédito de ICMS) + observações da nota.
            var sn101 = req.InfNFe.Det.Select(d => d.imposto.ICMS.ICMSSN101).Where(g => g != null).ToList();
            var textoSimples = NfeCabecalhoRegras.TextoSimples(simples,
                sn101.Select(g => g!.pCredSN).FirstOrDefault(), sn101.Sum(g => g!.vCredICMSSN));
            var infCpl = NfeCabecalhoRegras.InformacoesComplementares(textoSimples, nota.Observacao, nota.ObservacaoAdicional);
            if (infCpl != null) req.InfNFe.InfAdic = new InfAdic { infCpl = infCpl };

            return req;
        }

        /// <summary>
        /// SEFAZ (rejeição 694): operação interestadual (idDest 2) com consumidor final não contribuinte (indFinal 1,
        /// indIEDest 9) exige o grupo ICMSUFDest nos itens com ICMS destacado. Bloqueia antes da SEFAZ.
        /// Simples Nacional: não gerado (cláusula 9ª do Conv. 93/15 suspensa pelo STF na ADI 5464) — confirmar com o contador.
        /// </summary>
        internal static void ValidarDifalObrigatorio(EmitirNfeRequestLocal req, bool simples)
        {
            var ide = req.InfNFe.Ide;
            if (simples || ide.idDest != 2 || ide.indFinal != 1 || req.InfNFe.Dest.indIEDest != 9) return;
            var faltando = req.InfNFe.Det
                .Where(d => d.imposto.ICMSUFDest == null
                            && ((d.imposto.ICMS.ICMS00?.vICMS ?? 0m) > 0m || (d.imposto.ICMS.ICMS90?.vICMS ?? 0m) > 0m))
                .Select(d => d.nItem).ToList();
            if (faltando.Count > 0)
                throw new BadRequestException(
                    $"Venda interestadual para não contribuinte exige DIFAL (ICMS da UF {req.InfNFe.Dest.enderDest.UF}), não calculado nos itens {string.Join(", ", faltando)}. " +
                    "Cadastre a alíquota interna da UF (tributacao/difal-uf) e recalcule a nota.");
        }

        private async Task<Transp> MontarTransporteAsync(NotaFiscal nota, CancellationToken ct)
        {
            var transp = new Transp { modFrete = NfeCabecalhoRegras.ModalidadeFrete(nota.TipoFrete) };

            if (nota.IdTransportadora is > 0)
            {
                var t = await _transportadorasService.GetByIdAsync(nota.IdTransportadora.Value, ct);
                if (t != null)
                {
                    var doc = Regex.Replace(t.Cnpj ?? string.Empty, "\\D", string.Empty);
                    var ie = Regex.Replace(t.InscricaoEstadual ?? string.Empty, "\\D", string.Empty);
                    transp.transporta = new Transporta
                    {
                        CNPJ = DocumentoUtils.IsValidCnpj(doc) ? doc : null, // placeholder (ex.: 00.000.000/0000-00 de "O PROPRIO") é rejeitado pela SEFAZ
                        xNome = FirstNonEmpty(t.RazaoSocial?.Trim()),
                        IE = ie.Length > 0 ? ie : null,
                        xEnder = FirstNonEmpty($"{t.Endereco} {t.Numero} {t.Bairro}".Trim()),
                        xMun = FirstNonEmpty(t.Municipio?.Nome),
                        UF = FirstNonEmpty(t.Municipio?.UF)
                    };
                }
            }

            int? qVol = int.TryParse(nota.QtdEspecie?.Trim(), out var q) && q > 0 ? q : null;
            var esp = FirstNonEmpty(nota.Especie?.Trim());
            if (qVol != null || esp != null || nota.PesoLiquido > 0m || nota.PesoBruto > 0m)
            {
                transp.vol = new List<Vol>
                {
                    new()
                    {
                        qVol = qVol,
                        esp = esp,
                        pesoL = nota.PesoLiquido > 0m ? Math.Round(nota.PesoLiquido, 3) : null,
                        pesoB = nota.PesoBruto > 0m ? Math.Round(nota.PesoBruto, 3) : null
                    }
                };
            }
            return transp;
        }

        private static string? FirstNonEmpty(params string?[] valores)
            => valores.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));

        private static decimal? NuloSeZero(decimal v) => v == 0m ? null : Math.Round(v, 2, MidpointRounding.AwayFromZero);

        public async Task<NotaFiscalEventoResponseDto> CancelarAsync(long idNotaFiscal, object request, CancellationToken ct)
        {
            var nota = await _repo.GetByIdForUpdateAsync(idNotaFiscal, ct);
            if (nota is null || string.IsNullOrEmpty(nota.IdNfe))
                throw new KeyNotFoundException("Nota fiscal não encontrada ou sem IdNfe.");

            // Bloqueia ANTES de chamar a SEFAZ se houver parcela baixada (estornar primeiro).
            await _receberGerador.AntesDeCancelarAsync(idNotaFiscal);

            var empresaKey = _configuration.GetAcbrEmpresaKey();
            var client = _httpFactory.CreateClient("AcbrApi");
            var response = await client.PostAsJsonAsync($"api/nfe/{empresaKey}/{nota.IdNfe}/cancelamento", request, ct);
            var responseBody = await response.Content.ReadAsStringAsync(ct);

            bool isSuccess = false;
            string tipoEvento = "4"; // 3 = CANCELADA, 4 = CANCELAMENTO REJEITADO
            string? usuario = null;
            string? motivo = null;
            try { usuario = _currentUser.GetUsuarioLogadoId().ToString(); } catch { }

            try
            {
                using var doc = JsonDocument.Parse(responseBody);
                var root = doc.RootElement;
                if (root.ValueKind == JsonValueKind.Object)
                {
                    // Só confirma o cancelamento com HTTP 2xx (a integração repassa o status real da NFE API)
                    if (response.IsSuccessStatusCode &&
                        root.TryGetProperty("status", out var st) && st.ValueKind == JsonValueKind.String &&
                        st.GetString()?.Equals("registrado", StringComparison.OrdinalIgnoreCase) == true &&
                        root.TryGetProperty("tipo_evento", out var te) && te.ValueKind == JsonValueKind.String &&
                        te.GetString() == "110111")
                    {
                        isSuccess = true;
                        tipoEvento = "3"; // CANCELADA
                        motivo = root.TryGetProperty("motivo_status", out var ms) && ms.ValueKind == JsonValueKind.String ? ms.GetString() : null;
                    }
                    if (root.TryGetProperty("error", out var err))
                    {
                        motivo = err.ValueKind == JsonValueKind.Object && err.TryGetProperty("message", out var m) && m.ValueKind == JsonValueKind.String ? m.GetString() : null;
                        tipoEvento = "4"; // CANCELAMENTO REJEITADO
                    }
                }
            }
            catch { }

            // Só altera status se sucesso
            if (isSuccess)
            {
                nota.Status = "CANCELADA";
                nota.DataCancelamento = DateTime.Now;
                nota.UsuarioCancelamento = usuario;
                nota.MotivoCancelamento = motivo;
                nota.DataAlteracao = DateTime.Now;
                nota.EnsureUpdateAudit(_currentUser);
            }
            else
            {
                nota.DataAlteracao = DateTime.Now;
                nota.EnsureUpdateAudit(_currentUser);
            }

            var evento = new NotaFiscalEvento
            {
                IdNotaFiscal = nota.IdNotaFiscal,
                DataEvento = DateTime.Now,
                TipoEvento = tipoEvento,
                XmlRetorno = responseBody,
                Usuario = usuario
            };
            await _repo.AddEventoAsync(evento, ct);
            await _repo.SaveAsync(ct);

            if (isSuccess)
                await _receberGerador.AposCancelarAsync(nota.IdNotaFiscal, false);

            var dto = new NotaFiscalEventoResponseDto
            {
                IdNotaFiscalEvento = evento.IdNotaFiscalEvento,
                DataEvento = evento.DataEvento,
                TipoEvento = MapTipoEvento(tipoEvento),
                Usuario = usuario,
                XmlRetorno = responseBody
            };
            if (!string.IsNullOrWhiteSpace(motivo))
            {
                dto.Summary = motivo;
                dto.Errors = new List<string> { motivo };
            }
            return dto;
        }

        public async Task<NotaFiscalEventoResponseDto> CartaCorrecaoAsync(long idNotaFiscal, object request, CancellationToken ct)
        {
            var nota = await _repo.GetByIdForUpdateAsync(idNotaFiscal, ct);
            if (nota is null || string.IsNullOrEmpty(nota.IdNfe))
                throw new KeyNotFoundException("Nota fiscal não encontrada ou sem IdNfe.");

            var empresaKey = _configuration.GetAcbrEmpresaKey();
            var client = _httpFactory.CreateClient("AcbrApi");
            var response = await client.PostAsJsonAsync($"api/nfe/{empresaKey}/{nota.IdNfe}/carta-correcao", request, ct);
            var responseBody = await response.Content.ReadAsStringAsync(ct);


            bool isSuccess = false;
            string tipoEvento = "5"; // 5 = CARTA CORRECAO
            string? usuario = null;
            string? motivo = null;
            try { usuario = _currentUser.GetUsuarioLogadoId().ToString(); } catch { }

            try
            {
                using var doc = JsonDocument.Parse(responseBody);
                var root = doc.RootElement;
                if (root.ValueKind == JsonValueKind.Object)
                {
                    // Sucesso: status registrado e tipo_evento 110110
                    if (root.TryGetProperty("status", out var st) && st.ValueKind == JsonValueKind.String &&
                        st.GetString()?.Equals("registrado", StringComparison.OrdinalIgnoreCase) == true &&
                        root.TryGetProperty("tipo_evento", out var te) && te.ValueKind == JsonValueKind.String &&
                        te.GetString() == "110110")
                    {
                        isSuccess = true;
                        tipoEvento = "5"; // CARTA CORRECAO
                        motivo = root.TryGetProperty("motivo_status", out var ms) && ms.ValueKind == JsonValueKind.String ? ms.GetString() : null;
                    }
                    // Se não for sucesso, verifica erro
                    else if (root.TryGetProperty("error", out var err))
                    {
                        motivo = err.TryGetProperty("message", out var m) && m.ValueKind == JsonValueKind.String ? m.GetString() : null;
                        // tipoEvento permanece "5" para carta de correção rejeitada
                    }
                }
            }
            catch { }

            nota.DataAlteracao = DateTime.Now;
            nota.EnsureUpdateAudit(_currentUser);

            var evento = new NotaFiscalEvento
            {
                IdNotaFiscal = nota.IdNotaFiscal,
                DataEvento = DateTime.Now,
                TipoEvento = tipoEvento,
                XmlRetorno = responseBody,
                Usuario = usuario
            };
            await _repo.AddEventoAsync(evento, ct);
            await _repo.SaveAsync(ct);

            var dto = new NotaFiscalEventoResponseDto
            {
                IdNotaFiscalEvento = evento.IdNotaFiscalEvento,
                DataEvento = evento.DataEvento,
                TipoEvento = MapTipoEvento(tipoEvento),
                Usuario = usuario,
                XmlRetorno = responseBody
            };
            if (!string.IsNullOrWhiteSpace(motivo))
            {
                dto.Summary = motivo;
                if (!isSuccess)
                {
                    dto.Errors = new List<string> { motivo };
                }
            }
            return dto;
        }

        public async Task<byte[]> ObterCartaCorrecaoPdfAsync(long idNotaFiscal, CancellationToken ct)
        {
            var nota = await _repo.GetByIdAsync(idNotaFiscal, ct);
            if (nota is null || string.IsNullOrEmpty(nota.IdNfe))
                throw new KeyNotFoundException("Nota fiscal não encontrada ou sem IdNfe.");

            var empresaKey = _configuration.GetAcbrEmpresaKey();
            var client = _httpFactory.CreateClient("AcbrApi");
            var pdfBytes = await client.GetByteArrayAsync($"api/nfe/{empresaKey}/{nota.IdNfe}/carta-correcao/pdf", ct);
            return pdfBytes;
        }
    }
}