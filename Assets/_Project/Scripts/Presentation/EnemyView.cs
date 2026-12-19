namespace IdleIdle.Presentation
{
    /// <summary>
    /// Boneco de um inimigo na cena. Reaproveitado pelo <see cref="EnemyViewPool"/>.
    /// </summary>
    public sealed class EnemyView : CharacterView
    {
        /// <summary>Id do inimigo do Core que este boneco representa no momento.</summary>
        public int EnemyId { get; private set; }

        /// <summary>Liga o boneco a um inimigo do Core (ao sair do pool).</summary>
        public void Bind(int enemyId)
        {
            EnemyId = enemyId;
            ResetVisuals(); // pode ter voltado ao pool no meio de um efeito
        }
    }
}
