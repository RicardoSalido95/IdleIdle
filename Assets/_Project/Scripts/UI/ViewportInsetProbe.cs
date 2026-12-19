using System;
using UnityEngine;

namespace IdleIdle.UI
{
    /// <summary>
    /// Mede quanto da tela uma peça da UI ocupa a partir de uma borda (topo ou base) e avisa quando
    /// muda. Usado para a câmera do mundo saber a área livre entre a barra do topo e a aba de baixo,
    /// sem a Presentation precisar conhecer a UI (o App liga o evento à câmera).
    /// </summary>
    /// <remarks>
    /// O valor é uma fração da área da câmera (0 a 1). Com o Canvas em "Screen Space - Camera" e a mesma
    /// câmera do mundo, a fração da UI é exatamente a fração da tela do mundo.
    /// Checagem por frame: 4 cantos num array reaproveitado e uma conversão; avisa só se mudar.
    /// </remarks>
    [RequireComponent(typeof(RectTransform))]
    public sealed class ViewportInsetProbe : MonoBehaviour
    {
        /// <summary>De qual borda da tela a peça cresce.</summary>
        public enum Edge
        {
            /// <summary>Peça encostada embaixo: mede a altura da borda de cima dela.</summary>
            Bottom,

            /// <summary>Peça encostada em cima: mede o quanto ela desce a partir do topo.</summary>
            Top,
        }

        // Variação menor que isto (fração da tela) não é avisada: evita eventos por arredondamento.
        private const float ChangeThreshold = 0.0005f;

        // Índices de GetWorldCorners: 0 = baixo-esquerda, 1 = cima-esquerda.
        private const int BottomLeftCorner = 0;
        private const int TopLeftCorner = 1;

        [SerializeField]
        private Edge _edge = Edge.Bottom;

        [SerializeField, Tooltip("Câmera do Canvas (a mesma do mundo).")]
        private Camera _camera;

        private readonly Vector3[] _corners = new Vector3[4];
        private RectTransform _rectTransform;
        private float _lastValue = -1f;

        /// <summary>Fração da tela ocupada a partir da borda. Avisado só quando muda.</summary>
        public event Action<float> Changed;

        /// <summary>Último valor medido.</summary>
        public float Value => Mathf.Max(0f, _lastValue);

        private void Awake()
        {
            _rectTransform = (RectTransform)transform;
        }

        private void LateUpdate()
        {
            if (_camera == null)
            {
                return;
            }

            _rectTransform.GetWorldCorners(_corners);
            float value;
            if (_edge == Edge.Bottom)
            {
                value = _camera.WorldToViewportPoint(_corners[TopLeftCorner]).y;
            }
            else
            {
                value = 1f - _camera.WorldToViewportPoint(_corners[BottomLeftCorner]).y;
            }

            value = Mathf.Clamp01(value);
            if (Mathf.Abs(value - _lastValue) < ChangeThreshold)
            {
                return;
            }

            _lastValue = value;
            Changed?.Invoke(value);
        }
    }
}
