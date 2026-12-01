using System;
using UnityEngine;

namespace MeuPequenoReino
{
    [Serializable]
    public sealed class PortraitFrames
    {
        public Sprite[] frames;
    }

    [CreateAssetMenu(menuName = "Meu Pequeno Reino/Retratos")]
    public sealed class PortraitLibrary : ScriptableObject
    {
        public PortraitFrames[] rows;
    }
}
