using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Tilemaps;

namespace MeuPequenoReino
{
    /// <summary>Animates a visual copy of the village while the title menu is open.</summary>
    public sealed class MenuVillageBackdrop : MonoBehaviour
    {
        struct Effect
        {
            public SpriteRenderer Renderer;
            public Vector3 Origin;
            public float Phase;
        }

        Effect[] glints = System.Array.Empty<Effect>();
        Effect[] smoke = System.Array.Empty<Effect>();
        Transform[] trees = System.Array.Empty<Transform>();
        Quaternion[] treeRotations = System.Array.Empty<Quaternion>();
        float age, nextFrame;

        public void Initialize(VillageWorld village, Vector2 center, float halfHeight, Sprite glint, Sprite puff)
        {
            village.cameraDrag.enabled = false;
            var camera = village.cameraDrag.mapCamera;
            camera.name = "Static Menu Camera";
            camera.transform.position = new Vector3(center.x, center.y, -10f);
            camera.orthographicSize = halfHeight;
            camera.allowHDR = false;
            camera.allowMSAA = false;
            camera.depth = 10;
            foreach (var raycaster in GetComponentsInChildren<BaseRaycaster>(true))
                raycaster.enabled = false;
            foreach (var collider in GetComponentsInChildren<Collider2D>(true))
                collider.enabled = false;
            foreach (var collider in GetComponentsInChildren<Collider>(true))
                collider.enabled = false;

            VillageBuilding castle = null, mill = null, forge = null;
            foreach (var building in village.buildings)
            {
                building.PresentAsScenery();
                if (building.IsCastle)
                    castle = building;
                else if (building.definition.id == "Moinho")
                    mill = building;
                else if (building.definition.id == "Ferraria")
                    forge = building;
            }

            // Give one walker per bank an initial destination across the existing bridge.
            float bridgeX = village.navigation.bridge.transform.position.x;
            bool fromWest = false, fromEast = false;
            foreach (var walker in village.villagers)
            {
                VillageBuilding firstStop = null;
                if (!fromWest && castle != null && walker.startPosition.x < bridgeX - 1)
                {
                    firstStop = castle;
                    fromWest = true;
                }
                else if (!fromEast && mill != null && walker.startPosition.x > bridgeX + 1)
                {
                    firstStop = mill;
                    fromEast = true;
                }
                walker.Initialize(village.navigation, village.buildings, firstStop);
            }
            MenuVillagePopulation.AddWalkers(village, center, halfHeight);
            MenuVillagePopulation.PlaceAnimals(village, center, halfHeight);

            if (glint != null)
                glints = CreateGlints(village.navigation.water, glint, center, halfHeight);
            if (puff != null && forge != null)
                smoke = CreateSmoke(forge, puff);
            CollectTrees(center, halfHeight);
        }

        Effect[] CreateGlints(Tilemap water, Sprite sprite, Vector2 center, float halfHeight)
        {
            var cells = new List<Vector3>();
            var visible = new Rect(center.x - halfHeight * 1.6f, center.y - halfHeight, halfHeight * 3.2f, halfHeight * 2);
            foreach (var cell in water.cellBounds.allPositionsWithin)
            {
                if (!water.HasTile(cell))
                    continue;
                var point = water.GetCellCenterWorld(cell);
                if (visible.Contains(point) && Mathf.Abs(cell.x * 31 + cell.y * 19) % 9 == 0)
                    cells.Add(point);
            }

            int order = water.GetComponent<TilemapRenderer>().sortingOrder + 1;
            int count = Mathf.Min(cells.Count, 18);
            var result = new Effect[count];
            for (int i = 0; i < count; i++)
                result[i] = MakeEffect("River glint", sprite, cells[i * cells.Count / count], order, 2.5f, i * .618f);
            return result;
        }

        Effect[] CreateSmoke(VillageBuilding forge, Sprite sprite)
        {
            var building = forge.completedArt.GetComponentInChildren<SpriteRenderer>(true);
            if (building == null)
                return System.Array.Empty<Effect>();

            var box = building.bounds;
            var origin = new Vector3(box.center.x + box.extents.x * .52f, box.max.y - box.size.y * .10f, 0);
            var result = new Effect[3];
            for (int i = 0; i < result.Length; i++)
                result[i] = MakeEffect("Forge chimney smoke", sprite, origin, 30500, 1.4f, i / 3f);
            return result;
        }

        Effect MakeEffect(string label, Sprite sprite, Vector3 origin, int order, float scale, float phase)
        {
            var effect = new GameObject(label);
            effect.transform.SetParent(transform, false);
            effect.transform.position = origin;
            effect.transform.localScale = Vector3.one * scale;
            var renderer = effect.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            renderer.color = Color.clear;
            return new Effect { Renderer = renderer, Origin = origin, Phase = phase };
        }

        void CollectTrees(Vector2 center, float halfHeight)
        {
            var selected = new List<Transform>(6);
            var rotations = new List<Quaternion>(6);
            foreach (var tree in GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (tree.sprite == null || !tree.sprite.name.StartsWith("Tree_", System.StringComparison.Ordinal))
                    continue;
                var p = tree.transform.position;
                if (p.x < center.x || p.x > center.x + halfHeight * 1.4f || Mathf.Abs(p.y - center.y) > halfHeight)
                    continue;
                selected.Add(tree.transform);
                rotations.Add(tree.transform.localRotation);
                if (selected.Count == 6)
                    break;
            }
            trees = selected.ToArray();
            treeRotations = rotations.ToArray();
        }

        void Update()
        {
            age += Time.unscaledDeltaTime;
            if (age < nextFrame)
                return;
            nextFrame = age + .08f;

            foreach (var glint in glints)
            {
                float phase = Mathf.Repeat(age * .22f + glint.Phase, 1);
                glint.Renderer.transform.position = glint.Origin + new Vector3(phase * .23f, -phase * .12f, 0);
                glint.Renderer.color = new Color(1f, 1f, 1f, .32f * Mathf.Sin(Mathf.PI * phase));
            }
            foreach (var puff in smoke)
            {
                float phase = Mathf.Repeat(age * .31f + puff.Phase, 1);
                puff.Renderer.transform.position = puff.Origin + new Vector3(.25f * phase * phase, .98f * phase, 0);
                puff.Renderer.transform.localScale = Vector3.one * Mathf.Lerp(1.3f, 2.5f, phase);
                puff.Renderer.color = new Color(1f, 1f, 1f, .48f * Mathf.Sin(Mathf.PI * phase));
            }
            for (int i = 0; i < trees.Length; i++)
                trees[i].localRotation = treeRotations[i] * Quaternion.Euler(0, 0, .8f * Mathf.Sin(age * .84f + i * 1.91f));
        }
    }
}
