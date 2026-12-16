using System.Collections.Generic;
using System.Linq;
using MeuPequenoReino.Gallery;
using UnityEditor;
using UnityEngine;

internal sealed partial class VillageAuthoringWindow
{
    private Transform[] moving;
    private VillageAuthoringLayout moveLayout;
    private bool moveCompleted;
    private SceneView moveView;
    private int moveControl;
    private bool moveBlocked;
    private SpriteRenderer[] movingSprites;
    private Vector3 grab;
    private Vector2Int displacement;
    private string moveWarning;
    private Material ghostMaterial;
    private readonly Dictionary<Sprite, Mesh> ghostMeshes = new();

    private void DrawMovement(VillageAuthoringLayout layout)
    {
        var roots = VillageStructureMovement.SelectionRoots(layout);
        if (mode == Mode.Mover)
            EditorGUILayout.LabelField("Arraste para mover. Shift + clique alterna a seleção.", EditorStyles.wordWrappedLabel);
        if (roots.Length == 1)
        {
            var root = roots[0];
            var item = root.GetComponent<VillagePlacement>();
            string scopeLabel = ScopeNames[(int)VillageStructureMovement.ScopeOf(layout, root)];
            if (item != null && item.Kind == VillagePlacement.Category.MandatoryLot)
                scopeLabel = "Lote vinculado nas duas fases";
            else if (item != null && item.IndependentPositions)
                scopeLabel = layout.PreviewCompleted ? "Posição concluída independente" : "Posição inicial independente";
            EditorGUILayout.LabelField(root.name, scopeLabel);
            if (item != null && item.CanSeparatePositions && !item.IndependentPositions &&
                GUILayout.Button("Separar posições por fase"))
            {
                const string action = "Separar posições por fase";
                Undo.RecordObject(item, action);
                item.SeparatePositions();
                PrefabUtility.RecordPrefabInstancePropertyModifications(item);
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(item.gameObject.scene);
                scope = layout.PreviewCompleted ? VillageEditScope.Completed : VillageEditScope.Initial;
                Refresh();
            }
        }

        if (mode != Mode.Mover) return;
        bool wrongScope = roots.Any(root => VillageStructureMovement.ScopeOf(layout, root) != scope);
        if (wrongScope)
            EditorGUILayout.HelpBox("Ajuste o escopo para mover a seleção.", MessageType.Info);
        using (new EditorGUI.DisabledScope(roots.Length == 0 || wrongScope || moving != null))
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("−U  ↖")) CommitMove(layout, roots, Vector2Int.left);
            if (GUILayout.Button("+U  ↘")) CommitMove(layout, roots, Vector2Int.right);
            if (GUILayout.Button("−V  ↙")) CommitMove(layout, roots, Vector2Int.down);
            if (GUILayout.Button("+V  ↗")) CommitMove(layout, roots, Vector2Int.up);
        }
        if (moveWarning != null)
            EditorGUILayout.HelpBox(moveWarning, MessageType.Warning);
    }

    private void MovementSceneGUI(SceneView view, VillageAuthoringLayout layout, int id, Vector3 point)
    {
        if (moving != null && (moveLayout != layout || moveCompleted != layout.PreviewCompleted ||
            moving.Any(root => root == null || !root.gameObject.activeInHierarchy)))
            CancelMove();

        var input = Event.current;
        if (moving != null && moveView == view)
        {
            if (input.type == EventType.Repaint)
                DrawGhost(layout);
            else if (input.type is EventType.MouseDrag or EventType.MouseUp)
            {
                var delta = layout.CellAt(layout.Grid.transform.position + point - grab);
                if (displacement != delta)
                {
                    displacement = delta;
                    (moveWarning, moveBlocked) = VillageStructureMovement.Check(layout, moving, delta);
                }

                if (input.type == EventType.MouseUp)
                {
                    if (!moveBlocked) VillageStructureMovement.Apply(layout, moving, displacement);
                    CancelMove(clearWarning: false);
                }
                input.Use();
                Refresh();
            }
            return;
        }

        if (input.type != EventType.MouseDown || moving != null || GUIUtility.hotControl != 0) return;

        var picked = HandleUtility.PickGameObject(input.mousePosition, false);
        var root = VillageStructureMovement.Root(layout, picked != null ? picked.transform : null);
        var roots = VillageStructureMovement.SelectionRoots(layout);
        moveWarning = null;
        moveBlocked = false;
        if (root == null)
        {
            if (!input.shift) Selection.activeGameObject = null;
        }
        else if (input.shift)
        {
            Selection.objects = (roots.Contains(root) ? roots.Where(item => item != root) : roots.Append(root))
                .Select(item => item.gameObject).ToArray();
        }
        else
        {
            var group = roots.Contains(root) ? roots : new[] { root };
            Selection.objects = group.Select(item => item.gameObject).ToArray();
            if (mode == Mode.Mover && group.All(item => VillageStructureMovement.ScopeOf(layout, item) == scope))
            {
                moving = group;
                movingSprites = moving.SelectMany(PreviewSprites).OrderBy(renderer => renderer.sortingOrder).ToArray();
                moveLayout = layout;
                moveCompleted = layout.PreviewCompleted;
                moveView = view;
                grab = point;
                moveControl = GUIUtility.hotControl = id;
            }
        }
        input.Use();
        Refresh();
    }

    private void CommitMove(VillageAuthoringLayout layout, Transform[] roots, Vector2Int delta)
    {
        (moveWarning, moveBlocked) = VillageStructureMovement.Check(layout, roots, delta);
        if (!moveBlocked) VillageStructureMovement.Apply(layout, roots, delta);
        Refresh();
    }

    private void CancelMove(bool clearWarning = true)
    {
        if (moveControl != 0 && GUIUtility.hotControl == moveControl) GUIUtility.hotControl = 0;
        moveControl = 0;
        moveView = null;
        moving = null;
        movingSprites = null;
        moveLayout = null;
        displacement = default;
        moveBlocked = false;
        if (clearWarning) moveWarning = null;
    }

    private void DestroyGhostResources()
    {
        foreach (var mesh in ghostMeshes.Values) DestroyImmediate(mesh);
        ghostMeshes.Clear();
        if (ghostMaterial != null) DestroyImmediate(ghostMaterial);
        ghostMaterial = null;
    }

    private static Color PreviewColor(bool blocked, string message) =>
        blocked ? new Color(1f, .38f, .27f) : message != null ? new Color(1f, .77f, .3f) : new Color(.4f, 1f, .8f);

    private static void DrawFootprint(VillageAuthoringLayout layout, RectInt area, Vector2Int? entrance)
    {
        foreach (var cell in area.allPositionsWithin) Outline(layout.Point(cell), 1, 1);
        if (!entrance.HasValue) return;
        var door = entrance.Value;
        Outline(layout.Point(door), 1, 1);
        if (VillagePlacementRules.Entrance(area, door, out var approach))
            Handles.DrawLine(layout.Point(door), layout.Point(approach), 2);
    }

    private static SpriteRenderer[] PreviewSprites(Transform root) =>
        root.GetComponentsInChildren<SpriteRenderer>()
            .Where(renderer => renderer.enabled && renderer.sprite != null)
            .OrderBy(renderer => renderer.sortingOrder).ToArray();

    private void DrawSprites(IEnumerable<SpriteRenderer> sprites, Vector3 offset)
    {
        if (ghostMaterial == null && Shader.Find("Sprites/Default") is { } shader)
            ghostMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        if (ghostMaterial != null)
            foreach (var renderer in sprites)
            {
                if (renderer == null || renderer.sprite == null) continue;
                var sprite = renderer.sprite;
                if (!ghostMeshes.TryGetValue(sprite, out var mesh))
                {
                    mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };
                    mesh.vertices = sprite.vertices.Select(vertex => (Vector3)vertex).ToArray();
                    mesh.uv = sprite.uv;
                    mesh.colors = Enumerable.Repeat(Color.white, mesh.vertexCount).ToArray();
                    mesh.triangles = sprite.triangles.Select(index => (int)index).ToArray();
                    ghostMeshes.Add(sprite, mesh);
                }
                var matrix = renderer.localToWorldMatrix;
                matrix.SetColumn(3, matrix.GetColumn(3) + new Vector4(offset.x, offset.y, offset.z - .02f, 0));
                matrix *= Matrix4x4.Scale(new Vector3(renderer.flipX ? -1 : 1, renderer.flipY ? -1 : 1, 1));
                var color = renderer.color;
                color.a *= .55f;
                ghostMaterial.color = color;
                ghostMaterial.mainTexture = sprite.texture;
                if (ghostMaterial.SetPass(0)) Graphics.DrawMeshNow(mesh, matrix);
            }

    }

    private void DrawGhost(VillageAuthoringLayout layout)
    {
        var offset = VillageStructureMovement.Offset(layout, displacement);
        DrawSprites(movingSprites, offset);
        using var drawing = new Handles.DrawingScope(PreviewColor(moveBlocked, moveWarning));
        foreach (var root in moving)
        {
            var footprint = VillageStructureMovement.Footprint(layout, root, displacement);
            Vector2Int? door = root.TryGetComponent<VillagePlacement>(out var item) && item.HasEntrance ?
                item.Entrance(layout) + displacement : null;
            DrawFootprint(layout, footprint, door);
        }
        Handles.Label(moving[0].position + offset + Vector3.up,
            moveWarning ?? (displacement == Vector2Int.zero ? "Origem" : "Posicionamento válido"));
    }
}
