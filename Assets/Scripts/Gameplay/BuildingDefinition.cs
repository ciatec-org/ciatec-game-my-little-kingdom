using System;
using UnityEngine;

namespace MeuPequenoReino
{
    [Serializable]
    public struct TrialAxis
    {
        public float x, y, z;

        public TrialAxis(float x, float y, float z)
        {
            this.x = x;
            this.y = y;
            this.z = z;
        }
    }

    [Serializable]
    public sealed class TrialDefinition
    {
        public TrialModel model;
        public float rotation;
        public TrialAxis rotationAxis = new TrialAxis(0f, 1f, 0f);
        public bool structuralMatch;
    }

    [CreateAssetMenu(menuName = "Meu Pequeno Reino/Construção")]
    public sealed class BuildingDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        public int requiredPieces = 5;
        public BuildingDefinition prerequisite;
        public bool opensObservatory;
        public TrialDefinition[] trials;
    }
}
