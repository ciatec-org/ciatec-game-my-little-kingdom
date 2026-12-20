using System;
using System.Linq;
using MeuPequenoReino.Core;
using MeuPequenoReino.Gallery;
using UnityEngine;
using UnityEngine.UI;

namespace MeuPequenoReino
{
    public sealed class VillageBuilding : MonoBehaviour
    {
        public BuildingDefinition definition;
        public bool isBridge;
        public GameObject completedArt, plotArt;
        public Transform entrance, doorway;
        public Button button;
        public Image labelBackground;
        public Text label;
        public Image plotIcon;
        public Image padlockBadge;
        public VillageBuildingArtCatalog artCatalog;
        GameSession session;
        KingdomDefinition kingdom;
        Action<VillageBuilding> selected;
        [SerializeField] string lotId;
        bool bound;
        bool isSelected;
        Sprite markerPlateSprite;
        bool hasDefaultSignLayout;
        Vector2 defaultSignAnchoredPosition;
        Vector2 defaultSignSizeDelta;
        bool defaultSignPreserveAspect;
        public string LotId => lotId;
        public bool IsCastle => definition == null;
        public int Index => IsCastle ? -1 : kingdom.IndexOf(definition);
        public bool Built => BuiltFor(session, kingdom);

        public bool BuiltFor(GameSession gameSession, KingdomDefinition kingdomDefinition) =>
            IsCastle || gameSession.IsBuilt(kingdomDefinition.IndexOf(definition));

        public void BindPlacement(VillageAuthoringLayout layout, VillagePlacement placement, Camera camera)
        {
            if (completedArt != null) completedArt.SetActive(false);
            if (plotArt != null) plotArt.SetActive(false);
            completedArt = isBridge ? placement.gameObject : placement.CompletedArt;
            plotArt = placement.InitialArt;
            if (completedArt == null || !isBridge && plotArt == null)
                throw new InvalidOperationException($"Arte incompleta para o lote {lotId}.");

            Vector3 anchor;
            if (isBridge)
            {
                anchor = ComputeBridgeCenter(layout, placement);
            }
            else
            {
                anchor = ComputeLotCenter(layout, placement);
            }

            transform.position = anchor;
            foreach (var canvas in GetComponentsInChildren<Canvas>(true))
                canvas.worldCamera = camera;
        }

        static Vector3 ComputeBridgeCenter(VillageAuthoringLayout layout, VillagePlacement placement)
        {
            var deck = placement.Deck(layout).ToArray();
            if (deck.Length == 0)
                return placement.PositionInStage(false);

            var waterCells = deck.Where(layout.IsWater).ToArray();
            var sample = waterCells.Length > 0 ? waterCells : deck;
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < sample.Length; i++)
                sum += layout.Point(sample[i]);
            return sum / sample.Length;
        }

        static Vector3 ComputeLotCenter(VillageAuthoringLayout layout, VillagePlacement placement)
        {
            var fp = placement.Footprint(layout, false);
            if (fp.width <= 0 || fp.height <= 0)
                return placement.PositionInStage(false);

            Vector3 sum = Vector3.zero;
            int count = 0;
            for (int y = fp.yMin; y < fp.yMax; y++)
            {
                for (int x = fp.xMin; x < fp.xMax; x++)
                {
                    sum += layout.Point(new Vector2Int(x, y));
                    count++;
                }
            }
            return count > 0 ? sum / count : placement.PositionInStage(false);
        }

        public void Initialize(GameSession gameSession, KingdomDefinition kingdomDefinition, Action<VillageBuilding> onSelected)
        {
            session = gameSession;
            kingdom = kingdomDefinition;
            selected = onSelected;
            CacheDefaultSignLayout();
            if (labelBackground != null && markerPlateSprite == null)
                markerPlateSprite = labelBackground.sprite;
            if (!bound && button != null)
            {
                button.onClick.AddListener(Click);
                bound = true;
            }
        }

        void CacheDefaultSignLayout()
        {
            if (hasDefaultSignLayout || button == null)
                return;
            var rect = button.transform as RectTransform;
            if (rect == null)
                return;
            defaultSignAnchoredPosition = rect.anchoredPosition;
            defaultSignSizeDelta = rect.sizeDelta;
            defaultSignPreserveAspect = labelBackground != null && labelBackground.preserveAspect;
            hasDefaultSignLayout = true;
        }

        /// <summary>
        /// Computes the world-space visual bounds of the completed building artwork (excluding night-light overlays).
        /// </summary>
        public bool TryGetCompletedVisualBounds(out Bounds worldBounds)
        {
            worldBounds = default;
            if (completedArt == null)
                return false;

            bool hasAny = false;
            var renderers = completedArt.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var sr = renderers[i];
                if (sr == null || sr.sprite == null)
                    continue;
                if (sr.gameObject.name.StartsWith("Luz", StringComparison.OrdinalIgnoreCase))
                    continue;

                Bounds local = sr.sprite.bounds;
                Matrix4x4 matrix = sr.transform.localToWorldMatrix;
                Vector3 c = local.center;
                Vector3 e = local.extents;

                EncapsulateTransformedCorner(ref worldBounds, ref hasAny, matrix.MultiplyPoint3x4(c + new Vector3(-e.x, -e.y, 0f)));
                EncapsulateTransformedCorner(ref worldBounds, ref hasAny, matrix.MultiplyPoint3x4(c + new Vector3(e.x, -e.y, 0f)));
                EncapsulateTransformedCorner(ref worldBounds, ref hasAny, matrix.MultiplyPoint3x4(c + new Vector3(-e.x, e.y, 0f)));
                EncapsulateTransformedCorner(ref worldBounds, ref hasAny, matrix.MultiplyPoint3x4(c + new Vector3(e.x, e.y, 0f)));
            }

