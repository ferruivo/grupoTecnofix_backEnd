# Módulo Financeiro (Backend) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Entregar no backend `GrupoTecnofix_Api` contas a pagar, contas a receber (gerado após NF-e autorizada) e cobrança bancária por provedores plugáveis (Itaú CNAB 400 primeiro), com a mesma saída final do legado Delphi.

**Architecture:** Módulo Financeiro nas camadas atuais (Controller → BLL Service → Repository → Dtos/Profile), com lógica pura isolada e testável (`ParcelaCalculator`, provedores de cobrança). Cobrança via `IProvedorCobranca` escolhido por `ContaBancaria.Provedor`. Baixas são lançamentos por evento (nada é sobrescrito).

**Tech Stack:** .NET 8, EF Core 8 (SQL Server, DB-first), AutoMapper, ClosedXML, QuestPDF, xUnit (novo projeto de testes).

**Spec:** `docs/superpowers/specs/2026-12-02-financeiro-design.md` (ler inteiro, principalmente §7, §11 e §12). Front-end (admin-hub) terá plano próprio depois.

## Global Constraints
- Responder/comentar em pt-BR; seguir o padrão de Transportadoras (`Controllers/TransportadorasController.cs`, `BLL/Services/TransportadorasService.cs`, `Data/Repositories/TransportadorasRepository.cs`, `Dtos/Transportadora/`, `Mappings/TransportadorasProfile.cs`) e registrar `AddScoped`/`AddProfile` em `Program.cs`.
- `Models/` e `Data/AppDbContext.cs` só mudam por re-scaffold (nunca à mão); **parar e avisar o usuário antes de rodar o scaffold**.
- Nunca ler/copiar credenciais de `appsettings*.json`, `Scaffold.txt` ou consoles legados.
- Paginação: `pageSize` máx 200. Erros: `ConflictException` (409), `KeyNotFoundException`. Valores monetários `decimal(18,2)`; arredondamento `MidpointRounding.AwayFromZero`.
- Permissões: policies `financeiro.<área>.read|create|update|delete` + `financeiro.baixar`, `financeiro.estornar`; novas entradas na lista `novasPermissoes` de `Auth/DbSeed.cs`.
- Consultas sempre parametrizadas (EF/LINQ); nenhuma concatenação de SQL.
- **Não fazer commit** (CLAUDE.md: commits só quando o usuário pedir). Ao fim de cada task, rodar o build e só reportar.
- Build: `dotnet build "Grupotecnofix - Web/BackEnd/GrupoTecnofix_Api.csproj"`; testes: `dotnet test "Grupotecnofix - Web/BackEnd/GrupoTecnofix_Api.Tests"`.
- Regras de negócio do legado a reproduzir estão no spec §12; código legado de referência em `d:\Work\Fontes\Tecnofix\tecnofix\` (`UNotaFiscalVenda.pas:540-650`, `UComunicaSefaz.pas:434-458,1750-1819`, `URemessaBanco.pas:169-416`, `UBaixaBanco.pas:85-236`, `UContasPagar.pas`, `UBaixaContaPagar.pas`, `UContasReceber.pas`) — arquivos em Windows-1252, só leitura.

## Review Focus
1. Mesma NF autorizada duas vezes (job de status + emissão): não pode duplicar título (teste de idempotência — Task 6).
2. `Venc` vazio entre preenchidos, total 0 ou condição de pagamento inexistente: não gera nada, registra pendência, não derruba a autorização (Task 2, 6).
3. Retorno com arquivo vazio, linhas curtas, encoding estranho ou reenviado: erro claro / sem baixa dupla (Task 9).
4. Duas baixas simultâneas na mesma parcela: apenas uma vence (concorrência, Task 5).
5. NF com número > 6 dígitos ou texto com acento/ç na remessa: não corromper o layout de posição fixa (Task 8).

---

### Task 1: Projeto de testes e DDL
**Files:**
- Create: `GrupoTecnofix_Api.Tests/GrupoTecnofix_Api.Tests.csproj` (xUnit, referencia `GrupoTecnofix_Api.csproj`)
- Modify: `GrupoTecnofix_Api.csproj` (adicionar `<Compile Remove="GrupoTecnofix_Api.Tests/**" />`, como já é feito com `AcbrApi_integration`)
- Create: `Database/Financeiro/001_financeiro.sql`

**Interfaces:**
- Produces: tabelas `ContaBancaria`, `PlanoConta`, `TipoPagamento`, `TituloReceber`, `ParcelaReceber`, `BaixaReceber`, `TituloPagar`, `ParcelaPagar`, `BaixaPagar`, `Remessa`, `RemessaItem`, `Retorno`, `RetornoItem`, `PendenciaFinanceira`, `ClienteDiaPagamento`, conforme spec §6, §11 e §12. Índices únicos: `ParcelaReceber(ChaveIdempotencia)`, `Retorno(IdContaBancaria, HashArquivo)`, `ClienteDiaPagamento(IdCliente)`. `ParcelaReceber` tem coluna `RowVersion` (concorrência). `ContaBancaria` guarda `Provedor`, `ProximaSequenciaRemessa`, `EstrategiaNossoNumero` ('NF_PARCELA'|'SEQUENCIAL'), `JurosMesPercentual`, `MultaPercentual`, `DiasCarencia`, `Padrao` (bool por empresa).

- [ ] **Step 1:** Criar o projeto de testes e confirmar `dotnet test` roda com 0 testes.
- [ ] **Step 2:** Escrever o DDL (chaves, FKs para `Cliente`, `Fornecedore`, `NotaFiscal`, `Empresa`, `Usuario` existentes — conferir nomes reais em `Models/`; colunas de auditoria `DataCadastro`, `IdUsuarioCadastro`, `DataAlteracao`, `IdUsuarioAlteracao` como nas demais tabelas).
- [ ] **Step 3:** **PARAR e pedir ao usuário** para aplicar o DDL no SQL Server e rodar o re-scaffold (avisar que sobrescreve `Models/` e `AppDbContext`). Retomar só depois de os DbSets novos existirem.
- [ ] **Step 4:** `dotnet build` verde com os novos Models.

### Task 2: ParcelaCalculator (lógica pura)
**Files:**
- Create: `BLL/Financeiro/ParcelaCalculator.cs`, `BLL/Financeiro/ParcelaModels.cs`
- Test: `GrupoTecnofix_Api.Tests/Financeiro/ParcelaCalculatorTests.cs`

**Interfaces:**
- Produces:
  `record ParcelaInput(decimal Total, DateOnly Emissao, string?[] Venc /*6 posições*/, bool VencimentoPorDiaDoMes /*Forames=='S'*/, int? DiaSemanaPagamento /*1=domingo..7=sábado, convenção Delphi*/)`
  `record ParcelaCalculada(int Numero /*1..6*/, char Desdobramento /*A..F*/, decimal Valor, DateOnly Vencimento)`
  `static IReadOnlyList<ParcelaCalculada> ParcelaCalculator.Calcular(ParcelaInput input)`
  Lança `ArgumentException` se não houver nenhuma `Venc` preenchida ou `Total <= 0`.

- [ ] **Step 1: Escrever os testes (falhando)**, com estes valores exatos:
  - `Divide_em_centavos_resto_na_ultima`: Total 100.01, Venc ["30","60"], emissão 2026-12-02 → valores 50.00 e 50.01.
  - `Venc_vazio_no_meio_conta_apenas_preenchidos`: Venc ["30","","60"] → 2 parcelas, números 1 e 2 (desdobramento A,B) — igual ao legado, que conta não-vazios.
  - `Prazo_em_dias_sem_dia_de_pagamento`: emissão 2026-12-02, Venc ["30"] → 2027-01-01.
  - `Prazo_em_dias_avanca_para_dia_da_semana`: mesmo caso com `DiaSemanaPagamento=2` (segunda) → 2027-01-04; com 7 (sábado) → 2027-01-02; com 6 (sexta) → 2027-01-01 (não avança).
  - `Dia_do_mes_vira_o_ano_e_limita_ultimo_dia`: `VencimentoPorDiaDoMes=true`, emissão 2026-12-02, Venc ["31","31"] → 2027-01-31 e 2027-02-28.
  - `Sem_vencimento_ou_total_invalido_lanca`: total 0 e Venc todo vazio lançam `ArgumentException`.
- [ ] **Step 2:** Rodar os testes e ver falhar.
- [ ] **Step 3:** Implementar `Calcular`. Algoritmo: parcelas = posições não vazias de `Venc` em ordem (A..F pela ordem); valor = `Math.Round(Total/n,2)` e a última recebe `Total - soma anteriores`; prazo em dias = emissão + `int.Parse(venc)`, depois avança dia a dia até `DiaSemana` casar (convenção Delphi: `(int)DayOfWeek + 1`), no máximo 7 passos; dia do mês: 1ª parcela no mês seguinte à emissão, cada parcela seguinte +1 mês, dia = `Math.Min(venc, DateTime.DaysInMonth)`.
- [ ] **Step 4:** Testes passam.

### Task 3: Cadastros — ContaBancaria
**Files:** Create `Controllers/ContasBancariasController.cs`, `BLL/Interfaces/IContasBancariasService.cs`, `BLL/Services/ContasBancariasService.cs`, `Data/Interface/IContasBancariasRepository.cs`, `Data/Repositories/ContasBancariasRepository.cs`, `Dtos/ContaBancaria/{Create,Update,List,Excel}Dto.cs`, `Mappings/ContasBancariasProfile.cs`; Modify `Program.cs`, `Auth/DbSeed.cs`. Test: `Financeiro/ContasBancariasServiceTests.cs` (com `UseInMemoryDatabase`/fakes).

**Interfaces:**
- Produces: `IContasBancariasService.GetContaPadraoAsync(int idEmpresa): Task<ContaBancaria>` (lança `KeyNotFoundException` se não houver) e endpoints padrão do CLAUDE.md em `/contas-bancarias`. Regra: só uma conta `Padrao` por empresa; `ProximaSequenciaRemessa` editável por `PUT` com permissão `financeiro.cobranca.update` e auditado.

- [ ] **Step 1:** Testes: criar conta padrão; marcar segunda como padrão desmarca a primeira; `GetContaPadraoAsync` sem conta lança.
- [ ] **Step 2:** Ver falhar → implementar seguindo Transportadoras → ver passar → `dotnet build`.

### Task 4: Cadastros — PlanoConta e TipoPagamento
**Files:** mesmos 6 artefatos por entidade (`PlanosContaController`, `TiposPagamentoController`…) + Program.cs + DbSeed. Plano de conta hierárquico (grupo/sub1/sub2 + natureza 'F'|'V'|'I').
- [ ] **Step 1:** Teste: plano filho exige pai existente e mesma natureza do pai.
- [ ] **Step 2:** Falhar → implementar → passar → build. `GET /lookup` em ambos.

### Task 5: Contas a Receber — CRUD, baixa, estorno, lote
**Files:** `Controllers/TitulosReceberController.cs`, `BLL/Services/TitulosReceberService.cs` (+ interface), `Data/Repositories/TitulosReceberRepository.cs`, Dtos `TituloReceber/*` (+ `BaixaReceberDto`, `BaixaLoteDto`), `Mappings/TitulosReceberProfile.cs`, Program.cs, DbSeed. Test: `Financeiro/TitulosReceberServiceTests.cs`.

**Interfaces:**
- Produces: `BaixarAsync(int idParcela, BaixaReceberDto dto)`, `BaixarLoteAsync(IEnumerable<int> idsParcela, DateOnly dataPagamento, int idContaBancaria)`, `EstornarAsync(int idBaixa, string motivo)`, `Task<decimal> CalcularSugestaoAsync(int idParcela, DateOnly dataPagamento)` (valor = saldo + juros − desconto; juros por dias corridos após carência da conta).
  Baixa grava `BaixaReceber` (PAGAMENTO/JUROS/DESCONTO), reduz saldo; estorno grava `ESTORNO` e restaura saldo. Chave de lote = **id da parcela**.

- [ ] **Step 1:** Testes: baixa total zera saldo e status PAGA; baixa em parcela já paga → `ConflictException`; estorno restaura saldo e mantém histórico (2 linhas em `BaixaReceber`); lote baixa só as parcelas informadas mesmo com mesmo vencimento; **concorrência**: duas baixas simultâneas na mesma parcela (usar `RowVersion`, uma lança `ConflictException`); sugestão de juros respeita `DiasCarencia`.
- [ ] **Step 2:** Falhar → implementar → passar → build. Endpoints: `POST /parcelas-receber/{id}/baixar`, `POST /parcelas-receber/baixar-lote`, `POST /baixas-receber/{id}/estornar` (policies `financeiro.baixar`/`financeiro.estornar`).

### Task 6: Geração do receber após autorização da NF-e
**Files:** Create `BLL/Financeiro/ReceberGeradorService.cs` (+ `IReceberGeradorService`), `ClienteDiaPagamento` cadastro mínimo (`Controllers/ClienteDiaPagamentoController.cs` + camadas, 1 registro por cliente), `Controllers/PendenciasFinanceirasController.cs`; Modify `BLL/Services/NotaFiscalService.cs` (pontos de autorização: `EmitirReservadaAsync` ~l.756 e `AtualizarSituacaoAsync` ~l.952-962; cancelamento: `CancelarAsync` ~l.1271 e `AddEventoAsync` ~l.532). Test: `Financeiro/ReceberGeradorServiceTests.cs`.

**Interfaces:**
- Consumes: `ParcelaCalculator.Calcular` (Task 2), `IContasBancariasService.GetContaPadraoAsync` (Task 3).
- Produces: `Task<ResultadoGeracao> GerarDaNotaAsync(int idNotaFiscal)` (idempotente, transacional; `ResultadoGeracao{Gerou, JaExistia, PendenciaId?}`), `Task CancelarParcelasEmAbertoAsync(int idNotaFiscal)`, `Task<bool> TemParcelaBaixadaAsync(int idNotaFiscal)`. Base de valor = total da NF autorizada (conferir se `NotaFiscal.ValorNota` inclui ajustes SUFRAMA; senão usar vNF do XML autorizado — spec §12). Só gera se `Cfop.Venda == "S"` via `NotaFiscal.IdNaturezaOperacao`. `ChaveIdempotencia = $"{idNotaFiscal}:{numeroParcela}"`. Falha → grava `PendenciaFinanceira` e **não** reverte a autorização.

- [ ] **Step 1:** Testes: autorizar duas vezes gera uma só vez (JaExistia=true); CFOP `Venda != 'S'` não gera; condição inexistente / Venc vazio / total 0 → pendência, sem exceção; cliente com dia de pagamento aplica ajuste; 6 parcelas A..F; `CancelarParcelasEmAbertoAsync` cancela abertas e preserva baixadas; `TemParcelaBaixadaAsync`.
- [ ] **Step 2:** Falhar → implementar o serviço → passar.
- [ ] **Step 3:** Em `NotaFiscalService`: chamar `GerarDaNotaAsync` imediatamente após persistir `AUTORIZADA` nos dois pontos (try/catch → pendência); em `CancelarAsync` **antes** do POST à SEFAZ, se `TemParcelaBaixadaAsync` lançar `ConflictException("Estorne as baixas antes de cancelar")`; após cancelamento confirmado (e em `AddEventoAsync`) chamar `CancelarParcelasEmAbertoAsync`; evento externo com parcela baixada → `PendenciaFinanceira` tipo `CANCELADA_COM_BAIXA`.
- [ ] **Step 4:** Endpoints `POST /notas-fiscais/{id}/gerar-receber` (reprocessar) e `GET /pendencias-financeiras`. Build verde.

### Task 7: Contas a Pagar
**Files:** `TitulosPagarController`, `TitulosPagarService`, repo, Dtos (`TituloPagar/*`, `BaixaPagarDto`), `TitulosPagarProfile`, Program.cs, DbSeed. Test: `Financeiro/TitulosPagarServiceTests.cs`.

**Interfaces:**
- Produces: `CriarAsync(TituloPagarCreateDto)` com geração de parcelas (`Quantidade`, `PrimeiroVencimento`, `IntervaloDias` default 30; ou por condição de pagamento via `ParcelaCalculator`), `BaixarLoteAsync`, `EstornarAsync` (mesma semântica da Task 5), filtros `vencidas`/`aVencer`, flag `ForaDoFluxo`; parcela paga não edita (`ConflictException`).
- [ ] **Step 1:** Testes: 3 parcelas intervalo 30 com soma = total; editar parcela paga → 409; estorno mantém histórico; filtro vencidas só retorna não pagas.
- [ ] **Step 2:** Falhar → implementar → passar → build. Permissão de baixa/estorno: `financeiro.baixar`/`financeiro.estornar` (legado: nível 1 ou 3).

### Task 8: Cobrança — contrato e Cnab400Itau (remessa)
**Files:** Create `BLL/Cobranca/IProvedorCobranca.cs`, `BLL/Cobranca/ProvedorCobrancaFactory.cs`, `BLL/Cobranca/Cnab400Itau.cs`, `BLL/Services/RemessasService.cs` (+ interface), `Controllers/RemessasController.cs`, `Data/Repositories/RemessasRepository.cs`, Dtos `Remessa/*`, Program.cs, DbSeed. Test: `Cobranca/Cnab400ItauRemessaTests.cs`.

**Interfaces:**
- Produces: `interface IProvedorCobranca { string Codigo; ProvedorCapacidades Capacidades; ArquivoRemessa GerarRemessa(ContaBancaria conta, IReadOnlyList<ParcelaParaRemessa> parcelas, int sequencial); ResultadoRetorno LerRetorno(ContaBancaria conta, Stream arquivo); }`; `record ArquivoRemessa(string NomeArquivo, byte[] Conteudo, IReadOnlyList<RemessaItemInfo> Itens)`; `IProvedorCobranca ProvedorCobrancaFactory.Obter(string codigo)` ('CNAB400_ITAU'); `string NossoNumeroBuilder.Montar(string estrategia, int numeroNf, int numeroParcela, long? sequencial)`.
  Layout/posições/nosso número/carteira/ocorrência `01`/documento `%-10s` seguem `URemessaBanco.pas:169-316` e `:240-250`; juros/multa vêm da conta (legado: 0,00166666/dia fixo = referência de teste); saída ASCII 400 colunas/linha, acentos removidos, truncamento por campo.
  `RemessasService.GerarAsync(int idConta, IReadOnlyList<int> idsParcela)`: elegíveis = abertas, sem remessa vigente; incrementa `ProximaSequenciaRemessa` na mesma transação; grava `Remessa`+`RemessaItem` (conteúdo + hash).
- [ ] **Step 1:** Antes de testar, extrair do legado (leitura do código, **não** executar nada) um caso de referência: NF 12345, parcela B, valor 100,00, vencimento 2027-01-04 → linha esperada (posições-chave), e usar como *golden test*. Documentar a origem no teste.
- [ ] **Step 2:** Testes: toda linha tem 400 caracteres; header/trailer/sequencial de registro; NF com 7+ dígitos → `ConflictException` (não corrompe layout); acentos/ç no nome do sacado saem sem acento; estratégia `NF_PARCELA` determinística; remessa de parcela já remetida → 409.
- [ ] **Step 3:** Falhar → implementar → passar → build. Endpoints: `POST /remessas`, `GET /remessas`, `GET /remessas/{id}/arquivo`.

### Task 9: Retorno bancário
**Files:** Create `BLL/Cobranca/Cnab400ItauRetorno.cs` (parte de `Cnab400Itau`), `BLL/Services/RetornosService.cs` (+ interface), `Controllers/RetornosController.cs`, repo, Dtos `Retorno/*`, Program.cs, DbSeed. Test: `Cobranca/Cnab400ItauRetornoTests.cs`, `Financeiro/RetornosServiceTests.cs`.

**Interfaces:**
- Consumes: `IProvedorCobranca.LerRetorno` (Task 8), `TitulosReceberService.BaixarAsync` (Task 5).
- Produces: `record OcorrenciaRetorno(string NossoNumero, TipoOcorrencia Tipo /*LIQUIDADO, ENTRADA_CONFIRMADA, REJEITADO, BAIXADO, PROTESTADO, OUTRA*/, decimal ValorPago, decimal Juros, decimal Desconto, DateOnly? DataPagamento, string? Erro)`; `Task<RetornoResultadoDto> RetornosService.ProcessarAsync(int idConta, IFormFile arquivo)`. Regras do legado: ocorrências 6–8 = liquidação; 3 = rejeição (libera reenvio da parcela); data de pagamento do arquivo; juros/descontos ÷100. Casa por **nosso número da parcela** (inclusive F); nosso número desconhecido ou parcela já paga → item "DIVERGENCIA" sem erro; hash do arquivo repetido → `ConflictException`; limite de upload 2 MB; validar header 400 antes de processar.
- [ ] **Step 1:** Testes: retorno liquida parcelas A..F; reenvio do mesmo arquivo → 409; nosso número desconhecido → divergência e demais itens processam; rejeição libera reenvio; arquivo vazio/linha com tamanho ≠ 400/encoding inválido → erro claro sem baixar nada (transação); duas parcelas com mesmo vencimento na mesma NF não se afetam.
- [ ] **Step 2:** Falhar → implementar → passar → build.

### Task 10: Cobrança no XML da NF-e e fluxo de caixa/relatórios
**Files:** Modify `BLL/Services/NotaFiscalService.cs` (`BuildEmitirRequestAsync` ~l.1108-1126) e DTOs de emissão; Create `BLL/Services/FluxoFinanceiroService.cs`, `Controllers/FinanceiroController.cs`, `BLL/Templates/ResumoTitulosPdfBuilder.cs`. Test: `Financeiro/FluxoFinanceiroServiceTests.cs`.
- [ ] **Step 1:** **Carregar a skill `acbr-nfe` antes de tocar o XML.** As parcelas de `cobr/dup` e o receber saem do **mesmo** `ParcelaCalculator` (spec §12); reproduzir `tPag` por CFOP e a regra SUFRAMA do legado (`UComunicaSefaz.pas:1750-1819`) apenas onde a SEFAZ aceitar; divergência de soma das duplicatas vs vNF → parar e perguntar ao usuário.
- [ ] **Step 2:** Teste: fluxo previsto agrupa parcelas abertas por vencimento e conta, excluindo `ForaDoFluxo`; saldo acumulado correto (valores exatos em 3 parcelas de exemplo).
- [ ] **Step 3:** Falhar → implementar `GET /financeiro/fluxo`, export Excel (ClosedXML) e PDF resumo CP/CR → passar → build.

### Task 11: Verificação final
- [ ] **Step 1:** `dotnet build` e `dotnet test` verdes; resumir saída (usar o agente `executor`).
- [ ] **Step 2:** Usar o agente `revisor` no diff (permissões faltando em algum endpoint, segredo vazando, SQL concatenado).
- [ ] **Step 3:** Conferir cada seção do spec (§2 anti-objetivos, §7, §9, §12) contra o código e listar lacunas ao usuário.
