using System.Collections.Generic;
using UnityEngine;

namespace IdleIdle.Presentation
{
    /// <summary>
    /// Pool de bonecos de inimigo: reaproveita objetos em vez de criar e destruir.
    /// </summary>
    /// <remarks>
    /// Instantiate/Destroy alocam memória e geram coleta de lixo (travadinhas no celular).
    /// Os bonecos são criados no início e depois só ligados e desligados.
    /// </remarks>
    public sealed class EnemyViewPool : MonoBehaviour
    {
        [SerializeField]
        private EnemyView _prefab;

        [SerializeField, Min(0), Tooltip("Quantos bonecos criar já no início. Use o máximo de inimigos vivos.")]
        private int _prewarmCount = 8;

        private readonly Stack<EnemyView> _available = new Stack<EnemyView>();

        /// <summary>Pega um boneco livre (ou cria um, se acabaram) e o ativa.</summary>
        public EnemyView Get()
        {
            EnemyView view = _available.Count > 0 ? _available.Pop() : CreateInstance();
            view.gameObject.SetActive(true);
            return view;
        }

        /// <summary>Desativa o boneco e o devolve ao pool.</summary>
        public void Release(EnemyView view)
        {
            view.gameObject.SetActive(false);
            _available.Push(view);
        }

        private void Awake()
        {
            for (int i = 0; i < _prewarmCount; i++)
            {
                _available.Push(CreateInstance());
            }
        }

        private EnemyView CreateInstance()
        {
            EnemyView view = Instantiate(_prefab, transform);
            view.gameObject.SetActive(false);
            return view;
        }
    }
}