            return hasAny;
        }

        static void EncapsulateTransformedCorner(ref Bounds bounds, ref bool hasAny, Vector3 point)
        {
            if (!hasAny)
            {
                bounds = new Bounds(point, Vector3.zero);
                hasAny = true;
            }
            else
            {
                bounds.Encapsulate(point);
            }
        }

        void ApplySignHitboxLayout(bool coverCompletedBuilding)
        {
            CacheDefaultSignLayout();
            if (button == null)
                return;
            var signRect = button.transform as RectTransform;
            if (signRect == null)
                return;

            if (!coverCompletedBuilding)
            {
                if (hasDefaultSignLayout)
                {
                    signRect.anchoredPosition = defaultSignAnchoredPosition;
                    signRect.sizeDelta = defaultSignSizeDelta;
                }
                if (labelBackground != null)
                    labelBackground.preserveAspect = defaultSignPreserveAspect;
                return;
            }

            if (signRect.parent == null || !TryGetCompletedVisualBounds(out Bounds worldBounds))
                return;

            Transform parent = signRect.parent;
            Vector3 localMin = parent.InverseTransformPoint(new Vector3(worldBounds.min.x, worldBounds.min.y, parent.position.z));
            Vector3 localMax = parent.InverseTransformPoint(new Vector3(worldBounds.max.x, worldBounds.max.y, parent.position.z));
            Vector2 center = new Vector2((localMin.x + localMax.x) * 0.5f, (localMin.y + localMax.y) * 0.5f);
            Vector2 size = new Vector2(Mathf.Abs(localMax.x - localMin.x), Mathf.Abs(localMax.y - localMin.y));

            if (size.x > 0.01f && size.y > 0.01f)
            {
                signRect.anchoredPosition = center;
                signRect.sizeDelta = size;
            }

            if (labelBackground != null)
                labelBackground.preserveAspect = false;
        }

        void Click() => selected?.Invoke(this);

        public void Refresh(bool busy)
        {
            bool built = Built;
            completedArt.SetActive(built);
            if (plotArt != null)
                plotArt.SetActive(!built);

            bool unlocked = !IsCastle && session.IsUnlocked(Index);
            bool showVisualMarker = !IsCastle && !built;
            bool keepInvisibleHitbox = !IsCastle && built && definition.opensObservatory;

            if (button != null)
                button.gameObject.SetActive(showVisualMarker || keepInvisibleHitbox);

            ApplySignHitboxLayout(keepInvisibleHitbox);

            // Never display text labels on world-space construction markers.
            if (label != null)
            {
                label.text = "";
                label.gameObject.SetActive(false);
            }

            if (plotIcon != null)
            {
                if (showVisualMarker && artCatalog != null)
                {
                    artCatalog.TryGet(definition, out var icon, out var silhouette);
                    plotIcon.sprite = silhouette != null ? silhouette : icon;
                    plotIcon.color = Color.black;
                    plotIcon.preserveAspect = true;
                    plotIcon.enabled = plotIcon.sprite != null;
                    plotIcon.gameObject.SetActive(true);
                }
                else
                {
                    plotIcon.enabled = false;
                    plotIcon.gameObject.SetActive(false);
                }
            }

            if (padlockBadge != null)
                padlockBadge.gameObject.SetActive(showVisualMarker && !unlocked);

            if (labelBackground != null)
            {
                if (showVisualMarker)
                {
                    if (markerPlateSprite != null)
                        labelBackground.sprite = markerPlateSprite;
                    labelBackground.enabled = true;
                }
                else if (keepInvisibleHitbox)
                {
                    // Completed Observatory remains clickable on the building itself with zero visible marker/plate/label.
                    labelBackground.sprite = null;
                    labelBackground.color = new Color(1f, 1f, 1f, 0f);
                    labelBackground.enabled = true;
                }
                else
                {
                    labelBackground.enabled = false;
                }
            }

            // Both available and locked unfinished plots are selectable (locked plots open the dependency dialog without confirmation).
            bool allowed = (showVisualMarker || keepInvisibleHitbox) && !busy && (built ? definition.opensObservatory : !session.Paused);
            if (button != null)
                button.interactable = allowed;

            if (showVisualMarker)
                ApplySignColor(isSelected, unlocked, built);
        }

        public void SetSelected(bool selected)
        {
            isSelected = selected;
            bool built = session != null && kingdom != null && Built;
            if (built || IsCastle)
                return;
            bool unlocked = session != null && kingdom != null && session.IsUnlocked(Index);
            ApplySignColor(isSelected, unlocked, false);
        }

        void ApplySignColor(bool selected, bool unlocked, bool built)
        {
            if (labelBackground == null || built)
                return;
            if (selected)
                labelBackground.color = new Color32(255, 244, 198, 255);
            else if (!unlocked)
                labelBackground.color = new Color32(210, 204, 192, 232);
            else
                labelBackground.color = new Color32(255, 255, 255, 240);
        }
    }
}
