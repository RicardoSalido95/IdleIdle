using System;
using System.IO;
using UnityEngine;

namespace IdleIdle.Save
{
    /// <summary>
    /// Guarda o save em um arquivo JSON na pasta de dados do app
    /// (<see cref="Application.persistentDataPath"/>).
    /// </summary>
    /// <remarks>
    /// Salvar acontece poucas vezes (pausa, saída, autosave), então aqui alocar memória não é problema.
    /// </remarks>
    public sealed class JsonFileSaveStorage : ISaveStorage
    {
        private const string TempSuffix = ".tmp";

        private readonly string _path;
        private readonly string _tempPath;

        /// <summary>Cria o armazenamento para o arquivo informado.</summary>
        /// <param name="fileName">Nome do arquivo, ex.: <c>save.json</c>.</param>
        public JsonFileSaveStorage(string fileName)
        {
            _path = Path.Combine(Application.persistentDataPath, fileName);
            _tempPath = _path + TempSuffix;
        }

        /// <inheritdoc/>
        public bool TryLoad(out SaveData data)
        {
            data = null;

            // Se o app morreu entre apagar o antigo e renomear o novo, só o temporário existe.
            string path = File.Exists(_path) ? _path : _tempPath;
            if (!File.Exists(path))
            {
                return false;
            }

            try
            {
                data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                return data != null;
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"Save ilegível em '{path}', começando um jogo novo. {exception.Message}");
                data = null;
                return false;
            }
        }

        /// <inheritdoc/>
        public void Save(SaveData data)
        {
            // Grava num temporário e só então troca: se o app morrer no meio da escrita,
            // o save anterior continua inteiro.
            File.WriteAllText(_tempPath, JsonUtility.ToJson(data));
            if (File.Exists(_path))
            {
                File.Delete(_path);
            }

            File.Move(_tempPath, _path);
        }

        /// <inheritdoc/>
        public void Delete()
        {
            if (File.Exists(_path))
            {
                File.Delete(_path);
            }

            if (File.Exists(_tempPath))
            {
                File.Delete(_tempPath);
            }
        }
    }
}
