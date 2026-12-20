using System;
using System.IO;
using MeuPequenoReino.Gallery;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MeuPequenoReino.Editor
{
    /// <summary>
    /// Idempotent Editor builder for AN-01 (Option 2 engineering milestone):
    /// creates configurable authorial species profiles, attaches and configures VillageAnimalEcosystem
    /// on VillageAuthoring.unity, and applies the selected villager scale multiplier.
    /// </summary>
    public static class VillageAnimalEcosystemBuilder
    {
        private const string SpeciesFolder = "Assets/Data/Animals/Species";
        private const string ResidentsArtFolder = "Assets/Art/Converted/Characters/VillageResidents";
        private const string AuthorialAnimalsArtRoot = "Assets/Art/Converted/Animals/Authorial";
        private const string VillageScenePath = "Assets/Scenes/VillageAuthoring.unity";
        private const string UnlitSpriteMatPath = "Assets/Art/Converted/ExperimentalVillage/Gallery/UnlitSprites.mat";

        private static readonly string[] ResidentSkinIds = { "fair", "peach", "tan", "brown", "deep", "ebony" };
        private static readonly string[] ResidentShirtIds = { "blue", "green", "ochre", "terracotta", "plum", "linen" };

        [MenuItem("Meu Pequeno Reino/AN-01 â€” Configurar Ecossistema Animal e Moradores")]
        public static void BuildAll()
        {
            ConfigureResidentSpriteImporters();
            ConfigureAuthorialAnimalImporters();
            Directory.CreateDirectory(SpeciesFolder);

            var chicken = CreateOrUpdateProfile("Species_Chicken", p =>
            {
                p.speciesId = "chicken";
                p.displayName = "Galinha";
                p.kind = AnimalSpeciesKind.Chicken;
                p.isAuthorialArt = true;
                p.artProvenanceNote = "Original authorial isometric pixel-art chicken sprite sheet (4 frames: Idle, Walk0, Walk1, Peck; 32x32 PNG, 100 PPU, Point filter, bottom-center pivot).";
                p.allowInsideVillagePerimeter = true;
                p.allowOutsideVillagePerimeter = true;
                p.allowDryLand = true;
                p.allowWater = false;
                p.preferWater = false;
                p.preferWoodland = false;
                p.canFly = false;
                p.exteriorPerimeterBuffer = 0;
                p.avoidRoads = true;
                AssignAuthorialFrames(p, "Chicken", "Idle", "Walk0", "Walk1", "Peck");
                p.visualScale = 0.66f;
                p.tint = Color.white;
                p.walkFps = 6.5f;
                p.actionFps = 3.2f;
                p.strideCyclesPerUnit = 3.2f;
                p.walkSpeedRange = new Vector2(0.24f, 0.36f);
                p.idleDurationRange = new Vector2(1.4f, 3.6f);
                p.actionDurationRange = new Vector2(1.8f, 4.2f);
                p.restDurationRange = new Vector2(4.0f, 8.5f);
                p.wanderStepsRange = new Vector2Int(2, 4);
                p.grazeOrPeckWeight = 0.46f;
                p.restWeight = 0.14f;
                p.preferredHabitatRadius = 4.5f;
                p.cohesionRadius = 2.6f;
                p.cohesionStrength = 0.42f;
                p.separationRadius = 0.42f;
                p.nightRestBias = 0.88f;
                p.nightSpeedScale = 0.45f;
            });

            var bird = CreateOrUpdateProfile("Species_Bird", p =>
            {
                p.speciesId = "bird";
                p.displayName = "Passarinho";
                p.kind = AnimalSpeciesKind.Bird;
                p.isAuthorialArt = true;
                p.artProvenanceNote = "Original OpenAI ImageGen sparrow sheet; uniformly sampled to 30x26 transparent PNG frames.";
                p.allowInsideVillagePerimeter = true;
                p.allowOutsideVillagePerimeter = true;
                p.allowDryLand = true;
                p.allowWater = false;
                p.preferWater = false;
                p.preferWoodland = false;
                p.canFly = true;
                p.exteriorPerimeterBuffer = 0;
                p.avoidRoads = true;
                AssignAuthorialFrames(p, "Bird", "Idle", "Hop", "Walk", "Peck");
                var flyOut = LoadAuthorialFrame("Bird", "FlyOut");
                p.flyFrames = new[] { LoadAuthorialFrame("Bird", "FlyUp"), flyOut, LoadAuthorialFrame("Bird", "FlyDown"), flyOut };
                p.landingFrames = new[] { LoadAuthorialFrame("Bird", "Land") };
                p.visualScale = 0.55f;
                p.tint = Color.white;
                p.walkSpeedRange = new Vector2(0.28f, 0.42f);
                p.flySpeedRange = new Vector2(1.35f, 1.85f);
                p.flightApexHeight = 0.88f;
                p.idleDurationRange = new Vector2(1.2f, 3.2f);
                p.actionDurationRange = new Vector2(1.4f, 3.0f);
                p.restDurationRange = new Vector2(3.5f, 7.5f);
                p.wanderStepsRange = new Vector2Int(1, 3);
                p.grazeOrPeckWeight = 0.34f;
                p.restWeight = 0.16f;
                p.flyWeight = 0.44f;
                p.preferredHabitatRadius = 7.0f;
                p.cohesionRadius = 3.0f;
                p.cohesionStrength = 0.20f;
                p.separationRadius = 0.38f;
                p.nightRestBias = 0.92f;
                p.nightSpeedScale = 0.35f;
            });

            var sheep = CreateOrUpdateProfile("Species_Sheep", p =>
            {
                p.speciesId = "sheep";
                p.displayName = "Ovelha";
                p.kind = AnimalSpeciesKind.Sheep;
                p.isAuthorialArt = true;
                p.artProvenanceNote = "Original authorial isometric pixel-art sheep sprite sheet (4 frames: Idle, Walk0, Walk1, Graze; 40x40 PNG, 100 PPU, Point filter, bottom-center pivot).";
                p.allowInsideVillagePerimeter = false;
                p.allowOutsideVillagePerimeter = true;
                p.allowDryLand = true;
                p.allowWater = false;
                p.preferWater = false;
                p.preferWoodland = false;
                p.canFly = false;
                p.exteriorPerimeterBuffer = 1;
                p.avoidRoads = true;
                AssignAuthorialFrames(p, "Sheep", "Idle", "Walk0", "Walk1", "Graze");
                p.visualScale = 0.68f;
                p.tint = Color.white;
                p.walkFps = 5.5f;
                p.actionFps = 2.6f;
                p.strideCyclesPerUnit = 2.6f;
                p.walkSpeedRange = new Vector2(0.22f, 0.34f);
                p.idleDurationRange = new Vector2(1.8f, 4.4f);
                p.actionDurationRange = new Vector2(2.8f, 6.2f);
                p.restDurationRange = new Vector2(5.0f, 10.5f);
                p.wanderStepsRange = new Vector2Int(2, 5);
                p.grazeOrPeckWeight = 0.48f;
                p.restWeight = 0.18f;
                p.preferredHabitatRadius = 5.5f;
                p.cohesionRadius = 3.4f;
                p.cohesionStrength = 0.55f;
                p.separationRadius = 0.62f;
                p.nightRestBias = 0.84f;
                p.nightSpeedScale = 0.45f;
            });

            var cow = CreateOrUpdateProfile("Species_Cow", p =>
            {
                p.speciesId = "cow";
                p.displayName = "Vaca";
                p.kind = AnimalSpeciesKind.Cow;
                p.isAuthorialArt = true;
                p.artProvenanceNote = "Original authorial isometric pixel-art cow sprite sheet (4 frames: Idle, Walk0, Walk1, Graze; 52x44 PNG, 100 PPU, Point filter, bottom-center pivot).";
                p.allowInsideVillagePerimeter = false;
                p.allowOutsideVillagePerimeter = true;
                p.allowDryLand = true;
                p.allowWater = false;
                p.preferWater = false;
                p.preferWoodland = false;
                p.canFly = false;
                p.exteriorPerimeterBuffer = 1;
                p.avoidRoads = true;
                AssignAuthorialFrames(p, "Cow", "Idle", "Walk0", "Walk1", "Graze");
                p.visualScale = 0.76f;
                p.tint = Color.white;
                p.walkFps = 4.8f;
                p.actionFps = 2.2f;
                p.strideCyclesPerUnit = 2.2f;
                p.walkSpeedRange = new Vector2(0.18f, 0.28f);
                p.idleDurationRange = new Vector2(2.4f, 5.4f);
                p.actionDurationRange = new Vector2(3.5f, 7.2f);
                p.restDurationRange = new Vector2(6.0f, 12.0f);
                p.wanderStepsRange = new Vector2Int(2, 4);
                p.grazeOrPeckWeight = 0.52f;
                p.restWeight = 0.20f;
                p.preferredHabitatRadius = 5.5f;
                p.cohesionRadius = 3.8f;
                p.cohesionStrength = 0.45f;
                p.separationRadius = 0.82f;
                p.nightRestBias = 0.82f;
                p.nightSpeedScale = 0.48f;
            });

            var duck = CreateOrUpdateProfile("Species_Duck", p =>
            {
                p.speciesId = "duck";
                p.displayName = "Pato";
                p.kind = AnimalSpeciesKind.Duck;
                p.isAuthorialArt = true;
                p.artProvenanceNote = "Original OpenAI ImageGen mallard sheet; uniformly sampled to 34x28 transparent PNG frames.";
                p.allowInsideVillagePerimeter = false;
                p.allowOutsideVillagePerimeter = true;
                p.allowDryLand = false;
                p.allowWater = true;
                p.preferWater = true;
                p.preferWoodland = false;
                p.canFly = false;
                p.exteriorPerimeterBuffer = 0;
                p.avoidRoads = true;
                AssignAuthorialFrames(p, "Duck", "Idle", "Swim0", "Swim1", "Dabble");
                p.swimFrames = p.walkFrames;
                p.strideCyclesPerUnit = 1.0f;
                p.swimFps = 3f;
                p.actionFps = 2.5f;
                p.visualScale = 0.66f;
                p.tint = Color.white;
                p.walkSpeedRange = new Vector2(0.24f, 0.38f);
                p.idleDurationRange = new Vector2(1.5f, 3.8f);
                p.actionDurationRange = new Vector2(1.8f, 4.0f);
                p.restDurationRange = new Vector2(4.0f, 8.5f);
                p.wanderStepsRange = new Vector2Int(2, 5);
                p.grazeOrPeckWeight = 0.28f;
                p.restWeight = 0.16f;
                p.preferredHabitatRadius = 6.0f;
                p.cohesionRadius = 3.0f;
                p.cohesionStrength = 0.48f;
                p.separationRadius = 0.48f;
                p.nightRestBias = 0.76f;
                p.nightSpeedScale = 0.50f;
            });

            var woodland = CreateOrUpdateProfile("Species_Woodland", p =>
            {
                p.speciesId = "woodland";
                p.displayName = "Cervo da Mata";
                p.kind = AnimalSpeciesKind.Woodland;
                p.isAuthorialArt = true;
                p.artProvenanceNote = "Original authorial isometric pixel-art woodland deer sprite sheet (4 frames: Idle, Walk0, Walk1, Graze; 48x48 PNG, 100 PPU, Point filter, bottom-center pivot).";
                p.allowInsideVillagePerimeter = false;
                p.allowOutsideVillagePerimeter = true;
                p.allowDryLand = true;
                p.allowWater = false;
                p.preferWater = false;
                p.preferWoodland = true;
                p.canFly = false;
                p.exteriorPerimeterBuffer = 1;
                p.avoidRoads = true;
                AssignAuthorialFrames(p, "Deer", "Idle", "Walk0", "Walk1", "Graze");
                p.visualScale = 0.72f;
                p.tint = Color.white;
                p.walkFps = 5.5f;
                p.actionFps = 2.4f;
                p.strideCyclesPerUnit = 2.4f;
                p.walkSpeedRange = new Vector2(0.28f, 0.42f);
                p.idleDurationRange = new Vector2(2.0f, 4.8f);
                p.actionDurationRange = new Vector2(2.4f, 5.2f);
                p.restDurationRange = new Vector2(4.5f, 9.0f);
                p.wanderStepsRange = new Vector2Int(2, 5);
                p.grazeOrPeckWeight = 0.38f;
                p.restWeight = 0.18f;
                p.preferredHabitatRadius = 5.5f;
                p.cohesionRadius = 3.0f;
                p.cohesionStrength = 0.25f;
                p.separationRadius = 0.70f;
                p.nightRestBias = 0.42f;
                p.nightSpeedScale = 0.68f;
            });

            var zones = new[]
            {
                new VillageAnimalEcosystem.HabitatZoneConfig
                {
                    zoneName = "PÃ¡tio Interno",
                    species = chicken,
                    anchorCell = new Vector2Int(-1, 3),
                    radiusCells = 7,
                    initialCount = 3,
                    completedCount = 4,
                    insideVillageOnly = true,
                    outsideVillageOnly = false,
                    enabled = true
                },
                new VillageAnimalEcosystem.HabitatZoneConfig
                {
                    zoneName = "Quinta Externa",
                    species = chicken,
                    anchorCell = new Vector2Int(-1, -28),
                    radiusCells = 5,
                    initialCount = 2,
                    completedCount = 3,
                    insideVillageOnly = false,
                    outsideVillageOnly = true,
                    enabled = true
                },
                new VillageAnimalEcosystem.HabitatZoneConfig
                {
                    zoneName = "CÃ©us e Jardins",
                    species = bird,
                    anchorCell = new Vector2Int(2, -8),
                    radiusCells = 10,
                    initialCount = 2,
                    completedCount = 3,
                    insideVillageOnly = false,
                    outsideVillageOnly = false,
                    enabled = true
                },
                new VillageAnimalEcosystem.HabitatZoneConfig
                {
                    zoneName = "Pasto Oeste",
                    species = sheep,
                    anchorCell = new Vector2Int(-20, 2),
                    radiusCells = 6,
                    initialCount = 3,
                    completedCount = 4,
                    insideVillageOnly = false,
                    outsideVillageOnly = true,
                    enabled = true
                },
                new VillageAnimalEcosystem.HabitatZoneConfig
                {
                    zoneName = "Campina Rural Sul",
                    species = cow,
                    anchorCell = new Vector2Int(5, -26),
                    radiusCells = 6,
                    initialCount = 2,
                    completedCount = 3,
                    insideVillageOnly = false,
                    outsideVillageOnly = true,
                    enabled = true
                },
                new VillageAnimalEcosystem.HabitatZoneConfig
                {
                    zoneName = "Rio e Lago",
                    species = duck,
                    anchorCell = new Vector2Int(4, -17),
                    radiusCells = 7,
                    initialCount = 2,
                    completedCount = 3,
                    insideVillageOnly = false,
                    outsideVillageOnly = true,
                    enabled = true
                },
                new VillageAnimalEcosystem.HabitatZoneConfig
                {
                    zoneName = "Mata Leste",
                    species = woodland,
                    anchorCell = new Vector2Int(19, 3),
                    radiusCells = 6,
                    initialCount = 2,
                    completedCount = 3,
                    insideVillageOnly = false,
                    outsideVillageOnly = true,
                    enabled = true
                }
            };

            WireIntoVillageAuthoringScene(zones, villagerScaleMultiplier: 1.75f);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[AN-01] Species profiles (6) and VillageAnimalEcosystem wired cleanly into VillageAuthoring.unity.");
        }

        public static void ApplySelectedVillagerScale() => ApplyVillagerScaleToScene(1.75f);

        public static void ApplyVillagerScaleToScene(float multiplier)
        {
            var scene = EditorSceneManager.OpenScene(VillageScenePath, OpenSceneMode.Single);
            var proto = UnityEngine.Object.FindFirstObjectByType<VillagePrototype>(FindObjectsInactive.Include);
            if (proto == null)
                throw new InvalidOperationException("VillagePrototype not found in VillageAuthoring.unity");

            proto.SetVillagerScaleMultiplier(multiplier);
            EditorUtility.SetDirty(proto);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, VillageScenePath);
            Debug.Log($"[AN-01] Applied villagerScaleMultiplier={multiplier:0.##}x to VillageAuthoring.unity.");
        }

        private static void WireIntoVillageAuthoringScene(
            VillageAnimalEcosystem.HabitatZoneConfig[] zones,
            float? villagerScaleMultiplier)
        {
            var scene = EditorSceneManager.OpenScene(VillageScenePath, OpenSceneMode.Single);
            var layout = UnityEngine.Object.FindFirstObjectByType<VillageAuthoringLayout>(FindObjectsInactive.Include);
            var proto = UnityEngine.Object.FindFirstObjectByType<VillagePrototype>(FindObjectsInactive.Include);
            if (layout == null || proto == null)
                throw new InvalidOperationException("VillageAuthoringLayout or VillagePrototype missing in VillageAuthoring.unity");

            var eco = proto.GetComponent<VillageAnimalEcosystem>();
            if (eco == null)
                eco = proto.gameObject.AddComponent<VillageAnimalEcosystem>();

            var mat = AssetDatabase.LoadAssetAtPath<Material>(UnlitSpriteMatPath);
            eco.ConfigureRuntimeAssets(mat, zones, populationCap: 24);
            EditorUtility.SetDirty(eco);

            ApplyDiverseResidentSprites(proto);

            if (villagerScaleMultiplier.HasValue)
            {
                proto.SetVillagerScaleMultiplier(villagerScaleMultiplier.Value);
                EditorUtility.SetDirty(proto);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, VillageScenePath);
        }

        private static void ConfigureResidentSpriteImporters()
        {
            if (!Directory.Exists(ResidentsArtFolder))
                return;
            AssetDatabase.Refresh();
            foreach (var skin in ResidentSkinIds)
            {
                foreach (var shirt in ResidentShirtIds)
                {
                    string path = $"{ResidentsArtFolder}/Resident_{skin}_{shirt}.png";
                    ConfigurePixelSprite(path, ppu: 96f, pivot: new Vector2(0.5f, 0f));
                }
            }
        }

        private static void ConfigureAuthorialAnimalImporters()
        {
            if (!Directory.Exists(AuthorialAnimalsArtRoot))
                return;
            AssetDatabase.Refresh();
            foreach (var file in Directory.GetFiles(AuthorialAnimalsArtRoot, "*.png", SearchOption.AllDirectories))
            {
                string assetPath = file.Replace('\\', '/');
                ConfigurePixelSprite(assetPath, ppu: 100f, pivot: new Vector2(0.5f, 0f));
            }
        }

        private static void ConfigurePixelSprite(string assetPath, float ppu, Vector2 pivot)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
                return;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            bool dirty = false;
            if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; dirty = true; }
            if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; dirty = true; }
            if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; dirty = true; }
            if (importer.mipmapEnabled) { importer.mipmapEnabled = false; dirty = true; }
            if (importer.filterMode != FilterMode.Point) { importer.filterMode = FilterMode.Point; dirty = true; }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
            if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; dirty = true; }
            if (!Mathf.Approximately(importer.spritePixelsToUnits, ppu)) { importer.spritePixelsToUnits = ppu; dirty = true; }
            if (settings.spriteAlignment != (int)SpriteAlignment.Custom || (settings.spritePivot - pivot).sqrMagnitude > 0.0001f)
            {
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = pivot;
                importer.SetTextureSettings(settings);
                dirty = true;
            }
            if (dirty)
                importer.SaveAndReimport();
        }

        private static void ApplyDiverseResidentSprites(VillagePrototype proto)
        {
            var sprites = new Sprite[ResidentSkinIds.Length, ResidentShirtIds.Length];
            for (int s = 0; s < ResidentSkinIds.Length; s++)
            {
                for (int c = 0; c < ResidentShirtIds.Length; c++)
                {
                    string path = $"{ResidentsArtFolder}/Resident_{ResidentSkinIds[s]}_{ResidentShirtIds[c]}.png";
                    sprites[s, c] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                }
            }

            // Assign balanced skin x clothing combinations independently across Initial (8) and Completed (26) groups
            int initialIdx = 0;
            int completedIdx = 0;
            var so = new SerializedObject(proto);
            var patrolsProp = so.FindProperty("patrols");
            for (int i = 0; i < patrolsProp.arraySize; i++)
            {
                var entry = patrolsProp.GetArrayElementAtIndex(i);
                if (entry.FindPropertyRelative("animal").boolValue)
                    continue;

                var actorObj = entry.FindPropertyRelative("actor").objectReferenceValue as Transform;
                var picObj = entry.FindPropertyRelative("picture").objectReferenceValue as SpriteRenderer;
                if (actorObj == null || picObj == null)
                    continue;

                bool inCompleted = actorObj.parent != null && actorObj.parent.name.Contains("26");
                int idx = inCompleted ? completedIdx++ : initialIdx++;
                int skinIndex = idx % ResidentSkinIds.Length;
                int shirtIndex = (idx + (idx / ResidentSkinIds.Length) * 2) % ResidentShirtIds.Length;
                var chosen = sprites[skinIndex, shirtIndex];
                if (chosen == null)
                    continue;

                picObj.sprite = chosen;
                EditorUtility.SetDirty(picObj);
                var framesProp = entry.FindPropertyRelative("frames");
                framesProp.arraySize = 1;
                framesProp.GetArrayElementAtIndex(0).objectReferenceValue = chosen;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(proto);
        }

        private static VillageAnimalSpeciesProfile CreateOrUpdateProfile(string fileName, Action<VillageAnimalSpeciesProfile> configure)
        {
            string path = $"{SpeciesFolder}/{fileName}.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VillageAnimalSpeciesProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VillageAnimalSpeciesProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            configure(profile);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static void AssignAuthorialFrames(
            VillageAnimalSpeciesProfile profile,
            string folderKey,
            string idleName,
            string walk0Name,
            string walk1Name,
            string actionName)
        {
            var idle = AssetDatabase.LoadAssetAtPath<Sprite>($"{AuthorialAnimalsArtRoot}/{folderKey}/{folderKey}_{idleName}.png");
            var walk0 = AssetDatabase.LoadAssetAtPath<Sprite>($"{AuthorialAnimalsArtRoot}/{folderKey}/{folderKey}_{walk0Name}.png");
            var walk1 = AssetDatabase.LoadAssetAtPath<Sprite>($"{AuthorialAnimalsArtRoot}/{folderKey}/{folderKey}_{walk1Name}.png");
            var action = AssetDatabase.LoadAssetAtPath<Sprite>($"{AuthorialAnimalsArtRoot}/{folderKey}/{folderKey}_{actionName}.png");
            if (idle == null || walk0 == null || walk1 == null || action == null)
                throw new InvalidOperationException($"Missing authorial animal sprite(s) in {AuthorialAnimalsArtRoot}/{folderKey}");

            profile.idleFrames = new[] { idle };
            profile.walkFrames = new[] { walk0, idle, walk1, idle };
            profile.grazeOrPeckFrames = new[] { action, idle };
            profile.restFrames = new[] { idle };
            profile.swimFrames = Array.Empty<Sprite>();
            profile.flyFrames = Array.Empty<Sprite>();
            profile.landingFrames = Array.Empty<Sprite>();
        }

        private static Sprite LoadAuthorialFrame(string species, string name)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{AuthorialAnimalsArtRoot}/{species}/{species}_{name}.png");
            if (sprite == null)
                throw new InvalidOperationException($"Missing authorial sprite: {species}/{name}");
            return sprite;
        }
    }
}
