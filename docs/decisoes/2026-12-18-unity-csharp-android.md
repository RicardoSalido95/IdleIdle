# Unity com C#, Android primeiro

**Data:** 2026-12-18

> **Atualização (2026-12-19):** o jogo também sai no **PC pela Steam**. Ver [Duas plataformas desde o início](2026-12-19-celular-e-pc-steam.md).

## Contexto
Precisávamos escolher a tecnologia do IdleIdle. A primeira proposta foi um jogo web em TypeScript, mas a equipe preferiu C#.

## Decisão
- Linguagem: **C#**.
- Engine: **Unity 6.7 LTS** (`6000.7.1f1`).
- Plataforma: **celular, Android primeiro**. iOS fica para depois.
- Editor de código: **Visual Studio Community 2026**, com o pacote de jogos Unity.
- Configuração Android: IL2CPP, ARM64, orientação retrato.

## Motivo
- Unity é a engine mais usada com C#, com bom suporte a celular e muito material de referência.
- A versão LTS tem suporte de longo prazo e menos mudanças que quebram o projeto.
- Build para iOS exige um Mac, então começar pelo Android permite publicar e testar sem esse custo. A lógica em C# serve para as duas plataformas.
- Retrato é o formato mais comum em jogos idle de celular, jogados com uma mão.

## Consequências
- Projetos Unity têm arquivos binários grandes, então o repositório usa Git LFS para imagens, sons e fontes.
- Para publicar no iOS no futuro, será preciso um Mac (ou serviço de build na nuvem).
