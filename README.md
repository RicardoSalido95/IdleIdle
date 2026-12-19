# IdleIdle

Jogo idle para celular (Android primeiro), feito em **Unity 6.7 LTS** com **C#**.

> As regras de código e de documentação do projeto estão em [CLAUDE.md](CLAUDE.md). Leia antes de contribuir.

## Requisitos

- Unity 6.7 LTS (`6000.7.1f1`) com Android Build Support (OpenJDK, SDK e NDK)
- Visual Studio Community 2026 com o pacote "Desenvolvimento de jogos com Unity"
- Git e Git LFS (`git lfs install` antes de clonar)

## Como abrir

1. Clone o repositório: `git clone https://github.com/RicardoSalido95/IdleIdle.git`
2. No Unity Hub, clique em **Adicionar** e escolha a pasta clonada.
3. Abra com a versão `6000.7.1f1`.

## Arquitetura

A lógica do jogo fica separada da tela: o núcleo calcula, a interface só mostra.

| Camada | Pasta | Responsabilidade |
|---|---|---|
| Core | `Scripts/Core` | Estado do jogo, tick de tempo, recursos, geradores, upgrades, cálculo de ganho offline. C# puro, sem depender de cena. |
| Data | `Scripts/Data` | Definições de balanceamento (ScriptableObjects): custos, produção, multiplicadores. Os valores ficam em `Assets/_Project/Data`. |
| Save | `Scripts/Save` | Salvar e carregar o estado (JSON local), com data/hora do último save para o ganho offline. |
| UI | `Scripts/UI` | Telas, botões e textos. Lê o estado do Core e envia ações do jogador. |

Princípios:
- **Core testável**: regras do idle têm testes em `Tests/EditMode`, rodando sem abrir cena.
- **Balanceamento em dados**: ajustar números não exige mexer em código.
- **Números grandes**: o Core usa um tipo próprio para valores que passam de `double` com notação (1K, 1M, 1aa…).
- **Ganho offline**: ao abrir o jogo, o tempo desde o último save é convertido em produção.

## Estrutura de pastas

```
Assets/_Project/
  Art/        imagens e sprites (Git LFS)
  Audio/      sons e músicas (Git LFS)
  Data/       assets de balanceamento
  Prefabs/
  Scenes/
  Scripts/    código do jogo (assembly IdleIdle)
    Core/ Data/ Save/ UI/
  Tests/
    EditMode/ testes do Core (assembly IdleIdle.Tests.EditMode)
```

## Documentação

```
docs/
  regras/     regras de jogo e fórmulas
  fluxos/     fluxos passo a passo (com diagramas)
  decisoes/   decisões de projeto e o motivo
```

Os arquivos são criados conforme cada assunto surge (ver [CLAUDE.md](CLAUDE.md)).

## Configurações do projeto

- Plataforma: Android, IL2CPP, ARM64, orientação retrato
- Identificador: `com.idleidle.game`
- Editor em modo 2D, assets serializados em texto
