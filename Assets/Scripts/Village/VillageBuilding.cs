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
        GameSession session;
        KingdomDefinition kingdom;
        Action<VillageBuilding> selected;
        [SerializeField] string lotId;
        bool bound;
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

            Vector3 anchor = placement.PositionInStage(false);
            if (placement.HasEntrance)
                anchor = layout.Point(placement.Entrance(layout, false));
            if (isBridge)
            {
                var roads = layout.Navigation(false);
                var deck = placement.Deck(layout).ToArray();
                var bank = deck.SelectMany(cell => VillageAuthoringLayout.Steps.Select(step => cell + step))
                    .Where(cell => !deck.Contains(cell) && roads.ContainsKey(cell) && layout.IsGround(cell))
                    .OrderBy(cell => ((Vector2)cell - layout.Town.center).sqrMagnitude)
                    .Select(cell => (Vector2Int?)cell)
                    .FirstOrDefault();
                if (bank.HasValue)
                    anchor = layout.Point(bank.Value);
            }
            transform.position = anchor;
            foreach (var canvas in GetComponentsInChildren<Canvas>(true))
                canvas.worldCamera = camera;
        }

        public void Initialize(GameSession gameSession, KingdomDefinition kingdomDefinition, Action<VillageBuilding> onSelected)
        {
            session = gameSession;
            kingdom = kingdomDefinition;
            selected = onSelected;
            if (!bound && button != null)
            {
                button.onClick.AddListener(Click);
                bound = true;
            }
        }

        void Click() => selected?.Invoke(this);

        public void Refresh(bool busy)
        {
            bool built = Built;
            completedArt.SetActive(built);
            if (plotArt != null)
                plotArt.SetActive(!built);
            string status = IsCastle ? "PRONTO" : !session.IsUnlocked(Index) ? "CONSTRUA A " + definition.prerequisite.displayName.ToUpperInvariant() : built ? (definition.opensObservatory ? "ABRIR" : "PRONTO") : session.CurrentBuilding == Index ? $"EM ANDAMENTO {session.Pieces(Index)}/{definition.requiredPieces}" : "DISPONÍVEL";
            label.text = (IsCastle ? "CASTELO" : definition.displayName) + "\n" + status;
            bool allowed = !IsCastle && !busy && session.IsUnlocked(Index) && (built ? definition.opensObservatory : !session.Paused);
            if (button != null)
                button.interactable = allowed;
        }

        public void SetSelected(bool selected)
        {
            labelBackground.color = selected ? new Color32(75, 99, 144, 255) : new Color32(39, 54, 50, 232);
        }
    }
}
