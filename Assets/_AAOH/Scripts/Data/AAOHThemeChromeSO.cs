using UnityEngine;

namespace AAOH.Data
{
    /// <summary>
    /// Immutable runtime reference bundle of AAOH's dark-fantasy UI chrome sprites stored under
    /// Resources/AAOH/UI/AAOHThemeChrome.asset so code-built runtime overlays (such as NetLobbyOverlay)
    /// use the exact same theme assets on mobile (Android/iOS) and desktop without UnityEditor APIs.
    /// </summary>
    public sealed class AAOHThemeChromeSO : ScriptableObject
    {
        public const string ResourcesLoadPath = "AAOH/UI/AAOHThemeChrome";

        public Sprite obsidianPanelFrame;
        public Sprite detailCardFrame;
        public Sprite topBadgeBacking;
        public Sprite diamondButtonFrame;
        public Sprite starCrestMedallion;
        public Sprite btnRoyalPrimary;
        public Sprite btnRoyalSecondary;
        public Sprite btnRoyalSlate;
        public Sprite btnEmeraldRunic;
        public Sprite btnOrangeChamfer;
        public Sprite crownDualIcon;
        public Sprite swordsIcon;
        public Sprite gearIcon;
        public Sprite signalIcon;
    }
}
