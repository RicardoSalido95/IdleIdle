# Regras do projeto IdleIdle

Este arquivo define as regras que **todo trabalho neste repositório deve seguir**, seja feito por pessoas ou pelo Claude. Ele é lido automaticamente pelo Claude Code em toda sessão.

Contexto: jogo idle para celular (Android primeiro), em Unity 6.7 LTS com C#. A arquitetura está descrita no [README](README.md).

---

## 1. Código performático, legível e comentado

### Performance
O jogo roda em celular e fica aberto por muito tempo. Todo código deve:
- **Evitar alocação por frame**: nada de `new`, LINQ, concatenação de string, `foreach` sobre interfaces ou closures dentro de `Update`, do tick ou de loops quentes. Reaproveitar listas, buffers e `StringBuilder`.
- **Não usar `Find`, `GetComponent` ou `Camera.main` em loops**: buscar uma vez (em `Awake`/`Start`) e guardar a referência.
- **Atualizar a UI só quando o valor muda**, não a cada frame. Usar eventos ou checagem de "sujo".
- **Separar tick de lógica de frame de render**: a produção do idle roda em um tick fixo, não em todo `Update`.
- **Preferir `struct` e arrays** para dados quentes. Evitar boxing.
- Quando uma otimização deixar o código menos óbvio, **explicar o porquê no comentário**.

### Legibilidade e manutenção
- Nomes claros e em inglês no código (classes, métodos, variáveis). Comentários e documentação em português.
- Métodos curtos, com uma responsabilidade cada. Classes pequenas e focadas.
- Respeitar as camadas: **Core** (regras, C# puro, sem depender de cena), **Data** (balanceamento), **Save**, **UI** (só mostra e repassa ações). A UI nunca calcula regra de jogo.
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
- [ ] README, `docs/regras`, `docs/fluxos` e `docs/decisoes` foram criados ou atualizados quando necessário?
