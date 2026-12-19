namespace IdleIdle.Save
{
    /// <summary>
    /// Onde o save é guardado. A interface permite trocar o armazenamento (arquivo local hoje,
    /// nuvem no futuro) sem mexer em quem salva.
    /// </summary>
    public interface ISaveStorage
    {
        /// <summary>Tenta ler o save.</summary>
        /// <returns><c>false</c> se não existe save ou se ele não pôde ser lido.</returns>
        bool TryLoad(out SaveData data);

        /// <summary>Grava o save, substituindo o anterior.</summary>
        void Save(SaveData data);

        /// <summary>Apaga o save.</summary>
        void Delete();
    }
}
