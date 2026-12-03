# Módulo Financeiro — Desenho

Data: 2026-12-02 · Status: rascunho para aprovação

## 1. Intenção
Trazer para o sistema novo tudo o que o legado Delphi (`tecnofix/`) faz no financeiro (contas a pagar, contas a receber, remessa/retorno bancário, geração do receber a partir da NF) corrigindo seus defeitos e deixando a cobrança bancária trocável (hoje só Itaú CNAB 400; no futuro CNAB 240 ou API de banco, sem reescrever o módulo).

## 2. Objetivos / não-objetivos / anti-objetivos
**Objetivos**
- Paridade funcional com o legado (ver §3), com regras corrigidas.
- Cobrança por provedores plugáveis; entrega inicial: `Cnab400Itau`.
- Geração do contas a receber **somente após NF-e AUTORIZADA** (decisão do usuário).
- Baixas auditáveis (histórico por evento), retorno bancário idempotente.

**Não-objetivos (nesta entrega)**
- Conciliação bancária, caixa, protesto, factoring, comissão, centro de custo, renegociação com tela (o legado não tem; ficam para depois).
- Boleto registrado via API/ACBr e CNAB 240 (só o ponto de extensão).
- Migração de dados históricos do MySQL/legado (tratar em tarefa própria).

**Anti-objetivos (falha mesmo que "funcione")**
- Parcela duplicada para a mesma NF; parcela paga apagada/sobrescrita; retorno reprocessado baixando duas vezes; segredo bancário exposto; NF rejeitada deixando título.

## 3. Defeitos do legado a NÃO reproduzir
Mês 13 em dezembro (dia do mês); laço infinito com dia de pagamento no sábado; cancelamento de NF que não remove parcelas nem bloqueia as pagas; baixa do retorno sem chave de parcela (sobrescreve parcelas de mesmo vencimento); parcela F não reconciliável; reescrita de `valor_devido` pós-SEFAZ; `idbanco` fixo = 1; juros diário hardcoded; sem ajuste de centavos; caminho de remessa inválido; estorno que não limpa campos.

## 4. Restrições (do projeto atual)
- Padrão em camadas por entidade (Controller/Service/Repository/Dtos/Profile) e registro em `Program.cs` (`AddScoped`, `AddProfile`). Modelo de referência: Transportadoras.
- **DB-first:** não existem tabelas financeiras no banco novo (`AppDbContext` tem 46 DbSets, nenhum financeiro). As tabelas são criadas por script SQL e depois re-scaffold de `Models/` + `AppDbContext` (nunca edição manual; avisar antes — re-scaffold sobrescreve).
- Permissões `modulo.acao` via `PermissionPolicyProvider`; novas entram na lista `novasPermissoes` de `Auth/DbSeed.cs` (concedidas a ADMIN_SISTEMA).
- Não há BackgroundService/Hangfire nem storage genérico de arquivos. Retorno/remessa serão tratados por request (upload/download); arquivos de remessa/retorno guardados no banco (conteúdo + hash).
- `CondicaoPagamento` = tabela `Condicoespagamento`: `Venc01` (obrigatório) a `Venc06` (strings) + `Forames` ('N'/'S'). Interpretação herdada do legado: `N` = prazo em dias corridos após a emissão; `S` = dia do mês de vencimento. O formato exato dos valores deve ser confirmado nos dados reais (ver §10).
- NF-e: `NotaFiscalService` atualiza status para `AUTORIZADA` em `EmitirReservadaAsync` (~l.756) e em `AtualizarSituacaoAsync` (~l.952-962); cancela em `CancelarAsync` (~l.1271) e `AddEventoAsync` (~l.532). Hoje o `detPag` da NF é único (tPag 99, sem parcelas) e não há duplicata/cobrança na NF-e.
- Nunca copiar credenciais de `appsettings*`/legado. Dados bancários (agência/conta/convênio) são cadastro, não segredo; qualquer chave/senha de API futura fica em configuração/secret, nunca em tabela legível pela API.

