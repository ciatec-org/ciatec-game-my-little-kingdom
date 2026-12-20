using System;
using UnityEngine;

namespace MeuPequenoReino.Gallery
{
    public enum AnimalSpeciesKind
    {
        Chicken,
        Bird,
        Sheep,
        Cow,
        Duck,
        Woodland
    }

    public enum AnimalFacing
    {
        SouthEast,
        SouthWest,
        NorthEast,
        NorthWest
    }

    public enum AnimalBehaviorState
    {
        Idle,
        Wander,
        GrazeOrPeck,
        Rest,
        Swim,
        Fly,
        ReturnHome
    }

    /// <summary>
    /// Reusable, configurable per-species definition separating artistic sprite frames,
    /// spatial habitat rules, and organic behavioral parameters.
    /// Designed so final authorial pixel-art sprite sheets drop in directly with zero code refactoring.
    /// </summary>
    [CreateAssetMenu(menuName = "Meu Pequeno Reino/Fauna/Perfil de EspÃ©cie Animal")]
    public sealed class VillageAnimalSpeciesProfile : ScriptableObject
    {
        [Header("Identidade e proveniÃªncia da arte")]
        public string speciesId = "chicken";
        public string displayName = "Galinha";
        public AnimalSpeciesKind kind = AnimalSpeciesKind.Chicken;
        [Tooltip("False while using temporary existing repository sprites as development placeholders.")]
        public bool isAuthorialArt;
        public string artProvenanceNote = "Temporary development placeholder â€” awaiting authorial sprite sheet.";

        [Header("Regras espaciais e de perÃ­metro (SeÃ§Ã£o 15.2)")]
        [Tooltip("Only Chicken and Bird may inhabit the interior of the village perimeter.")]
        public bool allowInsideVillagePerimeter;
        public bool allowOutsideVillagePerimeter = true;
        public bool allowDryLand = true;
        public bool allowWater;
        public bool preferWater;
        public bool preferWoodland;
        public bool canFly;
        [Tooltip("Extra cell margin kept away from the outer village perimeter fence/wall for large external species.")]
        [Min(0)] public int exteriorPerimeterBuffer = 1;
        public bool avoidRoads = true;

        [Header("Conjuntos de animaÃ§Ã£o (drop-in para spritesheets autorais)")]
        public Sprite[] idleFrames = Array.Empty<Sprite>();
        public Sprite[] walkFrames = Array.Empty<Sprite>();
        public Sprite[] grazeOrPeckFrames = Array.Empty<Sprite>();
        public Sprite[] restFrames = Array.Empty<Sprite>();
        public Sprite[] swimFrames = Array.Empty<Sprite>();
        public Sprite[] flyFrames = Array.Empty<Sprite>();
        public Sprite[] landingFrames = Array.Empty<Sprite>();

        [Header("Vista traseira nordeste (espelhada para noroeste)")]
        public Sprite[] northIdleFrames = Array.Empty<Sprite>();
        public Sprite[] northWalkFrames = Array.Empty<Sprite>();
        public Sprite[] northGrazeOrPeckFrames = Array.Empty<Sprite>();
        public Sprite[] northRestFrames = Array.Empty<Sprite>();
        public Sprite[] northSwimFrames = Array.Empty<Sprite>();
        public Sprite[] northFlyFrames = Array.Empty<Sprite>();
        public Sprite[] northLandingFrames = Array.Empty<Sprite>();

        [Min(0.5f)] public float idleFps = 2.5f;
        [Min(0.5f)] public float walkFps = 7.0f;
        [Min(0.5f)] public float actionFps = 4.5f;
        [Min(0.5f)] public float restFps = 1.5f;
        [Min(0.5f)] public float swimFps = 5.0f;
        [Min(0.5f)] public float flyFps = 10.0f;
        [Tooltip("Animation stride cycles per world unit moved so leg movement matches ground speed without sliding.")]
        [Min(0.2f)] public float strideCyclesPerUnit = 2.6f;

        [Header("ApresentaÃ§Ã£o visual")]
        public bool spritesFaceRightByDefault = true;
        [Min(0.05f)] public float visualScale = 0.45f;
        public Color tint = Color.white;
        public Vector2 spriteOffset = Vector2.zero;

        [Header("ParÃ¢metros de comportamento orgÃ¢nico")]
        public Vector2 walkSpeedRange = new(0.28f, 0.42f);
        public Vector2 flySpeedRange = new(1.25f, 1.75f);
        public Vector2 idleDurationRange = new(1.6f, 4.4f);
        public Vector2 actionDurationRange = new(2.0f, 5.2f);
        public Vector2 restDurationRange = new(4.5f, 10.5f);
        public Vector2Int wanderStepsRange = new(2, 5);
        [Range(0f, 1f)] public float grazeOrPeckWeight = 0.36f;
        [Range(0f, 1f)] public float restWeight = 0.14f;
        [Range(0f, 1f)] public float flyWeight = 0.28f;
        [Range(0.2f, 2.0f)] public float flightApexHeight = 0.95f;

