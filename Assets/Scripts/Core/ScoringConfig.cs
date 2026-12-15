using MeuPequenoReino.Core;
using UnityEngine;

namespace MeuPequenoReino
{
    [CreateAssetMenu(menuName = "Meu Pequeno Reino/Pontuação")]
    public sealed class ScoringConfig : ScriptableObject
    {
        [Min(0)] public int basePoints = 100;

        [Header("Multiplicadores provisórios por faixa de streak")]
        [Min(0)] public float streak1To2 = 1f;
        [Min(0)] public float streak3To4 = 1.25f;
        [Min(0)] public float streak5To7 = 1.5f;
        [Min(0)] public float streak8Plus = 2f;

        public ScoringRules CreateRules() => new ScoringRules(
            basePoints, streak1To2, streak3To4, streak5To7, streak8Plus);
    }
}