## 5. Abordagem escolhida
Considerado: (A) CNAB 400 direto no serviço — rápido, mas acopla ao Itaú; (B) provedores plugáveis `IProvedorCobranca` — **escolhido**; (C) delegar tudo ao ACBrBoleto via `AcbrApi_integration` — possível como *um futuro provedor*, mas não como base (dependência externa no caminho da cobrança e menos controle). Usuário escolheu B.

## 6. Modelo de dados (proposto; tabelas novas)
- `ContaBancaria`: banco (código), agência, conta, dígito, carteira, convênio/cedente, empresa, `Provedor` (ex.: `CNAB400_ITAU`), parâmetros do provedor (juros/mês, multa %, desconto, dias de protesto/baixa, instruções), sequencial de remessa, ativa.
- `PlanoConta` (hierárquico: grupo/sub1/sub2 + natureza F/V/I) e `TipoPagamento`.
- `TituloReceber`: cliente, empresa, `IdNotaFiscal` (origem), nº documento, emissão, total, status. `ParcelaReceber`: título, nº parcela (1..n, exibida como letra quando exigido pelo CNAB), vencimento original, vencimento acordado, valor, saldo, status, `ContaBancaria`, `NossoNumero`, `ChaveIdempotencia` (`IdNotaFiscal`+nº parcela, **única**).
- `BaixaReceber` (lançamento por evento): parcela, tipo (PAGAMENTO | JUROS | DESCONTO | ESTORNO), valor, data pagamento, data baixa, usuário, origem (MANUAL | LOTE | RETORNO), id do retorno (se houver), motivo.
- `TituloPagar` / `ParcelaPagar` / `BaixaPagar`: análogos; fornecedor, plano de conta, tipo de pagamento, doc/NF texto livre, flag "fora do fluxo", forma de pagamento (cheque etc. em `doc_pagto`). Vínculo opcional com pedido de compra/NF de entrada fica como campo nulo para futuro.
- `Remessa` (conta, sequencial, gerada em, usuário, conteúdo, hash, status) e `RemessaItem` (remessa, parcela, nosso número, ocorrência enviada).
- `Retorno` (conta, arquivo, hash **único** por conta, processado em, usuário) e `RetornoItem` (nosso número, ocorrência normalizada, valor pago, juros, desconto, data, resultado do processamento, erro).
- Todas com auditoria de cadastro/alteração (`AuditExtensions`). Valores monetários `decimal(18,2)`.

