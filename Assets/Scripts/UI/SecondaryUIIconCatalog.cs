using UnityEngine;

namespace MeuPequenoReino
{
    /// <summary>
    /// Presentation-only ScriptableObject holding reusable medieval pixel-art sprites for
    /// Settings, Confirmation Dialogs, and Kingdom Completion interfaces.
    /// Dedicated slots allow seamless drop-in of future bespoke icons without code edits.
    /// </summary>
    [CreateAssetMenu(menuName = "Meu Pequeno Reino/Catálogo de Interfaces Secundárias")]
    public sealed class SecondaryUIIconCatalog : ScriptableObject
    {
        [Header("Molduras e botões aprovados")]
        public Sprite parchmentPanelSprite;
        public Sprite confirmPlateSprite;
        public Sprite cancelPlateSprite;
        public Sprite squarePlateSprite;
        public Sprite keyboardFocusSprite;

        [Header("Símbolos principais")]
        public Sprite settingsGearSprite;
        public Sprite checkmarkSprite;
        public Sprite cancelCrossSprite;
        public Sprite minusSprite;
        public Sprite plusSprite;
        public Sprite horizontalArrowSprite;
        public Sprite orbEmptySprite;
        public Sprite orbFilledSprite;

        [Header("Ícones de Configurações")]
        public Sprite musicOnSprite;
        public Sprite musicMutedSprite;
        public Sprite sfxOnSprite;
        public Sprite sfxMutedSprite;
        public Sprite fullscreenSprite;
        public Sprite windowedSprite;
        public Sprite reducedMotionOnSprite;
        public Sprite reducedMotionOffSprite;

        [Header("Ícones de Confirmação e Celebração")]
        public Sprite returnHomeSprite;
        public Sprite restartSprite;
        public Sprite exitDoorSprite;
        public Sprite kingdomCelebrationEmblemSprite;
    }
}
