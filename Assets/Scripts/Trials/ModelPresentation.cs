using UnityEngine;
using UnityEngine.UI;

namespace MeuPequenoReino
{
    /// <summary>
    /// Displays baked mesh assets through an isolated standardized orthographic camera.
    /// Uses the E3-E4 approved projection: Euler(26, -34, 0) and framingFill = 0.90.
    /// </summary>
    public sealed class ModelPresentation : MonoBehaviour
    {
        public RawImage surface;
        public Transform rig;
        public Camera modelCamera;
        public MeshFilter meshFilter;
        public MeshRenderer meshRenderer;
        RenderTexture target;
        static int nextStage;

        // Approved E3-E4 standardized camera orientation & framing fill (uniform across all stimuli & conditions)
        public static readonly Quaternion StandardizedView = Quaternion.Euler(26f, -34f, 0f);
        public const float StandardizedFramingFill = 0.90f;

        void Awake()
        {
            rig.SetParent(null, false);
            rig.position = new Vector3(10000 + nextStage++ * 32, 10000, 0);
            target = new RenderTexture(512, 512, 24, RenderTextureFormat.ARGB32)
            {
                name = "Model viewport",
                antiAliasing = 1
            };
            modelCamera.targetTexture = target;
            surface.texture = target;
        }

        public void Present(TrialModel model, bool mirrored, Quaternion rotation)
        {
            if (model == null)
                return;
            Present(mirrored ? model.mirroredMesh : model.referenceMesh, model.framingRadius, rotation);
        }

        public void Present(Mesh mesh, float framingRadius, Quaternion rotation)
        {
            meshFilter.sharedMesh = mesh;
            modelCamera.orthographic = true;
            modelCamera.orthographicSize = Mathf.Max(0.5f, framingRadius) / StandardizedFramingFill;
            SetPose(rotation);
        }

        public void SetPose(Quaternion rotation)
        {
            meshFilter.transform.localRotation = StandardizedView * rotation;
        }

        void OnEnable()
        {
            if (rig != null)
                rig.gameObject.SetActive(true);
        }

        void OnDisable()
        {
            if (rig != null)
                rig.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (!Application.isPlaying)
                return;
            if (modelCamera != null)
                modelCamera.targetTexture = null;
            if (target != null)
            {
                target.Release();
                Destroy(target);
            }

            if (rig != null)
                Destroy(rig.gameObject);
        }
    }
}