## 7. Comportamento
**Geração do receber (pós-autorização).** Um serviço `GerarReceberDaNotaAsync(idNotaFiscal)` é chamado quando a NF passa a `AUTORIZADA` (nos dois pontos de `NotaFiscalService`). Em transação: resolve a `Condicoespagamento` (via `NotaFiscal.IdPagamento`), calcula parcelas, grava título+parcelas. Idempotente pela `ChaveIdempotencia` (reprocessar não duplica). Só gera quando a natureza de operação/CFOP gera financeiro (equivalente ao `natop venda='S'` do legado — regra a mapear). Falha na geração **não** reverte a autorização: registra erro e deixa pendente com reprocessamento manual (endpoint "gerar receber" por NF).
**Cálculo das parcelas.** Prazo em dias: emissão + dias; dia do mês: próximo mês real (virada de ano correta; dia inexistente → último dia do mês); ajuste para dia de pagamento do cliente (`diadasemana`) com busca limitada e determinística (sem laço infinito, inclusive sábado/domingo); divisão em centavos com resto na última parcela. Base de valor: regra do legado (Manaus/SUFRAMA = valor dos produtos; demais = valor da NF) deve ser mantida e parametrizável; sem reescrita do valor depois da autorização.
**Cancelamento da NF.** Cancelada na SEFAZ ⇒ parcelas **em aberto** são canceladas (status, não delete). Se houver parcela baixada: o cancelamento da NF é sinalizado/bloqueado para decisão humana (estornar baixa antes). Reabertura não existe; refaturar é nova NF.
**Baixa.** Manual (valor = devido + juros − desconto, editável), em lote (mesma regra, **chave por id da parcela**, não por NF+vencimento), e por retorno. Estorno cria lançamento `ESTORNO`, restaura saldo, mantém histórico (nada de apagar/zerar campos). Permissões separadas para baixar e estornar.
**Cobrança (provedores).** `IProvedorCobranca`: `GerarRemessa(conta, parcelas) → arquivo`, `LerRetorno(conta, arquivo) → ocorrências normalizadas` (LIQUIDADO, ENTRADA_CONFIRMADA, REJEITADO, BAIXADO, PROTESTADO, OUTRAS), `Capacidades` (remessa de arquivo / registro online). Seleção pela `ContaBancaria.Provedor` via factory. `Cnab400Itau` implementa o layout do legado (nosso número, carteira, juros/multa **vindos da conta**), com leitura de retorno por **nosso número da parcela** (não por NF+vencimento), cobrindo as 6 parcelas e checagem de posições do arquivo real (§10). Retorno: hash único impede reprocessar o mesmo arquivo; baixa só se a parcela ainda estiver em aberto, caso contrário o item vai para "divergência". Rejeição devolve a parcela para reenvio. Parcelas elegíveis à remessa: em aberto, sem remessa vigente, da conta escolhida.
**Contas a pagar.** CRUD de título com geração de parcelas (quantidade + vencimento inicial + intervalo configurável, default 30 dias; também por condição de pagamento), baixa em lote, estorno auditável, plano de contas, filtros vencidas/a vencer, fluxo.
**Fluxo de caixa/relatórios.** Consulta de previsto (a pagar/receber por vencimento e conta, marcação "fora do fluxo") e relatórios (resumo CP/CR, remessa), em PDF/Excel nos padrões existentes (QuestPDF, ClosedXML).

## 8. API (padrão do projeto)
`/titulos-receber`, `/titulos-pagar`, `/contas-bancarias`, `/plano-contas`, `/tipos-pagamento`, `/remessas`, `/retornos`, `/financeiro/fluxo`. Padrão `GET (paginado, pageSize máx 200)`, `/lookup`, `/{id}`, `POST`, `PUT`, `POST /export`. Extras: `POST /parcelas-receber/baixar`, `/baixar-lote`, `/{id}/estornar`, `POST /remessas` (gera), `GET /remessas/{id}/arquivo`, `POST /retornos` (upload + processamento), `POST /notas-fiscais/{id}/gerar-receber`.
Permissões: `financeiro.receber|pagar|cobranca|cadastros` × `read|create|update|delete`, mais `financeiro.baixar` e `financeiro.estornar`.

## 9. Segurança
Policies por ação; baixa/estorno separadas; auditoria de quem/quando; upload de retorno com limite de tamanho e validação de layout antes de processar; consultas parametrizadas (o legado concatena `idbanco` no SQL); chave de idempotência e hash únicos no banco; nenhuma credencial em DTO/log; dados bancários só para quem tem `financeiro.cobranca.read`.

## 10. Fica para o construtor / a confirmar
- Fases: (1) cadastros e DDL; (2) contas a pagar; (3) contas a receber + geração pós-autorização; (4) cobrança Itaú 400; (5) fluxo e relatórios. Front admin-hub segue a ordem "endpoint → tipo → hook → página → rota → sidebar → mock" por fase.
- Confirmar com dados/arquivos reais: formato dos valores `Venc01..06` e do dia do mês; layout do retorno Itaú (inconsistência de posições 111-120 vs 117-126 apontada no legado); quais CFOPs/naturezas geram financeiro; mapeamento Manaus/SUFRAMA.
- Escolhas de nomes, índices e tipos finais do DDL; re-scaffold com aviso prévio.
- Preenchimento do grupo de pagamento (`detPag`/`cobr` com duplicatas) no XML da NF-e é mudança no fluxo de emissão (hoje tPag 99 sem parcelas); tratar na fase 3 em conjunto com a skill NF-e, pois o legado enviava `dup` e tPag por CFOP.

