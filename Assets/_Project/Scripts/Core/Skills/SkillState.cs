namespace IdleIdle.Core.Skills
{
    /// <summary>
    /// Estado das habilidades ativas: recarga de cada uma, o Foco do caçador em andamento e se o
    /// herói usa as habilidades sozinho. Alterado só pelo <see cref="SkillSystem"/> e pelas ações do
    /// jogador em <c>GameSimulation</c>; a UI só lê.
    /// </summary>
    public sealed class SkillState
    {
        private readonly float[] _cooldowns = new float[HeroSkills.Count];

        /// <summary>
        /// Se o herói usa cada habilidade sozinho assim que ela fica pronta e há monstro no alcance.
        /// Desligado, só o toque do jogador (ou as teclas 1 a 4 no PC) usa. Vai para o save.
        /// </summary>
        public bool AutoCast { get; internal set; } = true;

        /// <summary>Segundos que ainda restam do Foco do caçador (zero = sem Foco).</summary>
        public float FocusRemaining { get; internal set; }

        /// <summary>Ataques por segundo a mais do Foco em andamento, em fração (guardado no uso).</summary>
        public float FocusAttackSpeedBonus { get; internal set; }

        /// <summary>Chance de crítico somada pelo Foco em andamento (guardada no uso).</summary>
        public float FocusCritChanceBonus { get; internal set; }

        /// <summary>Se o Foco do caçador está valendo agora.</summary>
        public bool IsFocusActive => FocusRemaining > 0f;

        /// <summary>Segundos até a habilidade poder ser usada de novo (zero = pronta).</summary>
        public float CooldownRemaining(SkillId skill) => _cooldowns[(int)skill];

        internal void SetCooldown(SkillId skill, float seconds) => _cooldowns[(int)skill] = seconds;

        // Passa o tempo de todas as recargas e do Foco. Laço simples sobre array: sem alocação.
        internal void Advance(float deltaTime)
        {
            for (int i = 0; i < _cooldowns.Length; i++)
            {
                if (_cooldowns[i] > 0f)
                {
                    _cooldowns[i] = _cooldowns[i] > deltaTime ? _cooldowns[i] - deltaTime : 0f;
                }
            }

            if (FocusRemaining > 0f)
            {
                FocusRemaining = FocusRemaining > deltaTime ? FocusRemaining - deltaTime : 0f;
            }
        }

        // Tudo pronto e sem Foco: jogo novo, save carregado ou Renascer.
        internal void Reset()
        {
            for (int i = 0; i < _cooldowns.Length; i++)
            {
                _cooldowns[i] = 0f;
            }

            FocusRemaining = 0f;
        }
    }
}
