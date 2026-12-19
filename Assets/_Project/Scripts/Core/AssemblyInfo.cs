using System.Runtime.CompilerServices;

// Os testes do Core usam alguns membros internal (ex.: AttributePoints.Restore) para montar cenários
// sem expor esses métodos ao resto do jogo.
[assembly: InternalsVisibleTo("IdleIdle.Tests.EditMode")]
