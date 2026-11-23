using System;
using System.Collections.Generic;
using Forms = System.Windows.Forms;

namespace SnowDesk
{
    internal sealed class DesktopTheme
    {
        internal static readonly DesktopTheme Winter = new DesktopTheme(
            "winter", "Kış", "Pencerelerin üzerinde biriken kar ve kış süsleri.",
            display => new SnowField(display), () => new ScenePreview(viewport => new SnowField(viewport)));

        internal static readonly DesktopTheme Summer = new DesktopTheme(
            "summer", "Yaz", "Yaz sağanağı, su birikintileri ve yaz süsleri.",
            display => new SummerScene(display), () => new ScenePreview(viewport => new SummerScene(viewport)));

        internal static readonly DesktopTheme Autumn = new DesktopTheme(
            "autumn", "Sonbahar", "Süzülen yapraklar ve sonbahar süsleri.",
            display => new SeasonScene(display, Season.Autumn),
            () => new ScenePreview(viewport => new SeasonScene(viewport, Season.Autumn)));

        internal static readonly DesktopTheme Spring = new DesktopTheme(
            "spring", "İlkbahar", "Çiçek yaprakları ve açan bir bahçe.",
            display => new SeasonScene(display, Season.Spring),
            () => new ScenePreview(viewport => new SeasonScene(viewport, Season.Spring)));

        internal static readonly DesktopTheme Space = new DesktopTheme(
            "space", "Uzay", "Hilalli gezegen, kayan yıldızlar ve uydular.",
            display => new SpaceScene(display), () => new ScenePreview(viewport => new SpaceScene(viewport, true), true));

        internal static readonly DesktopTheme Factory = new DesktopTheme(
            "factory", "Fabrika", "İşlemci, disk ve ağ trafiğine tepki veren küçük bir fabrika.",
            display => new FactoryScene(display), () => new ScenePreview(viewport => new FactoryScene(viewport, true), false, false));

        internal static readonly IReadOnlyList<DesktopTheme> All = Array.AsReadOnly(new[] { Winter, Spring, Summer, Autumn, Space, Factory });

        internal readonly string Id;
        private readonly string name;
        private readonly string description;
        internal string Name { get { return UiText.Get(name); } }
        internal string Description { get { return UiText.Get(description); } }
        internal readonly Func<ThemePreview> CreatePreview;
        internal readonly Func<Forms.Screen, DesktopScene> CreateScene;

        private DesktopTheme(string id, string name, string description,
            Func<Forms.Screen, DesktopScene> createScene, Func<ThemePreview> createPreview = null)
        {
            Id = id;
            this.name = name;
            this.description = description;
            CreateScene = createScene;
            CreatePreview = createPreview;
        }

        internal static DesktopTheme FromId(string id)
        {
            foreach (DesktopTheme theme in All)
                if (string.Equals(theme.Id, id, StringComparison.Ordinal)) return theme;
            return Winter;
        }

        public override string ToString() { return Name; }
    }

    internal interface DesktopScene : IDisposable
    {
        bool UsesWindowGeometry(Settings settings);
        void UpdateLedges(List<Desktop.WindowBounds> windows);
        void ResetPointer();
        void Advance(double seconds, Settings settings, Desktop.Point pointer);
        void Draw(Canvas drawing);
    }
}