## 11. Decisões do desenho (minhas — contestáveis)
- **Falha na geração do receber:** tabela `PendenciaFinanceira` (NF, motivo, tentativas, resolvida) — evita editar `Models/NotaFiscal` à mão. Tela "NFs autorizadas sem contas a receber" com reprocessar. É o que torna visível o anti-objetivo "NF autorizada sem título".
- **Cancelamento com parcela baixada:** a checagem acontece **antes** de chamar a SEFAZ em `CancelarAsync` (bloqueia e pede estorno da baixa). Cancelamento vindo de evento externo (`AddEventoAsync`) que chegue com parcela baixada gera `PendenciaFinanceira` do tipo "cancelada com baixa" para decisão humana; parcelas em aberto são canceladas em ambos os casos.
- **Juros/multa:** dias corridos, carência configurável por conta (default 0), sugeridos automaticamente na baixa manual e editáveis.
- **Parcelas:** iguais (como no legado), resto de centavos na última.
- **Multiempresa:** título/conta/remessa guardam a empresa; listagens aceitam filtro por empresa. Sem escopo por usuário nesta entrega.
- **`Venc01..06`/`Forames`:** o construtor valida o formato nos dados reais antes do parser; interpretação provisória = a do legado (§4).

## 12. Respostas do usuário (2026-12-02) e regras do legado confirmadas
Diretriz do usuário: seguir as regras do legado; o resultado deve ser a mesma saída do legado, mas melhorias são bem-vindas desde que não mudem essa saída.

**Convivência (sistemas em paralelo).** Numeração configurável: `ContaBancaria` guarda o próximo sequencial de remessa (editável, com auditoria) e a estratégia de nosso número: `NF_PARCELA` (padrão, igual ao legado: NF 6 dígitos + parcela em dígito → mesma saída e sem colisão, pois cada NF vive em um só sistema) ou `SEQUENCIAL` (para bancos/provedores futuros). Cada sistema remete só seus títulos; no retorno, nosso número desconhecido vai para "divergência" (não é erro). Sem data de corte necessária. Arquivos reais de remessa/retorno continuam desejáveis para validar o layout (o usuário não os enviou ainda → o construtor valida contra os arquivos gerados pelo legado).

**Quais NFs geram receber.** Mesma regra do legado: natureza de operação com `venda='S'`. O novo banco já tem o equivalente: `Cfop.Venda` (`Models/Cfop.cs:16`), ligado à NF por `NotaFiscal.IdNaturezaOperacao`. Sem DDL novo; mantido pelo cadastro de CFOP existente.

