using UnityEngine;

namespace MeuPequenoReino
{
    [CreateAssetMenu(menuName = "Meu Pequeno Reino/Tempos de ausência no ensaio")]
    public sealed class TrialTimeoutConfig : ScriptableObject
    {
        public const float DefaultInterruptionSeconds = 75f;

        [Min(0.01f), Tooltip("Reservado para a pergunta neutra da US-05.2.")]
        public float neutralPromptSeconds = 45f;

        [Min(0.01f)]
        public float interruptionSeconds = DefaultInterruptionSeconds;
    }
}
