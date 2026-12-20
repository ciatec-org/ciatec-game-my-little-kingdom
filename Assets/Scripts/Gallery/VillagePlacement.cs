using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace MeuPequenoReino.Gallery
{
    [DisallowMultipleComponent]
    public sealed class VillagePlacement : MonoBehaviour
    {
        public enum Category { Building, MandatoryLot, Bridge, Infrastructure, Decor, Spawn }

        [Serializable]
        private struct DepthAnchor
        {
            public SortingGroup group;
            public int relativeOrder;
        }

        [SerializeField] private string stableId;
        [SerializeField] private Category category;
        [SerializeField] private VillageEditScope scope;
        [SerializeField] private RectInt footprint = new(0, 0, 1, 1);
        [SerializeField] private Vector3 snapOffset;
        [SerializeField, HideInInspector] private bool independentPositions;
        [SerializeField, HideInInspector] private Vector3 initialPosition;
        [SerializeField, HideInInspector] private Vector3 completedPosition;
        [SerializeField] private bool hasEntrance;
        [SerializeField] private Vector2Int entrance;
        [Tooltip("Optional local visual foot contact points from the bottom of an elevated entrance to the doorway.")]
        [SerializeField] private Vector3[] elevatedEntrancePath = Array.Empty<Vector3>();
        [SerializeField] private Vector2Int[] deck = Array.Empty<Vector2Int>();
        [SerializeField] private GameObject initial;
        [SerializeField] private GameObject completed;
        [SerializeField] private DepthAnchor[] depth = Array.Empty<DepthAnchor>();

        public string StableId => stableId;
        public Category Kind => category;
        public VillageEditScope Scope => scope;
        public bool HasEntrance => hasEntrance;
        public int ElevatedEntrancePointCount => elevatedEntrancePath?.Length ?? 0;
        public Vector3 ElevatedEntrancePoint(int index) => transform.TransformPoint(elevatedEntrancePath[index]);

        public int EntranceForegroundOrder
        {
            get
            {
                int order = VillagePrototype.GroundOrder(transform.position.y);
                foreach (var item in depth)
                    if (item.group != null) order = Mathf.Max(order, item.group.sortingOrder);
                return order + 1;
            }
        }
        public Vector3 SnapOffset => snapOffset;
        public bool Solid => category is Category.Building or Category.MandatoryLot;
        public GameObject InitialArt => initial;
        public GameObject CompletedArt => completed;
        public bool InStage(bool complete) => VillageAuthoringLayout.InStage(scope, complete);

        public bool IndependentPositions => independentPositions;
        public bool CanSeparatePositions => scope == VillageEditScope.Shared && category == Category.Building &&
            initial == null && completed == null;

        public Vector3 PositionInStage(bool complete)
        {
            if (!independentPositions) return transform.position;
            var position = complete ? completedPosition : initialPosition;
            return transform.parent != null ? transform.parent.TransformPoint(position) : position;
        }

        public void SeparatePositions()
        {
            if (!CanSeparatePositions || independentPositions) return;
            initialPosition = completedPosition = transform.localPosition;
            independentPositions = true;
        }

        public void SavePosition(bool complete)
        {
            if (!independentPositions) return;
            if (complete) completedPosition = transform.localPosition;
            else initialPosition = transform.localPosition;
        }

        public RectInt Footprint(VillageAuthoringLayout layout) => Footprint(layout, layout.PreviewCompleted);

        public RectInt Footprint(VillageAuthoringLayout layout, bool complete) =>
            new(layout.CellAt(PositionInStage(complete) - snapOffset) + footprint.position, footprint.size);

        public Vector2Int Entrance(VillageAuthoringLayout layout) => Entrance(layout, layout.PreviewCompleted);

        public Vector2Int Entrance(VillageAuthoringLayout layout, bool complete) =>
            layout.CellAt(PositionInStage(complete) - snapOffset) + entrance;

        public System.Collections.Generic.IEnumerable<Vector2Int> Deck(VillageAuthoringLayout layout)
        {
            var origin = layout.CellAt(transform.position - snapOffset);
            foreach (var cell in deck)
                yield return origin + cell;
        }

        public void ShowStage(bool complete)
        {
            if (independentPositions)
                transform.localPosition = complete ? completedPosition : initialPosition;
            if (initial != null) initial.SetActive(!complete);
            if (completed != null) completed.SetActive(complete);
        }

        public void RefreshSorting()
        {
            int anchorOrder = VillagePrototype.GroundOrder(transform.position.y);
            foreach (var item in depth)
                if (item.group != null)
                    item.group.sortingOrder = anchorOrder + item.relativeOrder;
        }
    }
}
