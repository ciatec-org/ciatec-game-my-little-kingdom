using UnityEngine;
using UnityEngine.UI;

namespace MeuPequenoReino
{
    public sealed class MenuView : MonoBehaviour
    {
        public Button startButton;
        public Button quitButton;
        public Sprite waterGlint;
        public Sprite chimneySmoke;
        public Vector2 villageCenter = new(.45f, 1.15f);
        public float villageHalfHeight = 8.28f;
        public VillageWorld Scenery { get; private set; }

        void Awake()
        {
            if (quitButton != null)
                quitButton.onClick.AddListener(Quit);
        }

        public void ShowScenery(VillageWorld source)
        {
            if (Scenery != null)
                return;

            Scenery = Instantiate(source);
            Scenery.name = "Menu Village (visual only)";
            Scenery.gameObject.AddComponent<MenuVillageBackdrop>().Initialize(
                Scenery, villageCenter, villageHalfHeight, waterGlint, chimneySmoke);
            Scenery.gameObject.SetActive(true);
        }

        void OnDisable()
        {
            if (Scenery == null)
                return;

            Scenery.gameObject.SetActive(false);
            Destroy(Scenery.gameObject);
            Scenery = null;
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
