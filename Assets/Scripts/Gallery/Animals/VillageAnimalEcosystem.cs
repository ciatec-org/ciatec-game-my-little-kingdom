using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MeuPequenoReino.Gallery
{
    /// <summary>
    /// Authoring-friendly manager for organic village fauna.
    /// Reuses VillageAuthoringLayout, GalleryLightingCycle, and GamePreferences.ReducedMotion,
    /// enforces strict perimeter/habitat restrictions (Section 15.2), uses a completely isolated
    /// environmental RNG (zero interaction with scientific trials), and staggers decisions for low CPU cost.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VillageAnimalEcosystem : MonoBehaviour
    {
        [Serializable]
        public sealed class HabitatZoneConfig
        {
            public string zoneName = "Zona";
            public VillageAnimalSpeciesProfile species;
            public Vector2Int anchorCell;
            [Range(2, 14)] public int radiusCells = 5;
            [Range(0, 8)] public int initialCount = 2;
            [Range(0, 8)] public int completedCount = 3;
            public bool insideVillageOnly;
            public bool outsideVillageOnly = true;
            public bool enabled = true;
        }

        [Header("Limites e determinismo ambiental (isolado de trials)")]
        [SerializeField, Range(0, 48)] private int maxTotalAnimals = 24;
        [SerializeField] private int environmentalSeed = 20260419;
        [SerializeField] private bool replaceLegacyAnimalPatrols = true;
        [SerializeField] private Material spriteMaterial;

        [Header("Zonas de habitat configuráveis (compatível com Editor da Vila)")]
        [SerializeField] private HabitatZoneConfig[] habitatZones = Array.Empty<HabitatZoneConfig>();

        private readonly List<VillageAnimalAgent> agents = new(32);
        private Transform runtimeContainer;
        private Texture2D flightShadowTexture;
        private Sprite flightShadowSprite;
        private VillageAuthoringLayout layout;
        private GalleryLightingCycle lighting;
        private VillageAnimalHabitatGrid activeGrid;
        private System.Random envRng;
        private int staggeredCursor;
        private bool currentStageComplete;
        private bool currentBridgeOpen = true;
        private bool presentationVisible = true;
        private bool initialized;

        public int MaxTotalAnimals
        {
            get => maxTotalAnimals;
            set => maxTotalAnimals = Mathf.Clamp(value, 0, 48);
        }

        public bool ReplaceLegacyAnimalPatrols => replaceLegacyAnimalPatrols;
        public HabitatZoneConfig[] HabitatZones => habitatZones;
        public IReadOnlyList<VillageAnimalAgent> Agents => agents;
        public int ActiveAnimalCount => agents.Count;
        public VillageAnimalHabitatGrid ActiveGrid => activeGrid;

        public void ConfigureRuntimeAssets(Material material, HabitatZoneConfig[] zones, int populationCap = 24)
        {
            spriteMaterial = material;
            habitatZones = zones ?? Array.Empty<HabitatZoneConfig>();
            maxTotalAnimals = Mathf.Clamp(populationCap, 0, 48);
        }

        public void InitializeForStage(
            VillageAuthoringLayout authoringLayout,
            GalleryLightingCycle lightingCycle,
            bool completeStage,
            bool bridgeOpen,
            bool visibleInPresentation)
        {
            layout = authoringLayout;
            lighting = lightingCycle;
            currentStageComplete = completeStage;
            currentBridgeOpen = bridgeOpen;
            presentationVisible = visibleInPresentation;

            if (layout == null)
                return;

            activeGrid = new VillageAnimalHabitatGrid(layout, completeStage, bridgeOpen);
            RebuildAgents();
            initialized = true;
        }

        public void SetPresentationVisibility(bool visible)
        {
            presentationVisible = visible;
            if (runtimeContainer != null)
                runtimeContainer.gameObject.SetActive(visible);
        }

        private void EnsureContainer()
        {
            if (runtimeContainer != null)
                return;
            var existing = transform.Find("Fauna Organica (Runtime)");
            if (existing != null)
            {
                runtimeContainer = existing;
                return;
            }
            var go = new GameObject("Fauna Organica (Runtime)");
            go.transform.SetParent(layout != null && layout.Scenery != null ? layout.Scenery : transform, false);
            runtimeContainer = go.transform;
        }

        private void ClearAgents()
        {
            agents.Clear();
            if (runtimeContainer == null)
                return;
            for (int i = runtimeContainer.childCount - 1; i >= 0; i--)
            {
                var child = runtimeContainer.GetChild(i).gameObject;
                if (Application.isPlaying)
                    Destroy(child);
                else
                    DestroyImmediate(child);
            }
        }

        private void RebuildAgents()
        {
            EnsureContainer();
            ClearAgents();
            runtimeContainer.gameObject.SetActive(presentationVisible);

            if (habitatZones == null || habitatZones.Length == 0 || maxTotalAnimals <= 0)
                return;

            // Dedicated environmental RNG — completely isolated from UnityEngine.Random and scientific trial selection
            envRng = new System.Random(unchecked(environmentalSeed ^ (currentStageComplete ? 0x3C6EF372 : 0x1B873593)));
            var usedSpawnCells = new HashSet<Vector2Int>();

            for (int z = 0; z < habitatZones.Length && agents.Count < maxTotalAnimals; z++)
            {
                var zone = habitatZones[z];
                if (zone == null || !zone.enabled || zone.species == null)
                    continue;

                int targetCount = currentStageComplete ? zone.completedCount : zone.initialCount;
                if (targetCount <= 0)
                    continue;

                // Enforce Section 15.2 invariant even if a zone was misconfigured in the Inspector
                bool reqInside = zone.insideVillageOnly && zone.species.CanInhabitVillageInterior;
                bool reqOutside = zone.outsideVillageOnly || !zone.species.CanInhabitVillageInterior;

                var validCells = activeGrid.CollectValidCells(
                    zone.species,
                    zone.anchorCell,
                    zone.radiusCells,
                    requireInsideVillage: reqInside,
                    requireOutsideVillage: reqOutside);

                if (validCells.Count == 0)
                    continue;

                // Deterministic Fisher-Yates shuffle on isolated environmental RNG
                for (int i = validCells.Count - 1; i > 0; i--)
                {
                    int swap = envRng.Next(i + 1);
                    (validCells[i], validCells[swap]) = (validCells[swap], validCells[i]);
                }

                int spawnedHere = 0;
                for (int i = 0; i < validCells.Count && spawnedHere < targetCount && agents.Count < maxTotalAnimals; i++)
                {
                    var cell = validCells[i];
                    if (usedSpawnCells.Contains(cell))
                        continue;

                    // Keep initial spawns slightly spaced apart
                    bool tooClose = false;
                    foreach (var otherCell in usedSpawnCells)
                    {
                        if ((otherCell - cell).sqrMagnitude < 2)
                        {
                            tooClose = true;
                            break;
                        }
                    }
                    if (tooClose && validCells.Count - i > targetCount - spawnedHere)
                        continue;

                    usedSpawnCells.Add(cell);
                    SpawnAgent(zone, cell, spawnedHere + 1, reqInside, reqOutside);
                    spawnedHere++;
                }
            }
        }

        private void SpawnAgent(HabitatZoneConfig zone, Vector2Int spawnCell, int localIndex, bool reqInside, bool reqOutside)
        {
            var go = new GameObject($"{zone.species.displayName} · {zone.zoneName} #{localIndex:00}");
            go.transform.SetParent(runtimeContainer, false);
            go.transform.position = activeGrid.CellToWorld(spawnCell);

            var group = go.AddComponent<SortingGroup>();
            group.sortingOrder = VillagePrototype.GroundOrder(go.transform.position.y);

            var bodyGo = new GameObject("Sprite");
            bodyGo.transform.SetParent(go.transform, false);
            var body = bodyGo.AddComponent<SpriteRenderer>();
            body.sortingOrder = 0;
            if (spriteMaterial != null)
                body.sharedMaterial = spriteMaterial;

            SpriteRenderer shadow = null;
            if (zone.species.kind == AnimalSpeciesKind.Bird && zone.species.canFly)
            {
                var shadowGo = new GameObject("Shadow");
                shadowGo.transform.SetParent(go.transform, false);
                shadow = shadowGo.AddComponent<SpriteRenderer>();
                shadow.sprite = FlightShadowSprite();
                shadow.sortingOrder = -1;
                shadow.enabled = false;
                if (spriteMaterial != null)
                    shadow.sharedMaterial = spriteMaterial;
            }

            var agent = new VillageAnimalAgent(
                zone.species,
                go.transform,
                body,
                group,
                spawnCell,
                zone.anchorCell,
                zone.radiusCells,
                reqInside,
                reqOutside,
                envRng, shadow);

            agents.Add(agent);
        }

        private Sprite FlightShadowSprite()
        {
            if (flightShadowSprite != null) return flightShadowSprite;
            // Shared five-row pixel oval, drawn only at a flying bird's ground contact.
            flightShadowTexture = new Texture2D(13, 7, TextureFormat.RGBA32, false);
            flightShadowTexture.name = "Bird flight shadow";
            flightShadowTexture.filterMode = FilterMode.Point;
            var pixels = new Color32[13 * 7];
            for (int y = 0; y < 7; y++)
            for (int x = 0; x < 13; x++)
            {
                float radius = Mathf.Pow((x - 6f) / 6f, 2f) + Mathf.Pow((y - 3f) / 3f, 2f);
                byte alpha = radius <= 0.68f ? (byte)255 : radius <= 1f ? (byte)125 : (byte)0;
                pixels[y * 13 + x] = new Color32(255, 255, 255, alpha);
            }
            flightShadowTexture.SetPixels32(pixels);
            flightShadowTexture.Apply(false, true);
            flightShadowSprite = Sprite.Create(flightShadowTexture, new Rect(0, 0, 13, 7), new Vector2(.5f, .5f), 100f);
            return flightShadowSprite;
        }

        private void OnDestroy()
        {
            if (flightShadowSprite != null) Destroy(flightShadowSprite);
            if (flightShadowTexture != null) Destroy(flightShadowTexture);
        }

        private void Update()
        {
            if (!initialized || !presentationVisible || activeGrid == null || agents.Count == 0)
                return;

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            StepSimulation(dt);
        }

        /// <summary>
        /// Deterministic step entry point used both by Update() and by automated verification tests.
        /// </summary>
        public void StepSimulation(float dt, float? overrideNightFactor = null, bool? overrideReducedMotion = null)
        {
            if (activeGrid == null || agents.Count == 0)
                return;

            float nightFactor = overrideNightFactor ?? (lighting != null ? lighting.NightFactor : 0f);
            bool reducedMotion = overrideReducedMotion ?? GamePreferences.ReducedMotion;

            // Stagger new pathfinding decisions: at most 3 agents start new path searches per frame
            const int decisionsPerTick = 3;
            int count = agents.Count;
            for (int i = 0; i < count; i++)
            {
                int idx = (staggeredCursor + i) % count;
                bool canDecide = i < decisionsPerTick;
                agents[idx].Tick(dt, nightFactor, reducedMotion, canDecide, activeGrid, agents, envRng);
            }
            staggeredCursor = (staggeredCursor + decisionsPerTick) % count;
        }
    }
}
