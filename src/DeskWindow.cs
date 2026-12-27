using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SnowDesk
{
    internal sealed class DeskWindow : Form
    {
        private static readonly int[] Rates = { 20, 30, 60 };
        private readonly Program app;
        private readonly DeskThemePreview themePreview;
        private readonly DeskCard hero;
        private readonly Settings settings;
        private readonly List<Action> updateChecks = new List<Action>();
        private readonly DeskSelect themes, density, rate, effects;
        private readonly List<DeskSelect> densitySelects = new List<DeskSelect>();
        private readonly Dictionary<DesktopTheme, Control> themeCards = new Dictionary<DesktopTheme, Control>();
        private readonly Label intro, status, themeDetail, frameRate;
        private readonly Button pause;
        private readonly Control actionsCard;
        private readonly TableLayoutPanel themePage, rulesPage, themeColumn;
        private readonly FlowLayoutPanel screenList;
        private string screenLayout;
        private DesktopTheme actionTheme;
        private readonly Image logo;
        private bool syncing;
        private bool foreground;

        internal DeskWindow(Program app, Icon icon)
        {
            SuspendLayout();
            this.app = app;
            settings = app.Preferences;
            Text = "Starlit Desk";
            Icon = icon;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            Font = new Font("Segoe UI", 10f);
            BackColor = DeskStyle.Background;
            ForeColor = DeskStyle.Text;
            ClientSize = new Size(924, Math.Min(804, Math.Max(440, Screen.PrimaryScreen.WorkingArea.Height - 80)));
            MinimumSize = new Size(770, 465);
            FormClosing += KeepInTray;

            var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            scroll.SuspendLayout();
            DeskStyle.DarkScrollbars(scroll);
            themePage = DeskStyle.Flow(1);
            rulesPage = DeskStyle.Flow(1);
            themePage.Padding = rulesPage.Padding = new Padding(22, 0, 22, 8);
            rulesPage.Visible = false;
            Controls.Add(scroll);
            scroll.Controls.Add(themePage);
            scroll.Controls.Add(rulesPage);

            using (Stream stream = typeof(DeskWindow).Assembly.GetManifestResourceStream("StarlitDesk.Logo"))
            using (var bitmap = new Bitmap(stream))
                logo = new Bitmap(bitmap);

            var header = DeskStyle.Flow(3);
            header.Padding = new Padding(22, 14, 22, 14);
            header.ColumnStyles[2] = new ColumnStyle(SizeType.AutoSize);
            header.ColumnStyles[0] = new ColumnStyle(SizeType.Absolute, 59);
            header.Controls.Add(new PictureBox
            {
                Image = logo, SizeMode = PictureBoxSizeMode.Zoom, Size = new Size(44, 44),
                Margin = new Padding(0, 3, 0, 0)
            }, 0, 0);
            var brand = DeskStyle.Flow(1);
            brand.Controls.Add(DeskStyle.Title("Starlit Desk", 20));
            brand.Controls.Add(DeskStyle.Copy(UiText.Get("Windows masaüstü efektleri")));
            header.Controls.Add(brand, 1, 0);
            var pages = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Anchor = AnchorStyles.Right };
            var themesTab = DeskStyle.Tab(UiText.Get("Temalar"));
            var rulesTab = DeskStyle.Tab(UiText.Get("Ekranlar ve kurallar"));
            themesTab.Checked = true;
            pages.Controls.Add(themesTab);
            pages.Controls.Add(rulesTab);
            header.Controls.Add(pages, 2, 0);
            Controls.Add(header);
            rulesTab.CheckedChanged += delegate
            {
                scroll.SuspendLayout();
                scroll.AutoScrollPosition = Point.Empty;
                themePage.Visible = !rulesTab.Checked;
                rulesPage.Visible = rulesTab.Checked;
                scroll.ResumeLayout(true);
                UpdateRateLabel();
                UpdatePreview();
            };

            hero = new DeskCard(true) { Dock = DockStyle.Top, Height = 152 };
            themePage.Controls.Add(hero);
            var heroGrid = DeskStyle.Flow(3);
            heroGrid.AutoSize = false;
            heroGrid.BackColor = Color.Transparent;
            heroGrid.Dock = DockStyle.Fill;
            heroGrid.ColumnStyles[0] = new ColumnStyle(SizeType.Percent, 35);
            heroGrid.ColumnStyles[1] = new ColumnStyle(SizeType.Percent, 65);
            heroGrid.ColumnStyles[2] = new ColumnStyle(SizeType.AutoSize);
            heroGrid.RowCount = 1;
            heroGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            hero.Controls.Add(heroGrid);
            var heroCopy = DeskStyle.Flow(1);
            heroCopy.Anchor = AnchorStyles.Left;
            heroCopy.Dock = DockStyle.None;
            heroCopy.Controls.Add(DeskStyle.Copy(UiText.Get("Seçili tema")));
            intro = DeskStyle.Title("", 24);
            heroCopy.Controls.Add(intro);
            heroCopy.Controls.Add(status = DeskStyle.Copy(""));
            frameRate = DeskStyle.Copy("");
            frameRate.AutoSize = false;
            frameRate.Size = new Size(166, 20);
            frameRate.Margin = Padding.Empty;
            heroCopy.Controls.Add(frameRate);
            heroGrid.Controls.Add(heroCopy, 0, 0);
            themePreview = new DeskThemePreview();
            themePage.LocationChanged += (sender, e) => UpdatePreview();
            heroGrid.Controls.Add(themePreview, 1, 0);
            pause = DeskStyle.Button("", true);
            pause.Anchor = AnchorStyles.Right;
            pause.Click += (sender, e) => app.ToggleScene();
            heroGrid.Controls.Add(pause, 2, 0);

            var settingsRow = DeskStyle.Flow(2);
            settingsRow.ColumnStyles[0] = new ColumnStyle(SizeType.Percent, 42);
            settingsRow.ColumnStyles[1] = new ColumnStyle(SizeType.Percent, 58);
            themePage.Controls.Add(settingsRow);

            var general = DeskStyle.Card(UiText.Get("Tema ve performans"));
            general.Margin = new Padding(0, 0, 12, 12);
            settingsRow.Controls.Add(general, 0, 0);
            var options = (TableLayoutPanel)general.Controls[0];
            themes = AddSelect(options, UiText.Get("Masaüstü teması"), false);
            foreach (DesktopTheme theme in DesktopTheme.All) themes.Items.Add(theme);
            themes.SelectedIndexChanged += (sender, e) =>
            {
                if (!syncing && themes.SelectedItem is DesktopTheme)
                    app.SelectTheme((DesktopTheme)themes.SelectedItem);
            };
            themeDetail = DeskStyle.Copy("");
            themeDetail.Dock = DockStyle.Top;
            themeDetail.MinimumSize = new Size(0, 38);
            themeDetail.Margin = new Padding(0, 0, 0, 4);
            options.Controls.Add(themeDetail);

            rate = AddSelect(options, UiText.Get("Kare hızı"), false,
                UiText.Get("Ekonomik · 20 FPS"), UiText.Get("Dengeli · 30 FPS"), UiText.Get("Akıcı · 60 FPS"));
            rate.SelectedIndexChanged += delegate
            {
                if (syncing || rate.SelectedIndex < 0) return;
                app.SetFrameRate(Rates[rate.SelectedIndex]);
                app.SaveSettings();
            };
            // Same gap as between the other field groups, so the language caption does not hug the toggle.
            AddCheck(options, UiText.Get("Windows ile başlat"), Program.HasStartup, value => app.ToggleStartup(), false)
                .Margin = new Padding(0, 1, 0, 12);
            AddLanguageChoice(options);

            // Each theme brings its own settings card into the same column; only the selected one is visible.
            themeColumn = DeskStyle.Flow(1);
            settingsRow.Controls.Add(themeColumn, 1, 0);
            var winter = DeskStyle.Card(UiText.Get("Kar ve süslemeler"));
            themeCards.Add(DesktopTheme.Winter, winter);
            themeCards.Add(DesktopTheme.Spring, BuildThemeCard(UiText.Get("Çiçekler ve bahar süsleri"), UiText.Get("Taç yaprağı sıklığı"),
                new[] { UiText.Get("Seyrek"), UiText.Get("Orta"), UiText.Get("Bolca") },
                UiText.Get("Kenarda biriktir"), UiText.Get("İmleçle savur"), extras =>
                {
                    AddSpring(extras, UiText.Get("Çiçek bahçesi"), SpringEffect.Garden);
                    AddSpring(extras, UiText.Get("Kelebekler"), SpringEffect.Butterflies);
                    AddSpring(extras, UiText.Get("Arılar"), SpringEffect.Bees);
                    AddSpring(extras, UiText.Get("Çiçek sulayan bahçıvan"), SpringEffect.Gardener);
                    AddSpring(extras, UiText.Get("Kırlangıçlar"), SpringEffect.Birds);
                    AddSpring(extras, UiText.Get("Sakura ağacı ve kovan"), SpringEffect.Tree);
                    AddSpring(extras, UiText.Get("Kovanı ezen araba"), SpringEffect.Car);
                    AddSpring(extras, UiText.Get("Arıcı"), SpringEffect.Beekeeper);
                }));
            themeCards.Add(DesktopTheme.Summer, BuildThemeCard(UiText.Get("Yağmur ve yaz süsleri"), UiText.Get("Yağmur yoğunluğu"),
                new[] { UiText.Get("Çisenti"), UiText.Get("Sağanak"), UiText.Get("Şiddetli") },
                UiText.Get("Kenarda biriktir"), UiText.Get("İmleçle savur"), extras =>
                {
                    AddSummer(extras, UiText.Get("Simitli güneşlenen kız"), SummerEffect.Bather);
                    AddSummer(extras, UiText.Get("Yağmurda koşan adam"), SummerEffect.Runner);
                    AddSummer(extras, UiText.Get("Su pompası"), SummerEffect.Pump);
                    AddSummer(extras, UiText.Get("Nilüfer ve kurbağa"), SummerEffect.Pond);
                    AddSummer(extras, UiText.Get("Lastik ördek"), SummerEffect.Duck);
                    AddSummer(extras, UiText.Get("Gökkuşağı ve güneş"), SummerEffect.Rainbow);
                }));
            themeCards.Add(DesktopTheme.Autumn, BuildThemeCard(UiText.Get("Yapraklar ve sonbahar süsleri"), UiText.Get("Yaprak yoğunluğu"),
                new[] { UiText.Get("Seyrek"), UiText.Get("Orta"), UiText.Get("Yoğun") },
                UiText.Get("Kenarda biriktir"), UiText.Get("İmleçle savur"), extras =>
                {
                    AddAutumn(extras, UiText.Get("Yaprak toplayan tırmıkçı"), AutumnEffect.Raker);
                    AddAutumn(extras, UiText.Get("Yığına atlayan çocuk"), AutumnEffect.Kid);
                    AddAutumn(extras, UiText.Get("Sonbahar ağacı"), AutumnEffect.Tree);
                    AddAutumn(extras, UiText.Get("Palamut kaçıran sincap"), AutumnEffect.Squirrel);
                    AddAutumn(extras, UiText.Get("Ara sıra fırtına"), AutumnEffect.Gale);
                    AddAutumn(extras, UiText.Get("Çöpçü"), AutumnEffect.Sweeper);
                }));
            themeCards.Add(DesktopTheme.Space, BuildSpaceCard());
            themeCards.Add(DesktopTheme.Factory, BuildFactoryCard());
            // Cards grow with their list of pieces; the row keeps both columns the same height.
            general.Dock = themeColumn.Dock = DockStyle.Fill;
            foreach (Control card in themeCards.Values)
            {
                themeColumn.Controls.Add(card);
                card.Dock = DockStyle.Fill;
            }
            var winterBody = (TableLayoutPanel)winter.Controls[0];
            // The general settings column is taller than the winter controls.
            // Let the two columns use the remaining height below the heading.
            var winterGrid = DeskStyle.Flow(2);
            winterGrid.Dock = DockStyle.Fill;
            winterGrid.AutoSize = false;
            winterGrid.ColumnStyles[0] = new ColumnStyle(SizeType.Percent, 46);
            winterGrid.ColumnStyles[1] = new ColumnStyle(SizeType.Percent, 54);
            winterBody.Controls.Add(winterGrid);
            var snow = DeskStyle.Flow(1);
            snow.Margin = new Padding(0, 0, 10, 0);
            winterGrid.Controls.Add(snow, 0, 0);
            density = AddSelect(snow, UiText.Get("Kar yoğunluğu"), true, UiText.Get("Hafif"), UiText.Get("Orta"), UiText.Get("Yoğun"));
            density.SelectedIndexChanged += delegate
            {
                if (syncing || density.SelectedIndex < 0) return;
                settings.Density = density.SelectedIndex;
                app.SaveSettings();
            };
            AddCheck(snow, UiText.Get("Kenarlarda kar"), () => settings.WindowLedges, app.SetWindowLedges, false);
            AddCheck(snow, UiText.Get("İmleçle savur"), () => settings.CursorSweep, value => settings.CursorSweep = value);
            AddCheck(snow, UiText.Get("Rüzgâr"), () => settings.Wind, value => settings.Wind = value);
            snow.Controls.Add(DeskStyle.Copy(UiText.Get("Yerdeki karı aynı noktaya süpürerek kardan adam yap.")));

            var decorations = DeskStyle.Flow(1);
            winterGrid.Controls.Add(decorations, 1, 0);
            decorations.Controls.Add(DeskStyle.Copy(UiText.Get("Süslemeler")));
            AddDecoration(decorations, UiText.Get("Yılbaşı ağaçları"), Effect.Trees);
            AddDecoration(decorations, UiText.Get("Noel Baba'nın kızağı"), Effect.Sleigh);
            AddDecoration(decorations, UiText.Get("Yürüyen Noel Baba"), Effect.Santa);
            AddDecoration(decorations, UiText.Get("Kar küreme aracı"), Effect.Plow);
            AddDecoration(decorations, UiText.Get("Teleferik"), Effect.Gondola);
            AddCheck(decorations, UiText.Get("Buz sarkıtları"), () => settings.Icicles, value => settings.Icicles = value);

            rulesPage.Controls.Add(BuildAtmosphereCard());
            var screenCard = DeskStyle.Card(UiText.Get("Ekran profilleri"));

            rulesPage.Controls.Add(screenCard);
            var screenBody = (TableLayoutPanel)screenCard.Controls[0];
            screenBody.Controls.Add(DeskStyle.Copy(UiText.Get("Her ekran için temayı ve yoğunluğu ayrı seçebilirsin.")));
            screenList = new FlowLayoutPanel
            {
                AutoSize = true, Dock = DockStyle.Top, BackColor = DeskStyle.Surface, Margin = new Padding(0, 4, 0, 0),
                FlowDirection = FlowDirection.TopDown, WrapContents = false
            };
            screenBody.Controls.Add(screenList);

            actionsCard = DeskStyle.Card(UiText.Get("Efekt başlat"));
            themePage.Controls.Add(actionsCard);

            var actionBody = (TableLayoutPanel)actionsCard.Controls[0];
            var actionRow = DeskStyle.Flow(2);
            actionRow.ColumnStyles[0] = new ColumnStyle(SizeType.Percent, 100);
            actionRow.ColumnStyles[1] = new ColumnStyle(SizeType.AutoSize);
            actionBody.Controls.Add(actionRow);
            effects = DeskStyle.Select(UiText.Get("Başlatılacak efekt"));
            effects.Margin = new Padding(0, 1, 10, 0);
            actionRow.Controls.Add(effects, 0, 0);
            var play = DeskStyle.Button(UiText.Get("Uygula"), false);
            play.Click += (sender, e) =>
            {
                if (effects.SelectedItem is SnowAction) app.RunSnowAction((SnowAction)effects.SelectedItem);
                else if (effects.SelectedItem is SummerAction) app.RunSummerAction((SummerAction)effects.SelectedItem);
                else if (effects.SelectedItem is SeasonAction) app.RunSeasonAction((SeasonAction)effects.SelectedItem);
                else if (effects.SelectedItem is SpaceAction) app.RunSpaceAction((SpaceAction)effects.SelectedItem);
            };
            actionRow.Controls.Add(play, 1, 0);

            Sync();
            FinishLayout(this);
        }

        private static void FinishLayout(Control root)
        {
            foreach (Control child in root.Controls) FinishLayout(child);
            if (root is Panel || root is DeskWindow) root.ResumeLayout(false);
        }

        internal void Sync()
        {
            if (syncing) return;
            syncing = true;
            DesktopTheme selected = settings.ThemeFor("", DateTime.Today);
            bool switching = actionTheme != selected;
            if (switching) { themePage.SuspendLayout(); themeColumn.SuspendLayout(); }
            try
            {
                themes.SelectedItem = selected;
                themeDetail.Text = selected.Description;
                intro.Text = selected.Name;
                status.Text = UiText.Get(app.IsRunning
                    ? (app.BatteryProfileActive ? "●  Pil tasarrufu" : "●  Efekt açık")
                    : "○  Efekt duraklatıldı");
                UpdateRateLabel();
                pause.Text = app.IsRunning ? UiText.Get("Duraklat") : UiText.Get("Devam et");
                UpdatePreview();
                density.SelectedIndex = settings.Density;
                foreach (DeskSelect select in densitySelects) select.SelectedIndex = settings.Density;
                rate.SelectedIndex = Array.IndexOf(Rates, settings.Rate);
                if (switching)
                {
                    foreach (var pair in themeCards) pair.Value.Visible = pair.Key == selected;
                    actionsCard.Visible = selected != DesktopTheme.Factory;
                    actionTheme = selected;
                    effects.Items.Clear();
                    effects.SelectedIndex = -1;
                    if (selected == DesktopTheme.Summer) effects.Items.AddRange(SummerAction.All);
                    else if (selected == DesktopTheme.Autumn) effects.Items.AddRange(SeasonAction.Autumn);
                    else if (selected == DesktopTheme.Spring) effects.Items.AddRange(SeasonAction.Spring);
                    else if (selected == DesktopTheme.Space) effects.Items.AddRange(SpaceAction.All);
                    else if (selected != DesktopTheme.Factory) effects.Items.AddRange(SnowAction.All);
                    if (effects.Items.Count > 0) effects.SelectedIndex = 0;
                }
                foreach (Action update in updateChecks) update();
                SyncScreens();
            }
            finally
            {
                if (switching)
                {
                    themeColumn.ResumeLayout(true);
                    themePage.ResumeLayout(true);
                }
                syncing = false;
            }
        }

        /// <summary>Rebuilds the display switches when monitors change and ticks the ones showing the effect.</summary>
        private void SyncScreens()
        {
            Screen[] screens = Screen.AllScreens;
            string layout = string.Join("|", Array.ConvertAll(screens, item => item.DeviceName + item.Bounds + item.Primary));
            if (layout != screenLayout)
            {
                screenLayout = layout;
                while (screenList.Controls.Count != 0) screenList.Controls[0].Dispose();
                foreach (Screen screen in screens)
                {
                    string device = screen.DeviceName;
                    CheckBox check = DeskStyle.Toggle(Program.ScreenLabel(screen));
                    check.Tag = device;
                    check.Margin = new Padding(0, 1, 10, 1);
                    check.CheckedChanged += delegate
                    {
                        if (!syncing) app.SetScreenShown(device, check.Checked);
                    };
                    var row = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
                    check.Dock = DockStyle.None;
                    check.AutoSize = false;
                    // Wide enough for "Display 1 · 2560×1440 · main display" without wrapping.
                    check.Size = new Size(300, 32);
                    row.Controls.Add(check);
                    var scene = DeskStyle.Select(UiText.Get("Ekranın teması"));
                    scene.Width = 132;
                    scene.Margin = new Padding(0, 0, 8, 0);
                    scene.Items.Add(UiText.Get("Genel tema"));
                    foreach (DesktopTheme theme in DesktopTheme.All) scene.Items.Add(theme);
                    DesktopTheme storedTheme;
                    scene.SelectedItem = settings.ScreenThemes.TryGetValue(device, out storedTheme) ? (object)storedTheme : UiText.Get("Genel tema");
                    scene.SelectedIndexChanged += delegate { if (!syncing) app.SetScreenTheme(device, scene.SelectedItem as DesktopTheme); };
                    row.Controls.Add(scene);
                    var amount = DeskStyle.Select(UiText.Get("Ekranın efekt yoğunluğu"));
                    amount.Width = 150;
                    amount.Items.AddRange(new[] { UiText.Get("Genel yoğunluk"), UiText.Get("Hafif"), UiText.Get("Orta"), UiText.Get("Yoğun") });
                    int overrideDensity;
                    amount.SelectedIndex = settings.ScreenDensities.TryGetValue(device, out overrideDensity) ? overrideDensity + 1 : 0;
                    amount.SelectedIndexChanged += delegate { if (!syncing) app.SetScreenDensity(device, amount.SelectedIndex - 1); };
                    row.Controls.Add(amount);
                    screenList.Controls.Add(row);
                }
            }
            foreach (Control row in screenList.Controls)
            {
                var check = (CheckBox)row.Controls[0];
                check.Checked = settings.ShowsOn((string)check.Tag);
            }
        }

        private Control BuildAtmosphereCard()
        {
            var card = DeskStyle.Card(UiText.Get("Atmosfer ve uygulama kuralları"));

            var grid = DeskStyle.Flow(2);
            ((TableLayoutPanel)card.Controls[0]).Controls.Add(grid);
            var weather = DeskStyle.Flow(1);
            weather.Margin = new Padding(0, 0, 12, 0);
            var preferences = DeskStyle.Flow(1);
            grid.Controls.Add(weather, 0, 0);
            grid.Controls.Add(preferences, 1, 0);
            AddPreference(weather, UiText.Get("Yüzeylerde birikim"), () => settings.Accumulation, v => settings.Accumulation = v,
                UiText.Get("Kapalı"), UiText.Get("Hafif"), UiText.Get("Dengeli"), UiText.Get("Belirgin"));
            AddPreference(weather, UiText.Get("Erime ve kuruma"), () => settings.Melt, v => settings.Melt = v,
                UiText.Get("Yavaş"), UiText.Get("Dengeli"), UiText.Get("Hızlı"));
            AddPreference(weather, UiText.Get("Mevsim takvimi"), () => settings.CalendarMode, v => settings.CalendarMode = v,
                UiText.Get("Elle seç"), UiText.Get("Otomatik · Kuzey"), UiText.Get("Otomatik · Güney"));
            AddCheck(preferences, UiText.Get("Sakin sahne"), () => settings.QuietScene, v => settings.QuietScene = v);
            AddCheck(preferences, UiText.Get("Masaüstü simgelerinde birikim"), () => settings.IconDust, v => settings.IconDust = v);
            AddCheck(preferences, UiText.Get("Pilde tasarruf"), () => settings.BatterySaver, v => settings.BatterySaver = v);
            var pauseRule = RuleInput(preferences, UiText.Get("Efekti durduracak uygulamalar"), settings.PausedApps);
            var quietRule = RuleInput(preferences, UiText.Get("Efekti azaltacak uygulamalar"), settings.QuietApps);
            preferences.Controls.Add(DeskStyle.Copy(UiText.Get(".exe adlarını noktalı virgülle ayır.")));
            var apply = DeskStyle.Button(UiText.Get("Kuralları kaydet"), false);
            apply.Margin = new Padding(0, 4, 0, 0);
            apply.Click += delegate
            {
                settings.PausedApps = Settings.AppList(pauseRule.Text);
                settings.QuietApps = Settings.AppList(quietRule.Text);
                app.SaveSettings();
            };
            preferences.Controls.Add(apply);
            return card;
        }

        private static TextBox RuleInput(TableLayoutPanel panel, string label, string value)
        {
            panel.Controls.Add(DeskStyle.Copy(label));
            var input = new TextBox
            {
                Text = value.Replace("|", "; "), AccessibleName = label, Dock = DockStyle.Top,
                BackColor = DeskStyle.Input, ForeColor = DeskStyle.Text, BorderStyle = BorderStyle.None
            };
            var frame = new Panel { Height = 28, Dock = DockStyle.Top, BackColor = DeskStyle.Input,
                Padding = new Padding(8, 5, 8, 0), Margin = new Padding(0, 2, 0, 4) };
            frame.Controls.Add(input);
            frame.Paint += (sender, e) =>
            {
                using (var outline = new Pen(input.Focused ? DeskStyle.Accent : DeskStyle.Border))
                    e.Graphics.DrawRectangle(outline, 0, 0, frame.Width - 1, frame.Height - 1);
            };
            input.GotFocus += (sender, e) => frame.Invalidate();
            input.LostFocus += (sender, e) => frame.Invalidate();
            panel.Controls.Add(frame);
            return input;
        }

        private void AddPreference(TableLayoutPanel panel, string title, Func<int> read, Action<int> write,
            params object[] values)
        {
            var select = AddSelect(panel, title, true, values);
            select.SelectedIndexChanged += delegate
            {
                if (syncing || select.SelectedIndex < 0) return;
                write(select.SelectedIndex);
                app.SaveSettings();
            };
            updateChecks.Add(() => select.SelectedIndex = read());
        }

        private double sampleStart;
        private int frames;

        internal void UpdateRateLabel()
        {
            frames = 0;
            frameRate.Text = app.IsRunning ? UiText.Get("Hedef") + "  " + (app.BatteryProfileActive ? 20 : settings.Rate) + " FPS" : "";
        }

        // Count completed desktop frames, not preview ticks or the number of monitors.
        internal void FramePresented(double now)
        {
            if (!foreground || !themePage.Visible || themePage.Top + hero.Bottom <= 0)
            {
                frames = 0;
                return;
            }
            if (frames == 0 || now < sampleStart) { sampleStart = now; frames = 1; return; }
            double interval = now - sampleStart;
            if (interval >= 1)
            {
                int fps = (int)Math.Round(frames / interval);
                frameRate.Text = fps + " FPS  ·  " + UiText.Get("Hedef") + " " + (app.BatteryProfileActive ? 20 : settings.Rate);
                sampleStart = now;
                frames = 0;
            }
            frames++;
        }

        private void UpdatePreview()
        {
            if (themePreview == null || themePreview.IsDisposed || Disposing) return;
            if (!Visible || !themePage.Visible || WindowState == FormWindowState.Minimized)
            {
                themePreview.ReleasePreview();
                return;
            }
            bool visible = themePage.Top + hero.Bottom > 0;
            themePreview.SetPreview(settings.ForScreen("", app.BatteryProfileActive),
                foreground && visible && app.IsRunning, app.BatteryProfileActive);
        }

        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            foreground = true;
            UpdatePreview();
            app.DashboardChanged();
        }

        protected override void OnDeactivate(EventArgs e)
        {
            foreground = false;
            UpdateRateLabel();
            UpdatePreview();
            app.DashboardChanged();
            base.OnDeactivate(e);
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            UpdatePreview();
            app.DashboardChanged();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdatePreview();
            app.DashboardChanged();
        }

        protected override void OnMove(EventArgs e)
        {
            base.OnMove(e);
            app.DashboardChanged();
        }

        protected override void WndProc(ref Message message)
        {
            base.WndProc(ref message);
            const int SettingChange = 0x001A;
            if (message.Msg == SettingChange) UpdatePreview();
        }

        private static DeskSelect AddSelect(TableLayoutPanel panel, string title, bool compact, params object[] choices)
        {
            panel.Controls.Add(DeskStyle.Copy(title));
            DeskSelect select = DeskStyle.Select(title);
            select.Margin = new Padding(0, 4, 0, compact ? 6 : 8);
            select.Items.AddRange(choices);
            panel.Controls.Add(select);
            return select;
        }

        private void AddLanguageChoice(TableLayoutPanel panel)
        {
            string caption = UiText.Get("Dil / Language");
            var language = AddSelect(panel, caption, true, "Türkçe", "English");
            language.SelectedIndex = settings.EnglishUi ? 1 : 0;
            language.SelectedIndexChanged += delegate
            {
                if (language.SelectedIndex < 0) return;
                bool english = language.SelectedIndex == 1;
                if (english == settings.EnglishUi) return;
                settings.EnglishUi = english;
                if (!app.SaveSettings())
                {
                    settings.EnglishUi = !english;
                    language.SelectedIndex = settings.EnglishUi ? 1 : 0;
                    return;
                }
                DeskNotice.Show(this, UiText.Get("Dil bir sonraki açılışta değişecek."), caption);
            };
        }

        private CheckBox AddCheck(TableLayoutPanel panel, string title, Func<bool> read, Action<bool> change, bool save = true)
        {
            CheckBox check = DeskStyle.Toggle(title);
            check.CheckedChanged += delegate
            {
                if (syncing) return;
                change(check.Checked);
                if (save) app.SaveSettings();
            };
            updateChecks.Add(() => check.Checked = read());
            panel.Controls.Add(check);
            return check;
        }

        /// <summary>
        /// Settings card of a theme: density, window pile, optional cursor sweep and wind on the left, the
        /// theme's own pieces (filled by <paramref name="extras"/>) on the right.
        /// </summary>
        private Control BuildThemeCard(string title, string densityTitle, string[] densities, string ledgeTitle,
            string sweepTitle, Action<TableLayoutPanel> extras)
        {
            var card = DeskStyle.Card(title);
            var grid = DeskStyle.Flow(2);
            grid.ColumnStyles[0] = new ColumnStyle(SizeType.Percent, 46);
            grid.ColumnStyles[1] = new ColumnStyle(SizeType.Percent, 54);
            ((TableLayoutPanel)card.Controls[0]).Controls.Add(grid);
            var weather = DeskStyle.Flow(1);
            weather.Margin = new Padding(0, 0, 10, 0);
            grid.Controls.Add(weather, 0, 0);
            DeskSelect select = AddSelect(weather, densityTitle, true, densities);
            select.SelectedIndexChanged += delegate
            {
                if (syncing || select.SelectedIndex < 0) return;
                settings.Density = select.SelectedIndex;
                app.SaveSettings();
            };
            densitySelects.Add(select);
            AddCheck(weather, ledgeTitle, () => settings.WindowLedges, app.SetWindowLedges, false);
            if (sweepTitle != null) AddCheck(weather, sweepTitle, () => settings.CursorSweep, value => settings.CursorSweep = value);
            AddCheck(weather, UiText.Get("Rüzgâr"), () => settings.Wind, value => settings.Wind = value);

            var pieces = DeskStyle.Flow(1);
            grid.Controls.Add(pieces, 1, 0);
            pieces.Controls.Add(DeskStyle.Copy(UiText.Get("Süslemeler")));
            extras(pieces);
            return card;
        }

        private Control BuildSpaceCard()
        {
            var card = DeskStyle.Card(UiText.Get("Uzay görünümü"));
            var grid = DeskStyle.Flow(2);
            ((TableLayoutPanel)card.Controls[0]).Controls.Add(grid);
            var sky = DeskStyle.Flow(1);
            sky.Margin = new Padding(0, 0, 10, 0);
            var details = DeskStyle.Flow(1);
            grid.Controls.Add(sky, 0, 0);
            grid.Controls.Add(details, 1, 0);
            AddPreference(sky, UiText.Get("Gökyüzü"), () => settings.SpaceLook, v => settings.SpaceLook = v, UiText.Get("Yörünge"), UiText.Get("Derin Uzay"));
            AddPreference(sky, UiText.Get("Yıldız yoğunluğu"), () => settings.Density, v => settings.Density = v,
                UiText.Get("Seyrek"), UiText.Get("Orta"), UiText.Get("Yoğun"));
            // The window mask is rebuilt on the next geometry read, so ask for one right away.
            AddCheck(sky, UiText.Get("Pencere arkasında"), () => settings.SpaceOcclusion, v =>
            {
                settings.SpaceOcclusion = v;
                app.DashboardChanged();
            });
            details.Controls.Add(DeskStyle.Copy(UiText.Get("Süslemeler")));
            AddCheck(sky, UiText.Get("İmleçle savur"), () => settings.CursorSweep, v => settings.CursorSweep = v);
            AddSpace(details, UiText.Get("Hilalli gezegen"), SpaceEffect.Planet);
            AddSpace(details, UiText.Get("Uydu geçişi"), SpaceEffect.Satellite);
            AddSpace(details, UiText.Get("Seyrek meteorlar"), SpaceEffect.Meteors);
            AddSpace(details, UiText.Get("Gezegen aurorası"), SpaceEffect.Aurora);
            AddSpace(details, UiText.Get("Kozmik toz"), SpaceEffect.Dust);
            AddSpace(details, UiText.Get("Samanyolu yıldız tozu"), SpaceEffect.MilkyWay);
            AddSpace(details, UiText.Get("Süpernova"), SpaceEffect.Supernova);
            AddSpace(details, UiText.Get("Halkalı gezegen geçişi"), SpaceEffect.Giant);
            AddSpace(details, UiText.Get("Asteroit çarpışması"), SpaceEffect.Collision);
            AddSpace(details, UiText.Get("Kuyruklu yıldız"), SpaceEffect.Comet);
            AddSpace(details, UiText.Get("Astronot"), SpaceEffect.Astronaut);
            return card;
        }

        private static Control BuildFactoryCard()
        {
            var card = DeskStyle.Card(UiText.Get("Fabrikadaki makineler"));
            var body = (TableLayoutPanel)card.Controls[0];
            var items = new[]
            {
                UiText.Get("CPU yükü arttıkça türbinler hızlanır."),
                UiText.Get("Disk okuma ve yazması bandı hareket ettirir."),
                UiText.Get("Ağdan veri geçerken kargo vagonları çalışır."),
                UiText.Get("Masaüstünde bir makineye tıklayarak anlık değeri gör."),
                UiText.Get("Ekran boşta kaldığında fabrika yavaşlar."),
                UiText.Get("Panel önizlemesi örnek yükle çalışır.")
            };
            foreach (string item in items)
            {
                Label line = DeskStyle.Copy(item);
                line.Margin = new Padding(0, 4, 0, 4);
                body.Controls.Add(line);
            }
            return card;
        }

        private void AddSpace(TableLayoutPanel panel, string title, SpaceEffect effect)
        {
            AddCheck(panel, title, () => (settings.Space & effect) != 0, enabled =>
            {
                if (enabled) settings.Space |= effect;
                else settings.Space &= ~effect;
            });
        }

        private void AddAutumn(TableLayoutPanel panel, string title, AutumnEffect effect)
        {
            AddCheck(panel, title, () => (settings.Autumn & effect) != 0, enabled =>
            {
                if (enabled) settings.Autumn |= effect;
                else settings.Autumn &= ~effect;
            });
        }

        private void AddSpring(TableLayoutPanel panel, string title, SpringEffect effect)
        {
            AddCheck(panel, title, () => (settings.Spring & effect) != 0, enabled =>
            {
                if (enabled) settings.Spring |= effect;
                else settings.Spring &= ~effect;
            });
        }

        private void AddSummer(TableLayoutPanel panel, string title, SummerEffect effect)
        {
            AddCheck(panel, title, () => (settings.Summer & effect) != 0, enabled =>
            {
                if (enabled) settings.Summer |= effect;
                else settings.Summer &= ~effect;
            });
        }

        private void AddDecoration(TableLayoutPanel panel, string title, Effect effect)
        {
            AddCheck(panel, title, () => (settings.Effects & effect) != 0, enabled =>
            {
                if (enabled) settings.Effects |= effect;
                else settings.Effects &= ~effect;
            });
        }

        private void KeepInTray(object sender, FormClosingEventArgs e)
        {
            if (e.CloseReason != CloseReason.UserClosing) return;
            e.Cancel = true;
            Hide();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            DeskStyle.DarkFrame(this);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && logo != null) logo.Dispose();
            base.Dispose(disposing);
        }

    }
}