        [Header("CoesÃ£o de grupo e territÃ³rio")]
        [Min(0.1f)] public float preferredHabitatRadius = 4.5f;
        [Min(0f)] public float cohesionRadius = 2.8f;
        [Range(0f, 1f)] public float cohesionStrength = 0.35f;
        [Min(0.05f)] public float separationRadius = 0.55f;

        [Header("Ritmo dia / noite")]
        [Tooltip("How strongly nighttime shifts this diurnal species toward resting and short movements (0 = active at night, 1 = mostly rests).")]
        [Range(0f, 1f)] public float nightRestBias = 0.78f;
        [Range(0.15f, 1f)] public float nightSpeedScale = 0.55f;

        /// <summary>
        /// Enforces the authoritative Section 15.2 spatial invariant:
        /// ONLY Chicken and Bird may inhabit the village interior.
        /// </summary>
        public bool CanInhabitVillageInterior =>
            allowInsideVillagePerimeter && (kind == AnimalSpeciesKind.Chicken || kind == AnimalSpeciesKind.Bird);

        public Sprite[] ResolveFrames(AnimalBehaviorState state)
        {
            Sprite[] chosen = state switch
            {
                AnimalBehaviorState.Wander or AnimalBehaviorState.ReturnHome => walkFrames,
                AnimalBehaviorState.GrazeOrPeck => grazeOrPeckFrames,
                AnimalBehaviorState.Rest => restFrames,
                AnimalBehaviorState.Swim => swimFrames,
                AnimalBehaviorState.Fly => flyFrames,
                _ => idleFrames
            };

            if (chosen != null && chosen.Length > 0)
                return chosen;
            if (idleFrames != null && idleFrames.Length > 0)
                return idleFrames;
            if (walkFrames != null && walkFrames.Length > 0)
                return walkFrames;
            return Array.Empty<Sprite>();
        }

        public Sprite[] ResolveFrames(AnimalBehaviorState state, AnimalFacing facing)
        {
            if (facing is AnimalFacing.NorthEast or AnimalFacing.NorthWest)
            {
                Sprite[] chosen = state switch
                {
                    AnimalBehaviorState.Wander or AnimalBehaviorState.ReturnHome => northWalkFrames,
                    AnimalBehaviorState.GrazeOrPeck => northGrazeOrPeckFrames,
                    AnimalBehaviorState.Rest => northRestFrames,
                    AnimalBehaviorState.Swim => northSwimFrames,
                    AnimalBehaviorState.Fly => northFlyFrames,
                    _ => northIdleFrames
                };
                if (chosen is { Length: > 0 }) return chosen;
            }
            return ResolveFrames(state);
        }

        public Sprite[] ResolveLandingFrames(AnimalFacing facing)
        {
            if ((facing is AnimalFacing.NorthEast or AnimalFacing.NorthWest) &&
                northLandingFrames is { Length: > 0 })
                return northLandingFrames;
            return landingFrames;
        }

        public float ResolveBaseFps(AnimalBehaviorState state) => state switch
        {
            AnimalBehaviorState.Wander or AnimalBehaviorState.ReturnHome => walkFps,
            AnimalBehaviorState.GrazeOrPeck => actionFps,
            AnimalBehaviorState.Rest => restFps,
            AnimalBehaviorState.Swim => swimFps,
            AnimalBehaviorState.Fly => flyFps,
            _ => idleFps
        };

        private void OnValidate()
        {
            if (kind != AnimalSpeciesKind.Chicken && kind != AnimalSpeciesKind.Bird)
                allowInsideVillagePerimeter = false;
            if (kind != AnimalSpeciesKind.Bird)
                canFly = false;
            walkSpeedRange.x = Mathf.Max(0.05f, walkSpeedRange.x);
            walkSpeedRange.y = Mathf.Max(walkSpeedRange.x, walkSpeedRange.y);
            idleDurationRange.x = Mathf.Max(0.3f, idleDurationRange.x);
            idleDurationRange.y = Mathf.Max(idleDurationRange.x, idleDurationRange.y);
            actionDurationRange.x = Mathf.Max(0.4f, actionDurationRange.x);
            actionDurationRange.y = Mathf.Max(actionDurationRange.x, actionDurationRange.y);
            restDurationRange.x = Mathf.Max(0.8f, restDurationRange.x);
            restDurationRange.y = Mathf.Max(restDurationRange.x, restDurationRange.y);
            wanderStepsRange.x = Mathf.Max(1, wanderStepsRange.x);
            wanderStepsRange.y = Mathf.Max(wanderStepsRange.x, wanderStepsRange.y);
        }
    }
}
