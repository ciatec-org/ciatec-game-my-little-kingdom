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
    private const int West = -12;
    private const int East = 12;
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
        public readonly Vector2? Threshold;

        public Lot(string name, string prefab, int u, int v, int width, int height, int doorU, int doorV,
            Vector2? threshold = null)
        {
            Name = name;
            Prefab = prefab;
            Cells = new RectInt(u, v, width, height);
            Door = new Vector2Int(doorU, doorV);
            Threshold = threshold;
        }

        public Vector3 Position => At(Cells.x + (Cells.width - 1) * .5f, Cells.y + (Cells.height - 1) * .5f);
    }

    private readonly Lot[] landmarks =
    {
        new("Castelo", "CastleLandmark", -6,-1,7,7, -2,-2),
        new("Mercado", "Market", 5,-2,3,3, 4,-1),
        new("Museu", "Museum", -7,-8,4,3, -7,-9, new Vector2(-6.6f,-7.1f)),
        new("Laboratório", "Laboratory", 1,6,3,2, 1,5, new Vector2(.8f,6.3f)),
        new("Ferraria", "Forge", 8,-10,3,3, 7,-8, new Vector2(7.5f,-8.7f)),
        new("Observatório", "Observatory", -11,-1,3,2, -8,0, new Vector2(-9.6f,0)),
        new("Parque", "AmusementPark", 5,6,6,4, 9,5),
        new("Moinho", "Mill", -6,-24,3,3, -5,-25),
        new("Fazenda", "Farm", 2,-32,6,5, 1,-30)
    };

    private readonly Lot[] homes =
    {
        new("Casa do Castelo", "House", 0,-7,2,2, -1,-6, new Vector2(-.3f,-6.3f)),
        new("Chalé rústico", "Rustica", -11,-9,2,2, -10,-10),
        new("Chalé de jardim", "Jardim", 0,-10,2,2, -1,-9),
        new("Casa de pedra", "Pedra", 3,-10,2,2, 4,-11, new Vector2(3.6f,-10.3f)),
        new("Solar", "Solar", 8,0,3,2, 10,-1, new Vector2(9.9f,-.4f))
    };

    private static readonly RectInt[] Expansion =
    {
        new(-11,4,3,3), new(-11,8,3,3), new(7,10,4,2)
    };

    private readonly HashSet<Vector2Int> primary = new();
    private readonly HashSet<Vector2Int> secondary = new();
    private readonly HashSet<Vector2Int> plaza = new();
    private readonly HashSet<Vector2Int> occupied = new();
    private readonly HashSet<Vector2Int> entrances = new();
    private readonly HashSet<Vector2Int> groundContacts = new();
    private readonly HashSet<Vector2Int> crossings = new();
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
    private static bool InTown(Vector2Int p) => p.x >= West && p.x < East && p.y >= West && p.y < East;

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

    private static void Line(HashSet<Vector2Int> network, int x0, int y0, int x1, int y1)
    {
        Require(x0 == x1 || y0 == y1, "Via fora dos eixos.");
        for (int u = Mathf.Min(x0,x1); u <= Mathf.Max(x0,x1); u++)
        for (int v = Mathf.Min(y0,y1); v <= Mathf.Max(y0,y1); v++)
            network.Add(new Vector2Int(u,v));
    }

    private void BuildNetwork()
    {
        Line(primary,-1,-30,-1,-3);
        Line(primary,-8,-3,8,-3);
        Line(primary,-2,-3,-2,-2);
        Line(primary,1,-3,1,4);
        Line(primary,4,-3,4,4);
        Line(primary,1,2,4,2);
        Line(primary,1,4,15,4);
        Line(primary,10,5,15,5);
        Line(primary,-8,-9,-8,4);
        Line(primary,-8,-9,-7,-9);
        Line(primary,1,4,1,5);
        Line(primary,9,4,9,5);
        Line(primary,7,-10,7,-3);
        Line(primary,-6,-25,-1,-25);
        Line(primary,-1,-30,1,-30);

        Line(secondary,-11,-10,-7,-10);
        Line(secondary,5,-8,7,-8);
        Line(secondary,5,-11,5,-8);
        Line(secondary,4,-11,5,-11);
        Line(secondary,8,-3,10,-3);
        Line(secondary,10,-3,10,-1);

        // Both gate centers fall between cells. The eastern opening has one lane on either side.
        Line(crossings,10,4,15,4);
        Line(crossings,10,5,15,5);

        secondary.ExceptWith(primary);
        for (int u=1;u<=4;u++)
        for (int v=-2;v<=3;v++)
            plaza.Add(new Vector2Int(u,v));
    }

    private void CheckLandUse()
    {
        var road = new HashSet<Vector2Int>(primary);
        road.UnionWith(secondary);
        var wet = road.Where(Water).ToArray();
        Require(wet.Length == 4 && wet.All(p => p.x == -1 && p.y >= -18 && p.y <= -15),
            "Uma via cruza água fora do tabuleiro da ponte.");
        Require(Enumerable.Range(10,6).All(u=>road.Contains(new Vector2Int(u,4)) &&
            road.Contains(new Vector2Int(u,5))), "A via leste deve atravessar o centro (11,5; 4,5) do portão.");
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
            Require(InTown(cell) && !occupied.Contains(cell) && !road.Contains(cell), $"Expansão ocupada: {cell}");

        var seen = new HashSet<Vector2Int>();
        var queue = new Queue<Vector2Int>();
        queue.Enqueue(road.First());
        seen.Add(queue.Peek());
        while (queue.Count > 0)
        {
            var point = queue.Dequeue();
            foreach (var step in Steps)
                if (road.Contains(point + step) && seen.Add(point + step))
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
        var square = Layer(grid.transform,"Praça · terra compactada",-3160);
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
        foreach (var p in plaza)
            square.SetTile(Tile(p),Ground("TerraCompactada"));
        foreach (var p in crossings)
            square.SetTile(Tile(p),Ground("TerraCompactada"));

        var starterGrid = CopyGrid(initial,"Vias da vila inicial");
        var endGrid = CopyGrid(complete,"Vias da vila concluída");
        var farmyard=Layer(endGrid,"Pátios do outro lado do rio",-3130);
        for(int u=-6;u<=-5;u++)
        for(int v=-24;v<=-23;v++) farmyard.SetTile(Tile(new Vector2Int(u,v)),Ground("TerraCompactada"));
        Roads(Layer(starterGrid,"Eixos de terra",-3050),primary,"CaminhoTerra");
        var network=new HashSet<Vector2Int>(primary);
        network.UnionWith(secondary);
        Roads(Layer(endGrid,"Eixos de pedra e acessos secundários",-3050),network,"CaminhoPedra");

        foreach (var lot in landmarks.Concat(homes))
        {
            if (!lot.Threshold.HasValue) continue;
            var threshold = lot.Threshold.Value;
            var pad = lot == homes[0] ? scenery : complete;
            // The lot's checked access is on the logical grid. Finish the walk at the painted sill.
            float length = Vector2.Distance(lot.Door,threshold);
            var ground = Ground("TerraCompactada").sprite;
            for (int i=1, steps=Mathf.CeilToInt(length*2); i<=steps; i++)
            {
                var point = Vector2.Lerp(lot.Door,threshold,i/(float)steps);
                var patch=Draw(pad,"Pátio | "+lot.Name,ground,At(point.x,point.y),-3120);
                patch.transform.localScale = Vector3.one*.82f;
            }
        }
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

    private void Roads(Tilemap tilemap, HashSet<Vector2Int> road, string family)
    {
        foreach (var p in road)
            if (!Water(p) && !crossings.Contains(p))
                tilemap.SetTile(Tile(p), Asset<Tile>($"Infrastructure/Tiles/{family}/{Bits(p,road.Contains):00}.asset"));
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
            Move(item, lot.Prefab == "CastleLandmark" ? scenery : complete, lot.Position, lot.Name, DepthOfLot(lot));
            structures.Add(item.gameObject);
        }

        var park = children.First(t => sources[t] == "AmusementPark" || t.name == "Parque");
        foreach (var item in children.Where(t => !displacements.ContainsKey(t)))
        {
            switch (sources[item])
            {
                case "Bridge":
                    var approach = At(-1,-16.5f) + new Vector3(.125f,-1f,0);
                    Move(item,scenery,approach,"Ponte",approach.y-.6f);
                    break;
                case "FonteCircular": PlaceProp(item,2.5f,.4f,"Fonte da praça"); break;
                case "PosteFerro": PlaceProp(item,2.7f,3.3f,"Poste da praça"); break;
                case "Tocha": PlaceProp(item,8,-7,"Tocha da Ferraria"); break;
                case "BandeiraCauda": Move(item,scenery,At(.65f,3.7f),"Bandeira do Castelo",At(.65f,3.7f).y); break;
                case "EstandarteTaper": PlaceProp(item,5,1,"Estandarte do Mercado"); break;
                case "Betula": PlaceProp(item,-11,2,"Bétula do Observatório"); break;
                case "Aveleira": PlaceProp(item,5,10,"Aveleira do parque"); break;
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
                structures.Add(Install(complete,Prefabs+lot.Prefab,lot.Position,lot.Name,DepthOfLot(lot)));
            if (lot.Prefab!="CastleLandmark")
                Reserve(initial,lot);
        }
        for (int i=0;i<homes.Length;i++)
        {
            var lot=homes[i];
            var path=lot.Prefab=="House" ? Prefabs+"House" : "Residential/Prefabs/"+lot.Prefab;
            structures.Add(Install(i==0?scenery:complete,path,lot.Position,lot.Name,DepthOfLot(lot)));
        }
        Prop("Decorations/Prefabs/bancos/BancoCarvalhoV",2.6f,1.3f,"Banco da praça");
        Prop("Decorations/Prefabs/bancos/BancoCarvalhoU",2f,-2f,"Banco do Mercado");
        var fountain=Prop("Decorations/Prefabs/fontes/FonteOctogonal",3f,-6f,"Fonte da alameda");
        var water=fountain.transform.Find("Água móvel").GetComponent<SpriteRenderer>();
        water.sharedMaterial=Asset<Material>("Motion/Materiais/Fonte.mat");
        var arches=water.transform.localPosition;
        arches.y+=20f/32f;
        water.transform.localPosition=arches;
        Prop("Landscape/Prefabs/canteiros/CanteiroLavanda",3,-8,"Lavanda do jardim sul");
        Prop("Landscape/Prefabs/canteiros/CanteiroMargaridas",-10.55f,1.45f,"Jardim do Observatório");
        Prop("Landscape/Prefabs/sebes/SebeU",3.25f,-7f,"Sebe do jardim sul");
        StreetLamp(At(0,-2));
        StreetLamp(At(5,3));
        StreetLamp(At(6.4f,2.4f));
        StreetLamp(At(-7,-4));
        StreetLamp(At(-8,8));
        StreetLamp(At(10,3));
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
        var ring=Node(parent,stone?"Muralha 24 × 24":"Cerca 24 × 24",Vector3.zero);
        string family="Infrastructure/Prefabs/Modulos/"+(stone?"Pedra/":"Madeira/");
        const float min=-12.5f,max=11.5f;
        for (int side=0;side<4;side++)
        {
            bool alongU=side<2;
            var suffix=alongU?"_U":"_V";
            float fixedAxis=side%2==0?min:max;
            for (int i=0;i<12;i++)
            {
                float t=min+(i*2)+1;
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

        foreach(float u in new[]{min,max})
        foreach(float v in new[]{min,max})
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
            new Vector2Int(1,-6),new Vector2Int(4,-6),new Vector2Int(1,5),new Vector2Int(11,6),
            new Vector2Int(11,-4),new Vector2Int(6,11),new Vector2Int(-9,-7) })
            if (InsideGarden(p)) Plant(complete,"arbustos/Aveleira",p,(p.x+p.y)%2==0);

        foreach (var p in new[]{new Vector2Int(1,-5),new Vector2Int(4,-5),new Vector2Int(3,-7),
            new Vector2Int(0,7),new Vector2Int(6,1),new Vector2Int(-9,5),
            new Vector2Int(-7,6),new Vector2Int(10,10),new Vector2Int(-6,7)})
            if (InsideGarden(p)) Plant(complete,"flores/Camomila",p,(p.x+p.y)%2==0);
    }

    private bool InsideGarden(Vector2Int p) =>
        p.x>West && p.x<East-1 && p.y>West && p.y<East-1 &&
        GroundFree(p) && !Expansion.Any(x=>x.Contains(p)) && !plaza.Contains(p);

    private bool GroundFree(Vector2Int p) =>
        !primary.Contains(p) && !secondary.Contains(p) && !occupied.Contains(p) && !entrances.Contains(p) &&
        !groundContacts.Contains(p) && !Water(p);

    private static bool OutsideBuffer(Vector2Int p,int size) =>
        p.x<West-size || p.x>=East+size || p.y<West-size || p.y>=East+size;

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
        MakeCitizens(Node(initial,"Moradores · 8",Vector3.zero),starter,primary.Contains,8,101);
        MakeCitizens(Node(complete,"Moradores · 26",Vector3.zero),ending,everyRoad.Contains,26,303);

        var wild=Node(scenery,"Animais exclusivamente no exterior",Vector3.zero);
        var fields=new[]{new RectInt(-12,-34,23,14),new RectInt(13,-12,10,24),new RectInt(-23,-11,10,26)};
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

    private void MakeCitizens(Transform parent, Vector2Int[] cells, Func<Vector2Int,bool> allowed, int count, int seed)
    {
        var random=new System.Random(seed);
        for(int i=0;i<count;i++)
        {
            var route=Loop(cells,allowed,random,i%cells.Length,false);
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

    private static List<Vector2Int> Loop(Vector2Int[] cells,Func<Vector2Int,bool> allowed,System.Random random,int startIndex,bool animal)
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
                var segment=Route(current,target,allowed);
                if(segment==null || segment.Count<3) continue;
                path.AddRange(segment.Skip(1));
                current=target;
            }
            var back=Route(current,start,allowed);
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

    private static List<Vector2Int> Route(Vector2Int from,Vector2Int to,Func<Vector2Int,bool> allowed)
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
                if(allowed(next)&&prev.TryAdd(next,cell)) queue.Enqueue(next);
            }
        }
        return null;
    }

    private void AddPatrol(Transform parent,string label,List<Vector2Int> route,Sprite[] frames,float speed,float offset,bool animal)
    {
        var obj=Node(parent,label,At(route[0]));
        var pic=Draw(obj,"Sprite",frames[0],Vector3.zero,0);
        if(!animal) pic.transform.localScale=Vector3.one*.88f;
        var depth=Sort(obj.gameObject,obj.position.y);
        patrols.Add(new VillagePrototype.Patrol
        {
            actor=obj,picture=pic,depth=depth,route=route.Select(At).ToArray(),frames=frames,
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
        var view=Node(root,"Grade 24 × 24 e lotes livres",Vector3.zero);
        for(int i=0;i<=24;i++)
        {
            float a=-12.5f+i;
            Trace(view,At(a,-12.5f),At(a,11.5f),i%6==0?.025f:.012f);
            Trace(view,At(-12.5f,a),At(11.5f,a),i%6==0?.025f:.012f);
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
