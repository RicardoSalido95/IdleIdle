# Regras do projeto IdleIdle

Este arquivo define as regras que **todo trabalho neste repositório deve seguir**, seja feito por pessoas ou pelo Claude. Ele é lido automaticamente pelo Claude Code em toda sessão.

Contexto: idle RPG 2D para **celular (Android primeiro, iOS depois) e PC (Steam, Windows)**, em Unity 6.7 LTS com C#. A arquitetura está descrita no [README](README.md).

---

## 0. Duas plataformas: celular e PC (Steam)

Tudo o que for feito precisa funcionar **nas duas plataformas**. Ao planejar qualquer recurso, perguntar: "como isso fica no celular e como fica no PC?".

| | Celular (Android) | PC (Steam, Windows) |
|---|---|---|
| Entrada | Toque | Mouse e teclado |
| Tela | Retrato, tela cheia, com entalhe | Janela vertical 9:16 redimensionável (ou tela cheia com faixas) |
| Segundo plano | O sistema pausa e pode matar o app | O jogo continua rodando sem foco |
| Build | IL2CPP, ARM64 | Mono, x64 |

Regras:
- **Entrada**: usar só eventos do uGUI (`Button`, `IPointerClickHandler`…), que funcionam com toque e mouse. Nada de `Input.touches` ou `OnMouseDown` para jogabilidade. Atalhos de teclado são extras do PC; nenhuma ação pode existir só no teclado.
- **Tela**: a área de jogo é retrato, no máximo 9:16 de largura (`CameraAspectFitter`). A UI usa Canvas *Screen Space - Camera* e o painel raiz fica dentro do `SafeAreaFitter`. Toda tela é verificada numa janela pequena de PC (540×960) e num celular alto (9:19,5).
- **Código específico de plataforma** fica só na camada **Platform** (e no `EditorTools` para build). O resto do jogo pergunta a `PlatformInfo`; não espalhar `#if UNITY_ANDROID`.
- **Configuração de build** vive em `EditorTools/PlatformSetup.cs`. Mudou algo no Player Settings? Mudar no script e reaplicar pelo menu *IdleIdle > Configurar plataformas*, nunca só à mão.
- **Save e tempo**: salvar ao pausar (celular), ao perder o foco (PC) e ao sair; o tempo não simulado vira ganho offline (ver `docs/regras/ganho-offline.md`).
- **Desempenho**: medir pelo celular, que é o mais fraco. No PC, poupar recursos quando a janela está sem foco.
- Integrações de loja (Steamworks, Google Play) entram na camada Platform, atrás de interface, sem o Core saber delas.
- Detalhes de cada plataforma em `docs/plataformas/`.

---

## 1. Código performático, legível e comentado

### Performance
O jogo roda em celular e fica aberto por muito tempo (no PC, até em segundo plano). Todo código deve:
- **Evitar alocação por frame**: nada de `new`, LINQ, concatenação de string, `foreach` sobre interfaces ou closures dentro de `Update`, do tick ou de loops quentes. Reaproveitar listas, buffers e `StringBuilder`.
- **Não usar `Find`, `GetComponent` ou `Camera.main` em loops**: buscar uma vez (em `Awake`/`Start`) e guardar a referência.
- **Atualizar a UI só quando o valor muda**, não a cada frame. Usar eventos ou checagem de "sujo".
- **Separar tick de lógica de frame de render**: a produção do idle roda em um tick fixo, não em todo `Update`.
- **Preferir `struct` e arrays** para dados quentes. Evitar boxing.
- Quando uma otimização deixar o código menos óbvio, **explicar o porquê no comentário**.

### Legibilidade e manutenção
- Nomes claros e em inglês no código (classes, métodos, variáveis). Comentários e documentação em português.
- Métodos curtos, com uma responsabilidade cada. Classes pequenas e focadas.
- Respeitar as camadas, cada uma no seu assembly: **Core** (regras, C# puro, sem Unity), **Data** (balanceamento), **Save**, **Presentation** (bonecos e animação na cena), **UI** (HUD e telas), **Platform** (diferenças entre celular e PC), **App** (inicialização) e **EditorTools** (só no editor). Presentation e UI só mostram e repassam ações; nunca calculam regra de jogo. Não criar referência entre assemblies fora do diagrama do [README](README.md#camadas).
- Cada regra no seu canto dentro do Core: movimento em `Movement/`, ataque em `Combat/`, inimigos em `Enemies/`, e **todo cálculo de balanceamento em `Formulas/`**, como função pura.
- Sem números mágicos: valores de balanceamento vêm de `Data`, constantes ganham nome.
- Seguir as convenções de C# da Microsoft: `PascalCase` para tipos e membros públicos, `_camelCase` para campos privados, `camelCase` para locais e parâmetros.
- Regra nova no Core vem acompanhada de **teste em `Tests/EditMode`**.

### Comentários
- Toda classe e todo membro público tem comentário XML (`/// <summary>`) dizendo **o que faz e para que serve**.
- Comentários de linha explicam o **porquê** (decisão, fórmula, otimização), não repetem o que o código já diz.
- Fórmulas de balanceamento (custo, produção, ganho offline) são comentadas com a fórmula escrita por extenso.

---

## 2. Documentar e manter a documentação atualizada

- Toda mudança que altera comportamento, arquitetura, configuração ou uso **atualiza a documentação no mesmo commit**.
- Documentação desatualizada é tratada como bug: se encontrar uma, corrigir.
- O [README](README.md) mantém: requisitos, como abrir, arquitetura e estrutura de pastas.
- Decisões importantes (escolha de tecnologia, mudança de arquitetura, regra que não é óbvia) são registradas em `docs/decisoes/`, um arquivo por decisão, com data, contexto, decisão e motivo.

---

## 3. Documentação de fluxos e regras

Toda regra de jogo e todo fluxo ficam documentados em `docs/`. Criar o arquivo quando o assunto surgir pela primeira vez e atualizá-lo sempre que mudar.

| Pasta | O que documenta | Exemplos |
|---|---|---|
| `docs/regras/` | Regras de jogo e fórmulas | recursos, geradores, upgrades, prestígio, ganho offline, números grandes |
| `docs/fluxos/` | Fluxos passo a passo, com diagrama quando ajudar | inicialização do jogo, tick, compra de upgrade, save/load, retorno offline |
| `docs/decisoes/` | Decisões de projeto e o motivo | por que Unity, por que tick fixo |
| `docs/plataformas/` | Configuração e particularidades de cada plataforma | Android, PC/Steam, tela e entrada |

Cada documento de regra ou fluxo deve ter:
- **Objetivo**: para que serve.
- **Descrição**: como funciona, com fórmulas e valores quando houver.
- **Onde está no código**: classes e arquivos envolvidos.
- **Casos especiais**: limites, erros, situações fora do comum.

Fluxos com várias etapas usam diagrama em Mermaid dentro do `.md`.

---

## Checklist antes de concluir uma tarefa

- [ ] O código evita alocação e buscas em loops quentes?
- [ ] Está legível, nas camadas certas e sem números mágicos?
- [ ] Classes e membros públicos têm comentário XML?
- [ ] Regra nova tem teste?
- [ ] Funciona no celular **e** no PC (toque e mouse, retrato e janela, pausa e segundo plano)?
- [ ] README, `docs/regras`, `docs/fluxos`, `docs/decisoes` e `docs/plataformas` foram criados ou atualizados quando necessário?
