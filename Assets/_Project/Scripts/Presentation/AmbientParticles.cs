using System;
using UnityEngine;

namespace IdleIdle.Presentation
{
    /// <summary>
    /// Partículas de clima que flutuam no ar em frente ao cenário: vaga-lumes no campo, flocos nas
    /// montanhas, areia no deserto… Uma cor e um jeito de cair por bioma. Só enfeite; não mexe em regra.
    /// Regra em <c>docs/regras/cenario.md</c>.
    /// </summary>
    /// <remarks>
    /// Um único <see cref="ParticleSystem"/> com emissão contínua, preso à câmera (o emissor cobre a
    /// tela) e simulado em espaço do mundo: as partículas ficam para trás quando o herói corre, o que
    /// reforça a sensação de movimento. Poucas partículas (dezenas) e material aditivo: barato no celular.
    /// </remarks>
    public sealed class AmbientParticles : MonoBehaviour
    {
        /// <summary>Clima de um bioma.</summary>
        [Serializable]
        public struct BiomeWeather
        {
            /// <summary>Cor das partículas (o alfa controla o brilho).</summary>
            public Color Color;

            /// <summary>Gravidade: positiva cai (neve, areia), negativa sobe (vaga-lumes, brasas).</summary>
            public float Gravity;

            /// <summary>Vento: velocidade lateral, em unidades por segundo (negativo = para a esquerda).</summary>
            public float Wind;

            /// <summary>Tamanho médio, em unidades do mundo.</summary>
            public float Size;
        }

        [SerializeField]
        private ParticleSystem _system;

        [SerializeField, Tooltip("Um clima por bioma, na ordem dos biomas do cenário (gira se faltar).")]
        private BiomeWeather[] _weathers = Array.Empty<BiomeWeather>();

        private ParticleSystem.Particle[] _shiftBuffer = Array.Empty<ParticleSystem.Particle>();
        private int _biome = -1;

        /// <summary>Troca o clima para o do bioma (só quando o bioma muda).</summary>
        public void SetBiome(int index)
        {
            if (_system == null || _weathers.Length == 0 || index == _biome)
            {
                return;
            }

            _biome = index;
            BiomeWeather weather = _weathers[Mathf.Abs(index) % _weathers.Length];

            ParticleSystem.MainModule main = _system.main;
            main.startColor = weather.Color;
            main.gravityModifier = weather.Gravity;
            main.startSize = new ParticleSystem.MinMaxCurve(weather.Size * 0.6f, weather.Size * 1.4f);

            ParticleSystem.VelocityOverLifetimeModule velocity = _system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            // O Unity exige o mesmo modo de curva nos três eixos: todos constantes.
            velocity.x = new ParticleSystem.MinMaxCurve(weather.Wind);
            velocity.y = new ParticleSystem.MinMaxCurve(0f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f);

            // As partículas que já estavam no ar mudam de cor junto, para a troca não parecer dois climas.
            int count = _system.GetParticles(_shiftBuffer);
            for (int i = 0; i < count; i++)
            {
                _shiftBuffer[i].startColor = weather.Color;
            }

            _system.SetParticles(_shiftBuffer, count);
        }

        /// <summary>Acompanha a recentralização do mundo: as partículas no ar andam junto.</summary>
        public void ShiftWorld(Vector3 offset)
        {
            if (_system == null)
            {
                return;
            }

            int count = _system.GetParticles(_shiftBuffer);
            for (int i = 0; i < count; i++)
            {
                _shiftBuffer[i].position += offset;
            }

            _system.SetParticles(_shiftBuffer, count);
        }

        private void Awake()
        {
            if (_system != null)
            {
                // Criado uma vez, do tamanho máximo do sistema: troca de bioma e recentralização não alocam.
                _shiftBuffer = new ParticleSystem.Particle[_system.main.maxParticles];
            }
        }
    }
}
