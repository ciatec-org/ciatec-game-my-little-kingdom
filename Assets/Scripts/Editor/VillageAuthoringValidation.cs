using System.Collections.Generic;
using System.Linq;
using MeuPequenoReino.Gallery;
using UnityEditor;
using UnityEngine;

internal static class VillageAuthoringValidation
{
    public static int Validate(VillageAuthoringLayout layout, bool notify)
    {
        int errors = 0, warnings = 0;
        var items = layout.Placements();
        var ids = new HashSet<string>();
        void Error(string message, Object context)
        {
            errors++;
            if (notify) Debug.LogError(message, context);
        }
        void Warning(string message, Object context)
        {
            warnings++;
            if (notify) Debug.LogWarning(message, context);
        }

        foreach (var item in items)
        {
            if (string.IsNullOrWhiteSpace(item.StableId) || !ids.Add(item.StableId))
                Error($"{item.name}: identificador vazio ou duplicado.", item);
            if (item.Kind == VillagePlacement.Category.MandatoryLot &&
                (item.InitialArt == null || item.CompletedArt == null || item.Scope != VillageEditScope.Shared))
                Error($"{item.name}: o lote precisa de reserva e construção no mesmo ponto de ancoragem.", item);
            if (item.Kind == VillagePlacement.Category.Bridge && !item.Deck(layout).Any())
                Warning($"{item.name}: defina as células relativas do tabuleiro no Inspector.", item);
        }

        foreach (bool complete in new[] { false, true })
        {
            string stage = complete ? "Concluída" : "Inicial";
            var solids = items.Where(item => item.Solid && item.InStage(complete)).ToArray();
            var occupied = new Dictionary<Vector2Int, VillagePlacement>();
            var nav = layout.Navigation(complete);
            foreach (var item in solids)
            {
                var footprint = item.Footprint(layout, complete);
                if (footprint.width < 1 || footprint.height < 1)
                    Error($"{stage} · {item.name}: área sem dimensões válidas.", item);
                if (Quaternion.Angle(item.transform.rotation, Quaternion.identity) > .01f ||
                    item.transform.localScale.x <= 0 || item.transform.localScale.y <= 0)
                    Error($"{stage} · {item.name}: use a orientação do prefab para lotes e construções.", item);
                foreach (var cell in footprint.allPositionsWithin)
                {
                    if (!occupied.TryAdd(cell, item))
                        Error($"{stage} · {item.name}: sobrepõe {occupied[cell].name} em {cell}.", item);
                    if (!layout.IsGround(cell))
                        Error($"{stage} · {item.name}: célula {cell} sem terra seca.", item);
                    var owner = layout.RoadOwner(cell, complete);
                    if (owner != null && owner.Map.GetTile(VillageAuthoringLayout.TileCell(cell)) is VillageRoadTile road &&
                        (road.Manual || road.Face(complete) < 0))
                        Error($"{stage} · {item.name}: via pintada sobre a ocupação em {cell}.", item);
                }
            }

            foreach (var item in solids.Where(item => item.HasEntrance))
            {
                var door = item.Entrance(layout, complete);
                if (!VillagePlacementRules.Entrance(item.Footprint(layout, complete), door, out var approach))
                {
                    Error($"{stage} · {item.name}: entrada fora da borda do lote.", item);
                    continue;
                }
                if (occupied.ContainsKey(door) || occupied.ContainsKey(approach) ||
                    !layout.IsGround(door) || !layout.IsGround(approach))
                    Error($"{stage} · {item.name}: entrada bloqueada em {door} → {approach}.", item);
                if (!nav.ContainsKey(door) && !nav.ContainsKey(approach) && !layout.IsPlaza(door))
                    Warning($"{stage} · {item.name}: entrada sem acesso direto a via ou praça.", item);
            }

            var routes = new VillagePatrolNavigation(layout, complete);
            foreach (var patrol in layout.GetComponent<VillagePrototype>().Patrols)
            {
                if (patrol.actor == null)
                {
                    Warning($"{stage}: remova a entrada de patrulha cuja instância foi excluída.", layout);
                    continue;
                }
                if (patrol.actor.IsChildOf(complete ? layout.Initial.transform : layout.Completed.transform)) continue;
                var origin = patrol.route is { Length: > 0 } ? patrol.route[0] : patrol.actor.position;
                if (routes.IsValid(patrol.route, patrol.animal)) continue;
                if (routes.Rebuild(origin, patrol.animal) == null)
                    Warning($"{stage} · {patrol.actor.name}: sem rota transitável. Revise o ponto de partida.", patrol.actor);
            }
            var ecosystem = layout.GetComponent<VillageAnimalEcosystem>();
            if (ecosystem != null && ecosystem.HabitatZones != null)
            {
                var grid = new VillageAnimalHabitatGrid(layout, complete);
                foreach (var zone in ecosystem.HabitatZones)
                {
                    if (zone == null || !zone.enabled) continue;
                    if (zone.species == null)
                    {
                        Error($"{stage} · Zona animal '{zone.zoneName}': perfil de espécie ausente.", ecosystem);
                        continue;
                    }
                    if (zone.insideVillageOnly && !zone.species.CanInhabitVillageInterior)
                        Error($"{stage} · Zona '{zone.zoneName}' ({zone.species.displayName}): espécie restrita ao exterior configurada como interna.", ecosystem);

                    bool reqIn = zone.insideVillageOnly && zone.species.CanInhabitVillageInterior;
                    bool reqOut = zone.outsideVillageOnly || !zone.species.CanInhabitVillageInterior;
                    var valid = grid.CollectValidCells(zone.species, zone.anchorCell, zone.radiusCells, reqIn, reqOut);
                    int desired = complete ? zone.completedCount : zone.initialCount;
                    if (desired > 0 && valid.Count == 0)
                        Warning($"{stage} · Zona animal '{zone.zoneName}' ({zone.species.displayName}): nenhuma célula válida encontrada.", ecosystem);
                }
            }
        }

        if (notify) Debug.Log($"Editor da Vila · validação: {errors} erros e {warnings} avisos.", layout);
        return errors;
    }

    public static void CheckOcclusion(VillageAuthoringLayout layout)
    {
        var complete = layout.PreviewCompleted;
        var solids = layout.Placements().Where(item => item.Solid && item.InStage(complete))
            .Select(item => item.CompletedArt != null && complete ?
                item.CompletedArt.GetComponentsInChildren<UnityEngine.Rendering.SortingGroup>().FirstOrDefault()?.gameObject :
                item.GetComponentsInChildren<UnityEngine.Rendering.SortingGroup>().FirstOrDefault()?.gameObject)
            .Where(model => model != null).ToArray();
        foreach (var model in solids)
            try
            {
                VillagePlacementAudit.Check(new[] { model }, layout.Scenery, layout.IsWater,
                    complete ? "Concluída" : "Inicial");
            }
            catch (System.Exception error)
            {
                Debug.LogWarning($"Oclusão visual · {model.name}: {error.Message}", model);
            }
    }
}
