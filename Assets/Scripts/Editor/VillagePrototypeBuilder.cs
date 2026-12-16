using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MeuPequenoReino.Gallery;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class VillagePrototypeBuilder
{
    private const string Art = "Assets/Art/Converted/ExperimentalVillage/";
    public const string ScenePath = "Assets/Scenes/ExperimentalVillageG3.unity";
    private const string Prefabs = "Gallery/Prefabs/";
    private const int VillageSize = 28;
    private const int MinU = -14, MaxU = MinU + VillageSize, MinV = -12, MaxV = MinV + VillageSize;
    private static readonly RectInt CastleSquare = new(-7,-9,7,7);
    private static readonly RectInt ParkGarden = new(3,6,5,5);
    private static readonly Vector2Int CastleFountain = new(-4,-6), ParkFountain = new(5,8);
    private static readonly Rect Framing = Rect.MinMaxRect(-28, -23.5f, 23, 19);
    private static readonly (int min, int max)[] SouthernWater =
    {
        (-9,-7),(-9,-7),(-10,-8),(-10,-8),(-11,-9),(-12,-10),(-12,-10),(-13,-11),
        (-13,-11),(-14,-12),(-23,-13),(-25,-13),(-26,-11),(-27,-10),(-28,-10),(-29,-9),
        (-30,-9),(-29,-9),(-28,-8),(-27,-8),(-26,-8),(-25,-8),(-24,-9),(-23,-9),
        (-22,-9),(-21,-10),(-20,-10),(-19,-11),(-18,-12),(-17,-13),(-16,-14),(-15,-15)
    };

    private static readonly Vector2Int[] Steps =
        { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down };

    private sealed class Lot
    {
        public readonly string Name, Prefab;
        public readonly RectInt Cells;
        public readonly Vector2Int Door;

        public Lot(string name, string prefab, int u, int v, int width, int height, int doorU, int doorV)
        {
            Name = name;
            Prefab = prefab;
            Cells = new RectInt(u, v, width, height);
            Door = new Vector2Int(doorU, doorV);
        }

        public Vector3 Position => At(Cells.x + (Cells.width - 1) * .5f, Cells.y + (Cells.height - 1) * .5f);
    }

    private readonly Lot[] landmarks =
    {
        new("Castelo", "CastleLandmark", -7,-1,7,7, -4,-2),
        new("Mercado", "Market", 3,-5,3,3, 4,-6),
        new("Museu", "Museum", -13,-10,4,3, -13,-11),
        new("Laboratório", "Laboratory", -13,0,3,2, -13,-1),
        new("Ferraria", "Forge", 10,-10,3,3, 9,-9),
        new("Observatório", "Observatory", -13,-5,3,2, -10,-4),
        new("Parque", "AmusementPark", 8,8,6,4, 10,7),
        new("Moinho", "Mill", -7,-25,3,3, -7,-26),
        new("Fazenda", "Farm", 1,-32,6,5, 0,-30)
    };

    private readonly Lot[] homes =
    {
        new("Casa do Castelo", "House", 1,5,2,2, 1,4),
        new("Chalé rústico", "Rustica", 1,8,2,2, 0,8),
        new("Chalé de jardim", "Jardim", 1,12,2,2, 0,12),
        new("Casa de pedra", "Pedra", -4,11,2,2, -2,11),
        new("Solar", "Solar", 5,0,3,2, 7,-1)
    };

    private static readonly RectInt[] Expansion =
    {
        new(-13,8,4,4), new(-8,10,4,4), new(4,12,4,3), new(9,12,4,3)
    };

    private readonly HashSet<Vector2Int> primary = new();
    private readonly HashSet<Vector2Int> secondary = new();
    private readonly HashSet<Vector2Int> pavedSills = new();
    private readonly HashSet<Vector2Int> residentialSills = new();
    private readonly Dictionary<(Vector2Int Cell, Vector2Int Neighbor), int> roadLinks = new();
    private const int MainLinks = 1, SideLinks = 2, SharedSillLinks = 4, ResidentialSillLinks = 8;
    private readonly HashSet<Vector2Int> plaza = new();
    private readonly HashSet<Vector2Int> occupied = new();
    private readonly HashSet<Vector2Int> entrances = new();
    private readonly HashSet<Vector2Int> groundContacts = new();
    private readonly List<GameObject> structures = new();
    private readonly List<SpriteRenderer> masks = new();
    private readonly List<SpriteRenderer> pools = new();
    private readonly List<VillagePrototype.Patrol> patrols = new();
    private Transform root, scenery, initial, complete;
    private Grid grid;
    private Camera eye;
    private GalleryMotion motion;

    [MenuItem("Meu Pequeno Reino/Experimental/G4/Gerar vila")]
    public static void Build()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        new VillagePrototypeBuilder().BuildScene();
    }

    // Only the explicit migration needs procedural metadata omitted by the saved G4 scene.
    internal static IEnumerable<(string Name, string Prefab, RectInt Cells, Vector2Int Door, bool Mandatory)> AuthoringLots()
    {
        var builder = new VillagePrototypeBuilder();
        foreach (var lot in builder.landmarks)
            yield return (lot.Name, lot.Prefab, lot.Cells, lot.Door, lot.Prefab != "CastleLandmark");
        foreach (var home in builder.homes)
            yield return (home.Name, home.Prefab, home.Cells, home.Door, false);
    }

    internal static Vector2Int[] AuthoringBridgeDeck()
    {
        var builder = new VillagePrototypeBuilder();
        builder.BuildNetwork();
        return builder.primary.Where(p => Water(p) || p == new Vector2Int(-4, -19)).ToArray();
    }

    private void BuildScene()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        root = Node(null, "G4 | Protótipo espacial da vila", Vector3.zero);
        scenery = Node(root, "Terreno e cenário compartilhado", Vector3.zero);
        initial = Node(scenery, "Vila inicial", Vector3.zero);
        complete = Node(scenery, "Vila concluída", Vector3.zero);
        eye = Node(root, "Câmera G4", new Vector3(-5,3,-50)).gameObject.AddComponent<Camera>();
        eye.tag = "MainCamera";
        eye.orthographic = true;
        eye.orthographicSize = 13;
        eye.nearClipPlane = .1f;
        eye.farClipPlane = 110;
        eye.clearFlags = CameraClearFlags.SolidColor;
        eye.backgroundColor = new Color32(51,69,66,255);
        eye.allowHDR = false;
        eye.allowMSAA = false;

        BuildNetwork();
        CheckLandUse();
        Terrain();
        UseGalleryMotion();
        Buildings();
        Boundaries(initial, false);
        Boundaries(complete, true);
        Landscaping();
        complete.gameObject.SetActive(false);
        VillagePlacementAudit.Check(structures.Where(b=>b.activeInHierarchy).ToArray(), scenery, Water, "inicial");
        initial.gameObject.SetActive(false);
        complete.gameObject.SetActive(true);
        VillagePlacementAudit.Check(structures, scenery, Water, "concluída");
        initial.gameObject.SetActive(true);
        Population();

        var guide = Guide();
        var ui = Interface(out Text caption);
        var controls = root.gameObject.AddComponent<VillagePrototype>();
        var data = new SerializedObject(controls);
        Link(data, "viewCamera", eye);
        Link(data, "initial", initial.gameObject);
        Link(data, "completed", complete.gameObject);
        Link(data, "gridOverlay", guide.gameObject);
        Link(data, "caption", caption);
        Link(data, "overlay", ui);
        data.FindProperty("cameraBounds").rectValue = Framing;
        data.FindProperty("overviewCenter").vector2Value = new Vector2(-2.5f,-4.3f);
        data.FindProperty("overviewSize").floatValue = 15.5f;
        SavePatrols(data);
        data.ApplyModifiedPropertiesWithoutUndo();
        BindLighting();
        complete.gameObject.SetActive(false);
        guide.gameObject.SetActive(false);
        Selection.activeObject = root.gameObject;
        Require(EditorSceneManager.SaveScene(scene, ScenePath), "Não foi possível gravar a cena G4.");
        Debug.Log($"G4 BUILT: vias={primary.Count}/{secondary.Count}; praça={plaza.Count}; " +
            $"casas={homes.Length}; atores={patrols.Count}; máscaras={masks.Count}; luzes de piso={pools.Count}.");
    }

    private static Vector3 At(float u, float v) => new((u + v) * .5f, (v - u) * .25f, 0f);
    private static Vector3 At(Vector2Int p) => At(p.x,p.y);
    private static Vector3Int Tile(Vector2Int p) => new(p.y,-p.x,0);
    private static bool InTown(Vector2Int p) => p.x >= MinU && p.x < MaxU && p.y >= MinV && p.y < MaxV;

    private static bool Water(Vector2Int p)
    {
        if (p.x >= 13)
        {
            int i = p.x - 13;
            return i < SouthernWater.Length && p.y >= SouthernWater[i].min - 9 && p.y <= SouthernWater[i].max - 9;
        }
        int bend = p.x < -10 ? -1 : p.x > 9 ? 1 : 0;
        return p.y >= -18 + bend && p.y <= -15 + bend;
    }

    private void Line(HashSet<Vector2Int> network, int x0, int y0, int x1, int y1)
    {
        Require(x0 == x1 || y0 == y1, "Via fora dos eixos.");
        var cell = new Vector2Int(x0,y0);
        var end = new Vector2Int(x1,y1);
        var step = new Vector2Int(Math.Sign(x1-x0),Math.Sign(y1-y0));
        int links = network == primary ? MainLinks : network == secondary ? SideLinks :
            network == pavedSills ? SharedSillLinks : ResidentialSillLinks;
        network.Add(cell);
        while (cell != end)
        {
            var next = cell+step;
            roadLinks[(cell,next)] = roadLinks.GetValueOrDefault((cell,next)) | links;
            roadLinks[(next,cell)] = roadLinks.GetValueOrDefault((next,cell)) | links;
            network.Add(next);
            cell = next;
        }
    }

    private void BuildNetwork()
    {
        // Lay out the two axes and the civic square before adding district streets.
        Line(primary,-4,-19,-4,-9); // Bridge to civic square.
        Line(primary,-9,-9,8,-9);   // Civic and commercial frontage.
        Line(primary,8,-9,8,4);
        Line(primary,1,4,16,4);    // Residential and park frontage to the east gate.
        Ring(primary,CastleSquare);
        Line(primary,-4,-3,-4,-2); // Staircase axis continues across the square.

        // Academic district. Each spur terminates at a doorway on the western street.
        Line(primary,-9,-11,-9,-2);
        Line(primary,-13,-11,-9,-11);
        Line(primary,-13,-2,-9,-2);
        Line(primary,-13,-2,-13,-1);
        Line(primary,-10,-4,-9,-4);

        // East district, commercial entrances and the park frontage.
        Line(primary,4,-9,4,-6);
        Line(primary,8,-9,9,-9);
        Line(secondary,0,4,0,12);
        Line(secondary,0,4,1,4);
        Line(primary,10,4,10,7);
        Line(secondary,-2,8,-2,11);
        Line(secondary,-2,8,0,8);
        Line(secondary,7,-1,8,-1);

        // The bridge covers the change of axis between its actual ramp contacts.
        Line(primary,-4,-19,-3,-19);
        Line(primary,-3,-30,-3,-19);
        Line(primary,-7,-27,-3,-27);
        Line(primary,-7,-27,-7,-26);
        Line(primary,-3,-30,0,-30);

        Ring(secondary,ParkGarden);
        Line(secondary,6,4,6,6);
        secondary.ExceptWith(primary);
        plaza.UnionWith(CastleSquare.allPositionsWithin.CastPositions());
        plaza.UnionWith(ParkGarden.allPositionsWithin.CastPositions());

        // Extend the same paving to visible sills that lie inside a nominal lot footprint.
        Line(pavedSills,-13,-11,-13,-10); // Museum.
        Line(pavedSills,-13,-1,-13,0); // Laboratory.
        Line(pavedSills,-12,-4,-10,-4); // Observatory.
        Line(pavedSills,4,-6,4,-4); // Market forecourt.
        Line(pavedSills,-7,-26,-7,-25); // Mill.
        Line(pavedSills,1,4,1,5); // Initial house.
        Line(residentialSills,0,8,1,8);
        Line(residentialSills,0,12,1,12);
        Line(residentialSills,-3,11,-2,11);
        Line(residentialSills,7,-1,7,0);
    }

    private void Ring(HashSet<Vector2Int> road, RectInt square)
    {
        int u0 = square.xMin, u1 = square.xMax-1, v0 = square.yMin, v1 = square.yMax-1;
        Line(road,u0,v0,u1,v0);
        Line(road,u0,v1,u1,v1);
        Line(road,u0,v0,u0,v1);
        Line(road,u1,v0,u1,v1);
    }

    private static Vector3 RoadPoint(Vector2Int p) => At(p.x+(p.y<=-19 ? .25f : .5f),p.y+.5f);

    private void CheckLandUse()
    {
        var road = new HashSet<Vector2Int>(primary);
        road.UnionWith(secondary);
        var wet = road.Where(Water).ToArray();
        Require(wet.Length == 4 && wet.All(p => p.x == -4 && p.y >= -18 && p.y <= -15),
            "Uma via cruza água fora do tabuleiro da ponte.");
        Require(Enumerable.Range(-19,11).All(v => primary.Contains(new Vector2Int(-4,v))) &&
            Enumerable.Range(8,9).All(u => primary.Contains(new Vector2Int(u,4))),
            "Uma avenida perdeu o eixo do portão.");
        foreach (var lot in landmarks.Concat(homes))
            foreach (var cell in lot.Cells.allPositionsWithin)
                Require(occupied.Add(cell) && !Water(cell) && !road.Contains(cell) && !plaza.Contains(cell),
                    $"Sobreposição no lote {lot.Name} em {cell}");
        foreach (var lot in landmarks.Concat(homes))
        {
            Require(VillagePlacementRules.Entrance(lot.Cells, lot.Door, out var approach),
                $"Entrada não adjacente ao lote: {lot.Name}");
            Require(!occupied.Contains(lot.Door) && !occupied.Contains(approach) && !Water(lot.Door) && !Water(approach),
                $"Entrada obstruída: {lot.Name} {lot.Door} → {approach}");
            Require(road.Contains(lot.Door) || plaza.Contains(lot.Door) || road.Contains(approach), $"Acesso sem via: {lot.Name}");
            entrances.Add(lot.Door);
            entrances.Add(approach);
        }
        foreach (var area in Expansion)
        foreach (var cell in area.allPositionsWithin)
            Require(InTown(cell) && !occupied.Contains(cell) && !road.Contains(cell) && !plaza.Contains(cell) && !entrances.Contains(cell), $"Expansão ocupada: {cell}");

        foreach (var fountain in new[] { CastleFountain, ParkFountain })
        {
            var clearance = new RectInt(fountain-Vector2Int.one, new Vector2Int(3,3));
            Require(clearance.allPositionsWithin.CastPositions().All(p => plaza.Contains(p) &&
                !road.Contains(p) && !occupied.Contains(p) && !Water(p)), $"Praça sem área livre em {fountain}.");
        }

        CheckConnected(primary,MainLinks);
        CheckConnected(road,MainLinks | SideLinks);
    }

    private bool RoadConnection(Vector2Int from, Vector2Int to, int links) =>
        (roadLinks.GetValueOrDefault((from,to)) & links) != 0;

    private void CheckConnected(HashSet<Vector2Int> road, int links)
    {
        var seen = new HashSet<Vector2Int>();
        var queue = new Queue<Vector2Int>();
        queue.Enqueue(road.First());
        seen.Add(queue.Peek());
        while (queue.Count > 0)
        {
            var point = queue.Dequeue();
            foreach (var step in Steps)
                if (RoadConnection(point,point+step,links) && seen.Add(point+step))
                    queue.Enqueue(point + step);
        }
        Require(seen.SetEquals(road), "Vias desconectadas ou acesso à ponte interrompido.");
    }

    private void Terrain()
    {
        grid = Node(scenery, "Grade isométrica compartilhada", Vector3.zero).gameObject.AddComponent<Grid>();
        grid.cellLayout = GridLayout.CellLayout.Isometric;
        grid.cellSize = new Vector3(1,.5f,1);
        Require(grid.CellToLocal(Tile(Vector2Int.right)) == At(1,0) &&
            grid.CellToLocal(Tile(Vector2Int.up)) == At(0,1), "A projeção não segue 2:1.");

        var soil = Layer(grid.transform,"Campo · grama e água",-3300);
        var shore = Layer(grid.transform,"Margens em ambas as orlas",-3250);
        var greens = new[]{"GramaBase","GramaTrevo","GramaPalha","GramaAcostamento"};
        var blues = new[]{"AguaBase","AguaCorrente","AguaOndulacao"};
        foreach (var p in TerrainCells(1.5f))
        {
            bool water = Water(p);
            int mix = Hash(p.x,p.y) % 12;
            soil.SetTile(Tile(p), Ground(water ? blues[mix % 3] : greens[mix < 7 ? 0 : 1+(mix % 3)]));
            int bank = Bits(p, x => Water(x) != water);
            if (bank != 0)
                shore.SetTile(Tile(p), Ground((water ? "RasoMargem_" : "Margem_")+bank.ToString("00")));
        }
        var reservations = Layer(CopyGrid(initial,"Reservas de construção"),"Solo dos lotes vazios",-3160);
        foreach (var lot in landmarks.Skip(1))
            foreach (var cell in lot.Cells.allPositionsWithin)
            {
                int edge = Bits(cell, n => !lot.Cells.Contains(n));
                reservations.SetTile(Tile(cell),Ground(edge==0 ? "TerraCompactada" : $"GramaTerra_{edge:00}"));
            }

        DrawRoads(CopyGrid(initial,"Vias e praças da vila inicial"),primary,false);
        var network = new HashSet<Vector2Int>(primary);
        network.UnionWith(secondary);
        DrawRoads(CopyGrid(complete,"Vias e praças da vila concluída"),network,true);
    }

    private static IEnumerable<Vector2Int> TerrainCells(float padding)
    {
        var area = Rect.MinMaxRect(Framing.xMin-padding, Framing.yMin-padding, Framing.xMax+padding, Framing.yMax+padding);
        int minU = Mathf.FloorToInt(area.xMin-2*area.yMax), maxU = Mathf.CeilToInt(area.xMax-2*area.yMin);
        int minV = Mathf.FloorToInt(area.xMin+2*area.yMin), maxV = Mathf.CeilToInt(area.xMax+2*area.yMax);
        for (int u=minU;u<=maxU;u++)
        for (int v=minV;v<=maxV;v++)
            if (area.Contains(At(u,v))) yield return new Vector2Int(u,v);
    }

    private Transform CopyGrid(Transform parent, string name)
    {
        var one = Node(parent,name,Vector3.zero).gameObject.AddComponent<Grid>();
        one.cellLayout = grid.cellLayout;
        one.cellSize = grid.cellSize;
        return one.transform;
    }

    private void DrawRoads(Transform parent, HashSet<Vector2Int> road, bool completed)
    {
        var main = Layer(parent,"Calçamento da vila",-3050);
        main.transform.localPosition = At(.5f,.5f);
        var rural = Layer(parent,"Calçamento rural",-3050);
        rural.transform.localPosition = At(.25f,.5f);
        var painted = new HashSet<Vector2Int>(road);
        painted.UnionWith(pavedSills);
        int links = MainLinks | SharedSillLinks;
        if (completed)
        {
            painted.UnionWith(residentialSills);
            links |= SideLinks | ResidentialSillLinks;
        }
        CheckConnected(painted,links);
        foreach (var p in painted)
            if (!Water(p) && p != new Vector2Int(-4,-19))
            {
                // Ramp-to-ramp connectors run under the bridge sprite; the visible faces keep one width.
                var layer = p.y<=-19 ? rural : main;
                int mask=Bits(p, n => RoadConnection(p,n,links));
                layer.SetTile(Tile(p),Asset<Tile>($"Infrastructure/Tiles/CaminhoPedra/{mask:00}.asset"));
            }
    }

    private static int Bits(Vector2Int center, Func<Vector2Int,bool> has)
    {
        int mask=0;
        for (int i=0;i<Steps.Length;i++)
            if (has(center+Steps[i])) mask |= 1<<i;
        return mask;
    }

    private static Tile Ground(string name) => Asset<Tile>("Landscape/TerrenoCoerente/Tiles/"+name+".asset");

    private static Tilemap Layer(Transform gridRoot, string label, int order)
    {
        var tilemap = Node(gridRoot,label,Vector3.zero).gameObject.AddComponent<Tilemap>();
        tilemap.tileAnchor=Vector3.zero;
        var renderer=tilemap.gameObject.AddComponent<TilemapRenderer>();
        renderer.sharedMaterial=Asset<Material>("Gallery/UnlitSprites.mat");
        renderer.sortingOrder=order;
        return tilemap;
    }

    private static int Hash(int x,int y) => (int)((uint)(x*73856093 ^ y*19349663) % int.MaxValue);

    private void UseGalleryMotion()
    {
        var copy = (GameObject)PrefabUtility.InstantiatePrefab(Asset<GameObject>("Motion/VillageMotionGallery.prefab"));
        var stage = copy.transform.Find("Vila em movimento");
        Require(stage != null, "Vista F2 principal não encontrada.");
        var world = stage.Find("Cenário");
        Require(world != null, "Cenário F2 não encontrado.");
        var children = world.Cast<Transform>().ToArray();
        var sources = children.ToDictionary(t => t, t =>
            Path.GetFileNameWithoutExtension(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject) ?? ""));
        var existing = new SerializedObject(stage.GetComponent<GalleryLightingCycle>());
        masks.AddRange(References<SpriteRenderer>(existing,"luminousDetails"));
        pools.AddRange(References<SpriteRenderer>(existing,"groundLights"));
        var oldPositions = children.ToDictionary(t => t,t => t.position);
        var displacements = new Dictionary<Transform,Vector3>();
        PrefabUtility.UnpackPrefabInstance(copy,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        stage.SetParent(scenery,false);
        stage.localPosition = Vector3.zero;
        stage.name = "Relógio e mecanismos F2";
        motion = stage.GetComponent<GalleryMotion>();
        var settings = new SerializedObject(motion);
        Link(settings,"galleryCamera",eye);
        settings.ApplyModifiedPropertiesWithoutUndo();
        Object.DestroyImmediate(stage.GetComponent<GalleryLightingCycle>());
        foreach (var oldCamera in stage.GetComponentsInChildren<Camera>(true))
            Object.DestroyImmediate(oldCamera.gameObject);
        Object.DestroyImmediate(copy);

        foreach (var lot in landmarks.Where(x => x.Prefab is "CastleLandmark" or "Mill" or "AmusementPark" or "Forge"))
        {
            var item = children.FirstOrDefault(t => sources[t] == lot.Prefab || t.name == lot.Prefab);
            if (item == null)
                throw new InvalidOperationException("Peça F2 indisponível: "+lot.Prefab+" | "+string.Join(", ",children.Select(t=>t.name+"="+sources[t])));
            var place = lot.Position;
            if (lot.Prefab == "CastleLandmark")
                place += At(.125f,0); // Set the authored sill on the avenue's half-cell axis.
            if (lot.Prefab == "Mill")
                place += At(-.125f,0); // Set the doorway on the rural road grid.
            Move(item, lot.Prefab == "CastleLandmark" ? scenery : complete, place, lot.Name, DepthOfLot(lot));
            structures.Add(item.gameObject);
        }

        var park = children.First(t => sources[t] == "AmusementPark" || t.name == "Parque");
        foreach (var item in children.Where(t => !displacements.ContainsKey(t)))
        {
            switch (sources[item])
            {
                case "Bridge":
                    var approach = At(-3,-16.5f) + new Vector3(.125f,-1f,0);
                    Move(item,scenery,approach,"Ponte",approach.y-.6f);
                    break;
                case "FonteCircular":
                    var fountain = RoadPoint(CastleFountain);
                    ReserveContact(At(CastleFountain),"Fonte da praça do Castelo");
                    Move(item,scenery,fountain,"Fonte da praça do Castelo",fountain.y);
                    structures.Add(item.gameObject);
                    break;
                case "PosteFerro": PlaceProp(item,3,-7,"Poste da via comercial"); break;
                case "Tocha": PlaceProp(item,10,-7,"Tocha da Ferraria"); break;
                case "BandeiraCauda": Move(item,scenery,At(.65f,3.7f),"Bandeira do Castelo",At(.65f,3.7f).y); break;
                case "EstandarteTaper": PlaceProp(item,6,-3,"Estandarte do Mercado"); break;
                case "Betula": PlaceProp(item,-13,-3,"Bétula do Observatório"); break;
                case "Aveleira": PlaceProp(item,13,7,"Aveleira do parque"); break;
                case "Taboa": Move(item,scenery,At(-6.4f,-14.5f),"Taboa da margem",At(-6.4f,-14.5f).y); break;
                case "Canico": Move(item,scenery,At(4.0f,-14.4f),"Caniço da margem",At(4.0f,-14.4f).y); break;
                case "Nenufares": Move(item,scenery,At(-4.65f,-15.6f),"Nenúfares do rio",At(-4.65f,-15.6f).y); break;
                case "LanternaGancho":
                case "LanternaPe":
                    var position = oldPositions[item]+displacements[park];
                    Move(item,complete,position,item.name,position.y);
                    break;
            }
        }
        foreach (var marked in pools.ToArray())
        {
            var piece = marked.transform;
            if (piece.parent != world) continue;
            var source = displacements.Keys.Where(t => t.GetComponentsInChildren<SpriteRenderer>(true).Any(masks.Contains))
                .OrderBy(t=>(oldPositions[t]-oldPositions[piece]).sqrMagnitude).First();
            piece.SetParent(source.IsChildOf(complete)?complete:scenery,true);
            piece.position=oldPositions[piece]+displacements[source];
        }

        var waves = world.Find("Corrente sobre a lâmina de água");
        if (waves != null)
        {
            waves.SetParent(scenery,true);
            int index=0;
            foreach (Transform wave in waves)
            {
                int u=index < waves.childCount/2 ? -12+index*3 : 23+(index-waves.childCount/2)*3;
                var row = Enumerable.Range(-39,26).Where(v => Water(new Vector2Int(u,v))).ToArray();
                if (row.Length > 0)
                    wave.position=At(u,Mathf.Lerp(row[0],row[^1],.35f+(index%3)*.15f));
                else
                    wave.gameObject.SetActive(false);
                index++;
            }
        }

        foreach (var item in world.Cast<Transform>().ToArray())
        {
            if (item.name == "Clarão da fornalha no piso")
            {
                var forge = displacements.Keys.First(t => sources[t]=="Forge" || t.name=="Ferraria");
                item.SetParent(complete,true);
                item.position = oldPositions[item]+displacements[forge];
            }
            else
                Object.DestroyImmediate(item.gameObject);
        }
        Object.DestroyImmediate(world.gameObject);
        masks.RemoveAll(r=>r==null);
        pools.RemoveAll(r=>r==null);
        foreach (var targetName in new[]{"rotors","wheels","carousels","driftingSprites"})
        {
            var cursor = settings.FindProperty(targetName);
            int depth = cursor.depth;
            while (cursor.Next(true) && cursor.depth > depth)
                if (cursor.propertyType == SerializedPropertyType.ObjectReference)
                    Require(cursor.objectReferenceValue!=null,"Ligação F2 perdida "+cursor.propertyPath);
        }

        void Move(Transform item, Transform parent, Vector3 place, string label, float depth)
        {
            Require(displacements.TryAdd(item,place-oldPositions[item]), "Peça F2 repetida "+label);
            item.SetParent(parent,true);
            item.position=place;
            item.name=label;
            Sort(item.gameObject,depth);
        }

        void PlaceProp(Transform item, float u, float v, string label)
        {
            var point = At(u,v);
            ReserveContact(point,label);
            Move(item,complete,point,label,point.y);
        }
    }

    private static IEnumerable<T> References<T>(SerializedObject o,string field) where T:Object
    {
        var values=o.FindProperty(field);
        for(int i=0;i<values.arraySize;i++)
            if(values.GetArrayElementAtIndex(i).objectReferenceValue is T obj) yield return obj;
    }

    private void Buildings()
    {
        foreach (var lot in landmarks)
        {
            if (lot.Prefab is not ("CastleLandmark" or "Mill" or "AmusementPark" or "Forge"))
            {
                var anchor = lot.Prefab switch
                {
                    "Market" => At(.5f,0),
                    "Observatory" => At(0,.25f),
                    _ => Vector3.zero
                };
                structures.Add(Install(complete,Prefabs+lot.Prefab,lot.Position+anchor,lot.Name,DepthOfLot(lot)+anchor.y));
            }
            if (lot.Prefab!="CastleLandmark")
                Reserve(initial,lot);
        }
        for (int i=0;i<homes.Length;i++)
        {
            var lot=homes[i];
            var path=lot.Prefab=="House" ? Prefabs+"House" : "Residential/Prefabs/"+lot.Prefab;
            structures.Add(Install(i==0?scenery:complete,path,lot.Position,lot.Name,DepthOfLot(lot)));
        }
        Prop("Decorations/Prefabs/bancos/BancoCarvalhoV",-6,-5,"Banco da praça");
        Prop("Decorations/Prefabs/bancos/BancoCarvalhoU",3,-6,"Banco do Mercado");
        var fountain=Prop("Decorations/Prefabs/fontes/FonteOctogonal",ParkFountain.x,ParkFountain.y,"Fonte do jardim do parque");
        structures.Add(fountain);
        var water=fountain.transform.Find("Água móvel").GetComponent<SpriteRenderer>();
        water.sharedMaterial=Asset<Material>("Motion/Materiais/Fonte.mat");
        var arches=water.transform.localPosition;
        arches.y+=20f/32f;
        water.transform.localPosition=arches;
        Prop("Landscape/Prefabs/canteiros/CanteiroLavanda",-6,-7,"Lavanda da praça");
        Prop("Landscape/Prefabs/canteiros/CanteiroMargaridas",-12,-3,"Jardim do Observatório");
        Prop("Landscape/Prefabs/sebes/SebeU",5,11,"Sebe do jardim do parque");
        StreetLamp(At(-6,-4));
        StreetLamp(At(3,2));
        StreetLamp(At(7,3));
        StreetLamp(At(-10,-7));
        StreetLamp(At(-8,7));
        StreetLamp(At(11,3));
    }

    private static float DepthOfLot(Lot lot) =>
        lot.Position.y - (lot.Cells.width+lot.Cells.height)*.125f + .22f;

    private GameObject Install(Transform parent,string path,Vector3 at,string label,float depth)
    {
        var item=(GameObject)PrefabUtility.InstantiatePrefab(Asset<GameObject>(path+".prefab"),parent);
        item.transform.localPosition=at;
        item.name=label;
        Sort(item,depth);
        foreach(var sprite in item.GetComponentsInChildren<SpriteRenderer>(true))
        {
            var name=sprite.sprite!=null?sprite.sprite.name:"";
            if (!name.EndsWith("_Light",StringComparison.Ordinal) && !name.EndsWith("_Luz",StringComparison.Ordinal)
                && sprite.name!="Luz - chama")
                continue;
            sprite.gameObject.SetActive(true);
            sprite.enabled=false;
            masks.Add(sprite);
        }
        return item;
    }

    private void Boundaries(Transform parent,bool stone)
    {
        var ring=Node(parent,stone?$"Muralha {VillageSize} × {VillageSize}":$"Cerca {VillageSize} × {VillageSize}",Vector3.zero);
        string family="Infrastructure/Prefabs/Modulos/"+(stone?"Pedra/":"Madeira/");
        const float uMin=MinU-.5f,uMax=MaxU-.5f,vMin=MinV-.5f,vMax=MaxV-.5f;
        for (int side=0;side<4;side++)
        {
            bool alongU=side<2;
            var suffix=alongU?"_U":"_V";
            float fixedAxis=alongU ? (side==0?vMin:vMax) : (side==2?uMin:uMax);
            for (int i=0;i<VillageSize/2;i++)
            {
                float t=(alongU?uMin:vMin)+(i*2)+1;
                bool gate=side==0 && i==5 || side==3 && i==8;
                Vector3 point=alongU?At(t,fixedAxis):At(fixedAxis,t);
                Install(ring,family+(gate?"Portao":"Reta")+suffix,point,gate?"Portão compartilhado":"Módulo "+suffix,point.y-.01f);
                if (gate && stone)
                {
                    Vector3 step=alongU?At(.85f,0):At(0,.85f);
                    Pool(parent,point-step,.66f,.25f);
                    Pool(parent,point+step,.66f,.25f);
                }
                if (!stone && !alongU && i>0 && !gate && !(side==3 && i==9))
                {
                    Vector3 seam=At(fixedAxis,t-1);
                    Install(ring,family+"Poste",seam,"Junta de madeira",seam.y-.05f);
                }
            }
        }

        foreach(float u in new[]{uMin,uMax})
        foreach(float v in new[]{vMin,vMax})
        {
            Vector3 point=At(u,v);
            Install(ring,family+(stone?"Torre":"Poste"),point,stone?"Torre de canto":"Poste de canto",point.y-.24f);
            if(stone) Pool(parent,point+Vector3.down*.16f,.68f,.21f);
        }
    }

    private static void Reserve(Transform parent,Lot lot)
    {
        var outline=Node(parent,"Reserva | "+lot.Name,lot.Position);
        float hu=lot.Cells.width*.5f,hv=lot.Cells.height*.5f;
        var uSprite=Asset<Sprite>("Infrastructure/Sprites/Lotes/Pedras_U.png");
        var vSprite=Asset<Sprite>("Infrastructure/Sprites/Lotes/Pedras_V.png");
        var marker=Asset<Sprite>("Infrastructure/Sprites/Lotes/Esquina.png");
        for(int u=0;u<lot.Cells.width;u++)
        {
            Draw(outline,"Borda",uSprite,At(u+.5f-hu,-hv),-2950);
            Draw(outline,"Borda",uSprite,At(u+.5f-hu,hv),-2950);
        }
        for(int v=0;v<lot.Cells.height;v++)
        {
            Draw(outline,"Borda",vSprite,At(-hu,v+.5f-hv),-2950);
            Draw(outline,"Borda",vSprite,At(hu,v+.5f-hv),-2950);
        }
        foreach(float u in new[]{-hu,hu})
        foreach(float v in new[]{-hv,hv}) Draw(outline,"Marco",marker,At(u,v),-2949);
    }

    private void StreetLamp(Vector3 point)
    {
        ReserveContact(point,"Poste da vila");
        var post=Install(complete,"Decorations/Prefabs/postes/PostePedra",point,"Poste da vila",point.y);
        var anchor=post.transform.Find("Âncora de iluminação no chão");
        Pool(complete,anchor!=null?anchor.position:point,.78f,.32f);
    }

    private GameObject Prop(string prefab, float u, float v, string label)
    {
        var point = At(u,v);
        ReserveContact(point,label);
        return Install(complete,prefab,point,label,point.y);
    }

    private void ReserveContact(Vector3 point, string label)
    {
        var cell = VillagePlacementRules.CellAt(point);
        Require(GroundFree(cell) && !Expansion.Any(l=>l.Contains(cell)), $"Apoio de {label} obstruído em {cell}.");
        foreach (var fountain in new[] { CastleFountain, ParkFountain })
            Require(cell == fountain || Mathf.Max(Mathf.Abs(cell.x-fountain.x),Mathf.Abs(cell.y-fountain.y)) > 1,
                $"Apoio de {label} invade o entorno da fonte em {fountain}.");
        groundContacts.Add(cell);
    }

    private void Pool(Transform parent,Vector3 point,float size,float alpha)
    {
        var light=Draw(parent,"Luz de chão",Asset<Sprite>("Lighting/Sprites/LuzDeChao.png"),parent.InverseTransformPoint(point),-2100);
        light.transform.localScale=new Vector3(size,size,1);
        light.color=new Color(1,.65f,.30f,alpha);
        light.enabled=false;
        pools.Add(light);
    }

    private void Landscaping()
    {
        var woods=Node(scenery,"Campo, margens e clareiras",Vector3.zero);
        var species = new[] { "Betula", "Carvalho", "Cipreste" };
        var groves = new (Vector2 Center, int Species)[]
        {
            (new(-25, 11),0), (new(-23,-5),1), (new(-20,-16),2), (new(-8,-21),0),
            (new(6,-22),1), (new(19,-16),2), (new(22,-4),0), (new(19,11),1),
            (new(7,17),2), (new(-6,17),0), (new(-17,14),1), (new(-15,2),0),
            (new(11,-8),1), (new(-10,-12),2), (new(14,7),2)
        };
        var cells = TerrainCells(2).OrderBy(p => Hash(p.x,p.y)).ToArray();
        var trees = new List<Vector2>();
        foreach(var p in cells)
        {
            Vector2 point = At(p);
            if(!OutsideBuffer(p,3) || !GroundFree(p) || Steps.Any(d=>!GroundFree(p+d)) ||
                landmarks.Any(x => ((Vector2)x.Position - point).sqrMagnitude < 10f) ||
                InsideClearing(point)) continue;
            float edge = Mathf.Min(Mathf.Min(point.x-Framing.xMin, Framing.xMax-point.x),
                Mathf.Min(point.y-Framing.yMin, Framing.yMax-point.y));
            float density = Mathf.SmoothStep(.016f,.58f,Mathf.InverseLerp(15f,1f,edge));
            float space = Mathf.Lerp(2.05f,1.40f,density/.58f);
            if(Hash(p.y+17,p.x)%1000 >= density*1000 || trees.Any(t=>(t-point).sqrMagnitude < space*space))
                continue;
            var grove = groves.OrderBy(g=>(g.Center-point).sqrMagnitude).First();
            Plant(woods,"arvores/"+species[grove.Species],p,grove.Species==0 && Hash(p.x,p.y+7)%2==0);
            trees.Add(point);
        }
        foreach(var p in cells)
        {
            if(!OutsideBuffer(p,1) || !GroundFree(p) || Steps.Any(d=>primary.Contains(p+d))) continue;
            int mix = Hash(p.y,p.x)%100;
            if(Steps.Any(d=>Water(p+d)))
            {
                if(mix>=19 || Mathf.Abs(p.x+1)<4) continue;
                var piece=Plant(woods,mix<9?"aquaticas/Taboa":"aquaticas/Canico",p,false);
                foreach(var renderer in piece.GetComponentsInChildren<SpriteRenderer>())
                    renderer.sharedMaterial=Asset<Material>("Motion/Materiais/Ribeirinha.mat");
            }
            else if(mix<4 && !InsideClearing(At(p)))
                Plant(woods,mix<2?"arbustos/Aveleira":"gramineas/Festuca",p,Hash(p.x,p.y+3)%2==0);
        }
        Debug.Log($"G4 PAISAGEM: {trees.Count} árvores; {woods.childCount} instâncias de vegetação externa.");

        foreach (var p in new[] { new Vector2Int(-7,5),new Vector2Int(-7,7),new Vector2Int(-9,2),
            new Vector2Int(1,-6),new Vector2Int(4,-6),new Vector2Int(1,5),new Vector2Int(8,6),
            new Vector2Int(11,-4),new Vector2Int(6,11),new Vector2Int(-9,-7) })
            if (InsideGarden(p)) Plant(complete,"arbustos/Aveleira",p,(p.x+p.y)%2==0);

        foreach (var p in new[]{new Vector2Int(1,-5),new Vector2Int(4,-5),new Vector2Int(3,-7),
            new Vector2Int(0,7),new Vector2Int(6,1),new Vector2Int(-9,5),
            new Vector2Int(-7,6),new Vector2Int(10,10),new Vector2Int(-6,7)})
            if (InsideGarden(p)) Plant(complete,"flores/Camomila",p,(p.x+p.y)%2==0);
    }

    private bool InsideGarden(Vector2Int p) =>
        p.x>MinU && p.x<MaxU-1 && p.y>MinV && p.y<MaxV-1 &&
        GroundFree(p) && !Expansion.Any(x=>x.Contains(p)) && !plaza.Contains(p);

    private bool GroundFree(Vector2Int p) =>
        !primary.Contains(p) && !secondary.Contains(p) && !occupied.Contains(p) && !entrances.Contains(p) &&
        !groundContacts.Contains(p) && !Water(p);

    private static bool OutsideBuffer(Vector2Int p,int size) =>
        p.x<MinU-size || p.x>=MaxU+size || p.y<MinV-size || p.y>=MaxV+size;

    private static bool InsideClearing(Vector2 p) =>
        (p-new Vector2(-15,3)).sqrMagnitude<12 || (p-new Vector2(11,2)).sqrMagnitude<8 ||
        (p-new Vector2(-7,-9)).sqrMagnitude<10;

    private GameObject Plant(Transform parent,string key,Vector2Int p,bool mirror)
    {
        if (!groundContacts.Add(p)) return null;
        var point=At(p);
        var plant=Install(parent,"Landscape/Prefabs/"+key,point,Path.GetFileName(key),point.y);
        if(mirror)
            foreach(var renderer in plant.GetComponentsInChildren<SpriteRenderer>(true))
                renderer.flipX=!renderer.flipX;
        return plant;
    }

    private void Population()
    {
        var everyRoad=new HashSet<Vector2Int>(primary);
        everyRoad.UnionWith(secondary);
        var starter=primary.Where(InTown).OrderBy(p=>p.x).ThenBy(p=>p.y).ToArray();
        var ending=everyRoad.OrderBy(p=>p.x).ThenBy(p=>p.y).ToArray();
        MakeCitizens(Node(initial,"Moradores · 8",Vector3.zero),starter,primary.Contains,8,101,MainLinks);
        MakeCitizens(Node(complete,"Moradores · 26",Vector3.zero),ending,everyRoad.Contains,26,303,MainLinks | SideLinks);

        var wild=Node(scenery,"Animais exclusivamente no exterior",Vector3.zero);
        var fields=new[]{new RectInt(-12,-34,23,14),new RectInt(15,-12,9,24),new RectInt(-24,-11,9,26)};
        var species=new[]{"boar","badger","stag"};
        var random=new System.Random(408);
        for(int area=0;area<fields.Length;area++)
        {
            var range=fields[area];
            bool Allowed(Vector2Int p)=>range.Contains(p)&&OutsideBuffer(p,1)&&GroundFree(p) &&
                Steps.All(d=>!Water(p+d) && !occupied.Contains(p+d));
            var choices=range.allPositionsWithin.CastPositions().Where(Allowed).ToArray();
            var frames=Enumerable.Range(0,7).Select(f=>ExternalSprite($"Assets/Art/Converted/Animals/{species[area]}_0_{f:00}.png")).ToArray();
            for(int i=0;i<4;i++)
                MakeAnimal(wild,choices,Allowed,frames,random,area*4+i);
        }
    }

    private void MakeCitizens(Transform parent, Vector2Int[] cells, Func<Vector2Int,bool> allowed, int count, int seed, int links)
    {
        var random=new System.Random(seed);
        for(int i=0;i<count;i++)
        {
            var route=Loop(cells,allowed,random,i%cells.Length,false,(from,to)=>RoadConnection(from,to,links));
            var frame=ExternalSprite($"Assets/Art/Converted/Characters/Villager_{i%4}.png");
            AddPatrol(parent,$"Morador {i+1:00}",route,new[]{frame},.48f+(float)random.NextDouble()*.26f,
                (float)random.NextDouble()*3,false);
        }
    }

    private void MakeAnimal(Transform parent,Vector2Int[] cells,Func<Vector2Int,bool> allowed,Sprite[] frames,System.Random random,int id)
    {
        var route=Loop(cells,allowed,random,random.Next(cells.Length),true);
        AddPatrol(parent,$"Animal externo {id+1:00}",route,frames,.57f+(float)random.NextDouble()*.32f,
            (float)random.NextDouble()*3,true);
    }

    private static List<Vector2Int> Loop(Vector2Int[] cells,Func<Vector2Int,bool> allowed,System.Random random,int startIndex,bool animal,
        Func<Vector2Int,Vector2Int,bool> connected=null)
    {
        Require(cells.Length>5,"Área de circulação insuficiente.");
        for(int attempt=0;attempt<24;attempt++)
        {
            var start = cells[(startIndex+attempt)%cells.Length];
            var current=start;
            var path=new List<Vector2Int>{start};
            for(int i=0;i<3;i++)
            {
                var target=cells[random.Next(cells.Length)];
                var segment=Route(current,target,allowed,connected);
                if(segment==null || segment.Count<3) continue;
                path.AddRange(segment.Skip(1));
                current=target;
            }
            var back=Route(current,start,allowed,connected);
            if(back!=null && path.Count>=6)
            {
                path.AddRange(back.Skip(1));
                for(int i=0;i<path.Count;i++)
                {
                    Require(!animal||!InTown(path[i]),"Animal dentro do perímetro.");
                    if(i>0) Require((path[i]-path[i-1]).sqrMagnitude==1,"Trajeto não segue célula contígua.");
                }
                return path;
            }
        }
        throw new InvalidOperationException("Não foi possível montar uma rota fechada.");
    }

    private static List<Vector2Int> Route(Vector2Int from,Vector2Int to,Func<Vector2Int,bool> allowed,
        Func<Vector2Int,Vector2Int,bool> connected)
    {
        var prev=new Dictionary<Vector2Int,Vector2Int>{{from,from}};
        var queue=new Queue<Vector2Int>();
        queue.Enqueue(from);
        while(queue.Count>0)
        {
            var cell=queue.Dequeue();
            if(cell==to)
            {
                var path=new List<Vector2Int>{to};
                while(cell!=from){cell=prev[cell];path.Add(cell);}
                path.Reverse();
                return path;
            }
            foreach(var step in Steps)
            {
                var next=cell+step;
                if(allowed(next) && (connected==null || connected(cell,next)) && prev.TryAdd(next,cell)) queue.Enqueue(next);
            }
        }
        return null;
    }

    private void AddPatrol(Transform parent,string label,List<Vector2Int> route,Sprite[] frames,float speed,float offset,bool animal)
    {
        var obj=Node(parent,label,animal ? At(route[0]) : RoadPoint(route[0]));
        var pic=Draw(obj,"Sprite",frames[0],Vector3.zero,0);
        if(!animal) pic.transform.localScale=Vector3.one*.88f;
        var depth=Sort(obj.gameObject,obj.position.y);
        patrols.Add(new VillagePrototype.Patrol
        {
            actor=obj,picture=pic,depth=depth,route=route.Select(p => animal ? At(p) : RoadPoint(p)).ToArray(),frames=frames,
            speed=speed,offset=offset,animal=animal
        });
    }

    private void SavePatrols(SerializedObject obj)
    {
        var array=obj.FindProperty("patrols");
        array.arraySize=patrols.Count;
        for(int i=0;i<patrols.Count;i++)
        {
            var entry=array.GetArrayElementAtIndex(i);
            var patrol=patrols[i];
            entry.FindPropertyRelative("actor").objectReferenceValue=patrol.actor;
            entry.FindPropertyRelative("picture").objectReferenceValue=patrol.picture;
            entry.FindPropertyRelative("depth").objectReferenceValue=patrol.depth;
            entry.FindPropertyRelative("offset").floatValue=patrol.offset;
            entry.FindPropertyRelative("speed").floatValue=patrol.speed;
            entry.FindPropertyRelative("animal").boolValue=patrol.animal;
            var route=entry.FindPropertyRelative("route");
            route.arraySize=patrol.route.Length;
            for(int j=0;j<route.arraySize;j++) route.GetArrayElementAtIndex(j).vector3Value=patrol.route[j];
            WriteRefs(entry.FindPropertyRelative("frames"),patrol.frames);
        }
    }

    private void BindLighting()
    {
        var component=root.gameObject.AddComponent<GalleryLightingCycle>();
        var obj=new SerializedObject(component);
        Link(obj,"galleryCamera",eye);
        Link(obj,"scenery",scenery);
        WriteRefs(obj.FindProperty("luminousDetails"),masks.Distinct().ToArray());
        WriteRefs(obj.FindProperty("groundLights"),pools.Distinct().ToArray());
        obj.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void WriteRefs(SerializedProperty property,IReadOnlyList<Object> objects)
    {
        property.arraySize=objects.Count;
        for(int i=0;i<objects.Count;i++) property.GetArrayElementAtIndex(i).objectReferenceValue=objects[i];
    }

    private Transform Guide()
    {
        var view=Node(root,$"Grade {VillageSize} × {VillageSize} e lotes livres",Vector3.zero);
        for(int i=0;i<=VillageSize;i++)
        {
            float u=MinU-.5f+i, v=MinV-.5f+i;
            float width=i%7==0?.025f:.012f;
            Trace(view,At(u,MinV-.5f),At(u,MaxV-.5f),width);
            Trace(view,At(MinU-.5f,v),At(MaxU-.5f,v),width);
        }
        foreach(var lot in Expansion)
            Outline(lot, .052f, new Color(.76f,1f,.72f,.80f));
        foreach (var lot in landmarks.Concat(homes))
            Outline(lot.Cells, .04f, new Color(1f,.71f,.34f,.82f));
        foreach (var area in entrances)
            Outline(new RectInt(area,Vector2Int.one), .03f, new Color(.44f,.86f,1f,.75f));
        return view;

        void Outline(RectInt lot, float width, Color color)
        {
            float u0=lot.xMin-.5f,u1=lot.xMax-.5f,v0=lot.yMin-.5f,v1=lot.yMax-.5f;
            Trace(view,At(u0,v0),At(u1,v0),width,color);
            Trace(view,At(u1,v0),At(u1,v1),width,color);
            Trace(view,At(u1,v1),At(u0,v1),width,color);
            Trace(view,At(u0,v1),At(u0,v0),width,color);
        }
    }

    private static void Trace(Transform parent,Vector3 a,Vector3 b,float width,Color? ink=null)
    {
        var line=Node(parent,"Limite lógico",Vector3.zero).gameObject.AddComponent<LineRenderer>();
        line.sharedMaterial=Asset<Material>("Gallery/Footprint.mat");
        line.widthMultiplier=width;
        line.alignment=LineAlignment.View;
        line.useWorldSpace=true;
        line.positionCount=2;
        line.SetPositions(new[]{a,b});
        line.startColor=line.endColor=ink??new Color(.80f,.96f,.82f,.44f);
        line.sortingOrder=3100;
    }

    private Canvas Interface(out Text caption)
    {
        var panel=new GameObject("UI de inspeção G3",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
        panel.transform.SetParent(root,false);
        var canvas=panel.GetComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder=20;
        var scale=panel.GetComponent<CanvasScaler>();
        scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scale.referenceResolution=new Vector2(1600,900);
        scale.matchWidthOrHeight=.5f;

        var label=new GameObject("Controles",typeof(RectTransform),typeof(Image));
        label.transform.SetParent(panel.transform,false);
        var bounds=(RectTransform)label.transform;
        bounds.anchorMin=bounds.anchorMax=bounds.pivot=new Vector2(0,1);
        bounds.anchoredPosition=new Vector2(18,-18);
        bounds.sizeDelta=new Vector2(545,120);
        var backdrop=label.GetComponent<Image>();
        backdrop.color=new Color32(24,37,34,230);
        backdrop.raycastTarget=false;

        var text=new GameObject("Configuração e atalhos",typeof(RectTransform),typeof(Text));
        text.transform.SetParent(label.transform,false);
        var textRect=(RectTransform)text.transform;
        textRect.anchorMin=Vector2.zero;
        textRect.anchorMax=Vector2.one;
        textRect.offsetMin=new Vector2(12,7);
        textRect.offsetMax=new Vector2(-9,-6);
        caption=text.GetComponent<Text>();
        caption.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        caption.fontSize=17;
        caption.color=new Color32(251,238,211,255);
        caption.raycastTarget=false;
        return canvas;
    }

    private static SpriteRenderer Draw(Transform parent,string label,Sprite sprite,Vector3 point,int order)
    {
        var renderer=Node(parent,label,point).gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite=sprite;
        renderer.sharedMaterial=Asset<Material>("Gallery/UnlitSprites.mat");
        renderer.sortingOrder=order;
        return renderer;
    }

    private static SortingGroup Sort(GameObject obj,float y)
    {
        var group=obj.GetComponent<SortingGroup>();
        if(group==null) group=obj.AddComponent<SortingGroup>();
        group.sortingOrder=VillagePrototype.GroundOrder(y);
        return group;
    }

    private static Transform Node(Transform parent,string name,Vector3 position)
    {
        var item=new GameObject(name).transform;
        item.SetParent(parent,false);
        item.localPosition=position;
        return item;
    }

    private static readonly Dictionary<string,Object> CachedAssets=new();

    private static T Asset<T>(string name) where T:Object => Load<T>(Art+name);
    private static Sprite ExternalSprite(string name) => Load<Sprite>(name);

    private static T Load<T>(string name) where T:Object
    {
        if (CachedAssets.TryGetValue(name,out var found)) return (T)found;
        var source=AssetDatabase.LoadAssetAtPath<T>(name);
        Require(source!=null, "Recurso indisponível: "+name);
        CachedAssets.Add(name,source);
        return source;
    }

    private static void Link(SerializedObject obj,string field,Object value) =>
        obj.FindProperty(field).objectReferenceValue=value;

    private static void Require(bool condition,string message)
    {
        if(!condition) throw new InvalidOperationException(message);
    }
}

internal static class G3GridPositions
{
    public static IEnumerable<Vector2Int> CastPositions(this RectInt.PositionEnumerator cells)
    {
        foreach(var cell in cells)
            yield return cell;
    }
}