**Valor das parcelas — DECISÃO FINAL (substitui o parágrafo seguinte, mantido só como histórico).** No legado o receber nasce ao salvar a NF com valores provisórios (Manaus = produtos; demais = nota) e, após a autorização, `AtualizaContasReceber` (`UComunicaSefaz.pas:434-458,1976`) reescreve cada parcela com `TotalGeral / nº parcelas`, onde `TotalGeral` é o total já ajustado na geração do XML (regras como SUFRAMA). Ou seja, a saída final do legado = **valor da NF transmitida (vNF) ÷ nº de parcelas**; a regra Manaus só vale no intervalo antes da autorização. Como o novo gera **depois** da autorização, basta gerar direto do vNF autorizado, sem estado provisório e sem reescrita: mesma saída final, sem a etapa frágil. A regra Manaus/produtos deixa de ser necessária para o receber. Requisitos: (1) a base é o total efetivamente transmitido, lido da NF autorizada (confirmar que `NotaFiscal.ValorNota` reflete os ajustes SUFRAMA; senão usar o vNF do XML autorizado); (2) as parcelas calculadas são **uma única fonte** para o grupo `cobr/dup` do XML e para o receber — o legado calculava em dois lugares e eles divergem em SUFRAMA (XML: `vDup = produtos×0,93` sem dividir; receber: vNF/n); o construtor verifica se a soma das duplicatas do XML deve igualar vNF e reproduz a saída do legado onde a SEFAZ aceitar, alertando o usuário onde não. Pendência extra do legado: a busca das parcelas a atualizar usa só o número da nota (sem série/empresa).
**(Histórico — não usar)** Valor das parcelas, regra provisória do legado: município do destinatário = `MANAUS` ⇒ base = valor dos produtos; demais ⇒ valor da nota (legado: `UNotaFiscalVenda.pas:629-632`). Comparação sem acento/caixa. Melhoria que não muda a saída em casos exatos: divisão em centavos com resto na última parcela. Diferença com o legado: o legado não arredonda explicitamente (o banco decide); isto passa a ser determinístico. **Sem** reescrita do `valor_devido` após a autorização (o legado reescrevia = valor da NF / nº parcelas, o que anulava a regra de Manaus — registrar como correção deliberada e confirmar com o usuário).

**Número de parcelas.** Quantidade de `Venc01..06` não vazios (legado conta preenchidos, não exige contiguidade); desdobramento A..F ↔ 1..6.

**Vencimento — prazo em dias (`Forames='N'`).** Emissão da NF + dias da parcela. Se o cliente tem dia de pagamento cadastrado (legado: tabela `dia_pag_cli`, 1ª linha por cliente, valor = `DayOfWeek` Delphi, 1=domingo…), avança para a próxima data, a partir do vencimento calculado (inclusive), cujo dia da semana seja o cadastrado. O legado nunca acha o sábado (7) e entra em laço infinito; o novo aceita 1..7 e sempre termina. Para 1..6 a saída é idêntica. **A tabela de dia de pagamento do cliente não existe no banco novo** → DDL novo (`ClienteDiaPagamento`) + cadastro.
**Vencimento — dia do mês (`Forames='S'`).** Dia = valor da parcela, limitado ao último dia do mês. Mês da 1ª parcela = mês seguinte ao da **data de geração**; cada parcela seguinte +1 mês (legado `UNotaFiscalVenda.pas:573,615-626`). Correção: virada de ano (legado quebra em dezembro, mês 13). Observação: no novo, a geração ocorre na autorização; a data de geração pode diferir da emissão da NF (autorização assíncrona) — decisão: usar a **data de emissão da NF** como referência, igual ao legado em operação normal (geração = emissão).
**Outros campos do legado.** `idbanco` fixo = 1 → conta bancária padrão da empresa (configurável; para manter saída igual, a conta padrão inicial = a conta Itaú atual). `enviabanco='N'` na criação. Juros/desconto/pago = 0.

**NF-e (XML).** O XML hoje (legado) leva duplicatas `dup` (nDup 001.., dVenc, vDup) e `tPag` por CFOP, com regras SUFRAMA (vDup = produtos×0,93; desconto 7% fixo) — comportamento a replicar na fase 3 junto com a skill NF-e, pois o backend novo ainda envia pagamento único tPag 99 (§10). Fica para o construtor reproduzir a mesma saída do XML do legado.

**Melhorias adotadas (não alteram a saída do legado):** idempotência por (NF, parcela); transação; histórico de baixas e estorno sem apagar dados; retorno idempotente por hash; chave de baixa por parcela; remessa/retorno armazenados; pendências financeiras visíveis; permissões separadas.

**Ainda aberto:** (a) confirmar a correção "sem reescrita do valor após autorização"; (b) arquivos reais Itaú para validar o layout.
