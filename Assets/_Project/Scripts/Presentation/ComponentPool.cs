using System.Collections.Generic;
using UnityEngine;

namespace IdleIdle.Presentation
{
    /// <summary>
    /// Pool genérico de componentes: reaproveita objetos em vez de criar e destruir.
    /// </summary>
    /// <remarks>
    /// Instantiate/Destroy alocam memória e geram coleta de lixo (travadinhas no celular).
    /// Os objetos são criados no início e depois só ligados e desligados. Cada tipo de boneco tem
    /// uma subclasse concreta (o Unity não mostra componentes genéricos no Inspector).
    /// </remarks>
    /// <typeparam name="T">Componente que está na raiz do prefab.</typeparam>
    public abstract class ComponentPool<T> : MonoBehaviour where T : Component
    {
        [SerializeField]
        private T _prefab;

        [SerializeField, Min(0), Tooltip("Quantos objetos criar já no início, para não criar durante o jogo.")]
        private int _prewarmCount = 8;

        private readonly Stack<T> _available = new Stack<T>();

        /// <summary>Pega um objeto livre (ou cria um, se acabaram) e o ativa.</summary>
        public T Get()
        {
            T item = _available.Count > 0 ? _available.Pop() : CreateInstance();
            item.gameObject.SetActive(true);
            return item;
        }

        /// <summary>Desativa o objeto e o devolve ao pool.</summary>
        public void Release(T item)
        {
            item.gameObject.SetActive(false);
            _available.Push(item);
        }

        private void Awake()
        {
            for (int i = 0; i < _prewarmCount; i++)
            {
                _available.Push(CreateInstance());
            }
        }

        private T CreateInstance()
        {
            T item = Instantiate(_prefab, transform);
            item.gameObject.SetActive(false);
            return item;
        }
    }
}
