using System;
using UnityEngine;
using UnityEngine.UI;

namespace MeuPequenoReino
{
    /// <summary>
    /// Reusable Left Page catalog slot for the Great Book of Projects.
    /// Renders state-appropriate manuscript illustrations (silhouette, unfinished sepia ink with
    /// progressive watercolor wash, or full color) plus non-verbal shape-redundant state cues.
    /// </summary>
    public sealed class GreatBookCatalogItemView : MonoBehaviour
    {
        public AccessibleButton button;
        public Image selectedBackdrop;
        public Image availableBorder;
        public Image silhouetteImage;
        public Image inkImage;
        public Image colorImage;
        public Image checkmarkBadge;
        public Image padlockBadge;
        public GameObject progressStripRoot;
        public Image[] miniProgressDots = Array.Empty<Image>();

        private Action<int> clicked;
        private int boundCatalogIndex = -1;
        private bool wired;

        public int BoundCatalogIndex => boundCatalogIndex;
        public GreatBookProjectStatus BoundStatus { get; private set; }
        public string BoundProjectId { get; private set; }

        public void Bind(
            GreatBookProjectEntry entry,
            int catalogIndex,
            Sprite colorSprite,
            Sprite inkSprite,
            Sprite silhouetteSprite,
            Sprite progressEmptySprite,
            Sprite progressFilledSprite,
            bool isSelected,
            Action<int> onClicked)
        {
            boundCatalogIndex = catalogIndex;
            BoundStatus = entry.Status;
            BoundProjectId = entry.ProjectId;
            clicked = onClicked;

            if (!wired && button != null)
            {
                button.onClick.AddListener(HandleClick);
                wired = true;
            }

            gameObject.SetActive(true);

            if (selectedBackdrop != null)
                selectedBackdrop.enabled = isSelected;

            if (availableBorder != null)
                availableBorder.enabled = entry.Status == GreatBookProjectStatus.Available || isSelected;

            ApplyIllustrationLayers(
                entry.Status,
                entry.CompletedUnits,
                entry.ProgressNormalized,
                colorSprite,
                inkSprite,
                silhouetteSprite,
                silhouetteImage,
                inkImage,
                colorImage);

            if (checkmarkBadge != null)
                checkmarkBadge.gameObject.SetActive(entry.Status == GreatBookProjectStatus.Completed);

            if (padlockBadge != null)
                padlockBadge.gameObject.SetActive(entry.Status == GreatBookProjectStatus.Locked);

            bool showProgress = entry.Status == GreatBookProjectStatus.InProgress && entry.RequiredUnits > 0;
            if (progressStripRoot != null)
                progressStripRoot.SetActive(showProgress);

            if (showProgress && miniProgressDots != null)
            {
                for (int i = 0; i < miniProgressDots.Length; i++)
                {
                    var dot = miniProgressDots[i];
                    if (dot == null)
                        continue;
                    bool used = i < entry.RequiredUnits;
                    dot.gameObject.SetActive(used);
                    if (!used)
                        continue;
                    bool filled = i < entry.CompletedUnits;
                    dot.sprite = filled ? progressFilledSprite : progressEmptySprite;
                    dot.color = Color.white;
                }
            }
        }

        public void Hide()
        {
            boundCatalogIndex = -1;
            BoundProjectId = null;
            gameObject.SetActive(false);
        }

        public static void ApplyIllustrationLayers(
            GreatBookProjectStatus status,
            int completedUnits,
            float progressNormalized,
            Sprite colorSprite,
            Sprite inkSprite,
            Sprite silhouetteSprite,
            Image silhouetteTarget,
            Image inkTarget,
            Image colorTarget)
        {
            bool showSil = status == GreatBookProjectStatus.Available || status == GreatBookProjectStatus.Locked;
            bool showInk = status == GreatBookProjectStatus.InProgress;
            bool showColor = status == GreatBookProjectStatus.Completed ||
                (status == GreatBookProjectStatus.InProgress && completedUnits > 0);

            if (silhouetteTarget != null)
            {
                silhouetteTarget.sprite = silhouetteSprite != null ? silhouetteSprite : colorSprite;
                silhouetteTarget.color = status == GreatBookProjectStatus.Locked
                    ? new Color(0.10f, 0.08f, 0.07f, 0.86f)
                    : Color.black;
                silhouetteTarget.preserveAspect = true;
                silhouetteTarget.enabled = showSil && silhouetteTarget.sprite != null;
            }

            if (inkTarget != null)
            {
                inkTarget.sprite = inkSprite != null ? inkSprite : colorSprite;
                inkTarget.color = Color.white;
                inkTarget.preserveAspect = true;
                inkTarget.enabled = showInk && inkTarget.sprite != null;
            }

            if (colorTarget != null)
            {
                colorTarget.sprite = colorSprite;
                colorTarget.preserveAspect = true;
                if (status == GreatBookProjectStatus.Completed)
                {
                    colorTarget.color = Color.white;
                    colorTarget.enabled = colorSprite != null;
                }
                else if (status == GreatBookProjectStatus.InProgress && completedUnits > 0 && colorSprite != null)
                {
                    // Gentle uniform medieval watercolor pigment wash representing abstract session progress
                    // without implying that any specific architectural component was built before another.
                    float washAlpha = Mathf.Lerp(0.18f, 0.80f, Mathf.Clamp01(progressNormalized));
                    colorTarget.color = new Color(1f, 1f, 1f, washAlpha);
                    colorTarget.enabled = true;
                }
                else
                {
                    colorTarget.enabled = false;
                }
            }
        }

        private void HandleClick()
        {
            if (boundCatalogIndex >= 0)
                clicked?.Invoke(boundCatalogIndex);
        }
    }
}
