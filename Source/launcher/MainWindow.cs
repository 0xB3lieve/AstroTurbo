// PlayroomNative launcher window: a sidebar with Play, Graphics, Controls, Advanced and About, the game's own art as the
// background, full screen (F11) and five languages (Strings.cs). License: GPL-2.0-only (see LICENSE).
//
// The background is read at run time from the player's own converted game (Output\anykyty\app0\sce_sys\pic1.png or
// pic0.png) or dump (sce_sys\pic*.png); no game art is part of this program or its package. Without it, a plain
// gradient is drawn.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace PlayroomNative
{
    // A double-buffered panel whose background may be transparent or translucent over the window's art.
    sealed class Pane : Panel
    {
        public Pane()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        }
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try { SetWindowTheme(Handle, "DarkMode_Explorer", null); } catch (Exception) { }   // a dark scrollbar, from Windows 10 1809 on
        }
        [System.Runtime.InteropServices.DllImport("uxtheme.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        static extern int SetWindowTheme(IntPtr window, string name, string parts);
    }

    sealed class MainWindow : Form
    {
        static readonly Color Accent = Color.FromArgb(0, 112, 243);
        static readonly Color AccentDark = Color.FromArgb(0, 84, 190);
        static readonly Color CardBack = Color.FromArgb(14, 22, 44);
        static readonly Color FieldBack = Color.FromArgb(28, 40, 72);
        static readonly Color Muted = Color.FromArgb(168, 184, 214);
        static readonly Color Good = Color.FromArgb(110, 220, 150);
        static readonly Color Bad = Color.FromArgb(255, 130, 120);
        const int SidebarWidth = 236;

        readonly Settings settings;
        Bitmap art, background;
        Rectangle windowedBounds;
        bool fullscreen, running, resizing;
        string currentPage = "home";
        readonly Dictionary<string, Control> pages = new Dictionary<string, Control>();
        readonly Dictionary<string, Button> navButtons = new Dictionary<string, Button>();
        ToolTip tips;
        Pane sidebar, card, home, dumpBoxPanel, padsPanel, trophiesPage;
        readonly Dictionary<int, Image> trophyIcons = new Dictionary<int, Image>();
        readonly Dictionary<int, Control> trophyRows = new Dictionary<int, Control>();
        Font rowTitleFont, rowFont;

        // Settings controls, rebuilt with the window when the language changes.
        TextBox dumpBox, gpu;
        Label status, homeTitle, homeSubtitle, gpuInfo, padsTitle, padsText;
        // Tips on the Play page: one every eight seconds, sliding in from the right; a click shows the next one.
        System.Windows.Forms.Timer tipTimer, tipSlide;
        int tipIndex, tipSlideStep;
        const int TipCount = 15;
        Button play, convert, savesButton, logsButton, prepareButton, folderButton, zarButton, fullscreenButton;
        ComboBox resolution, aspect, window, fps, timestep, present, upscaleType, dlssMode, renderScale, outputFilter, pipelines, language, overlay, speaker, microphone,
            touchKey, uiLanguage, memoryMode;
        CheckBox muteInBackground, hdr, stretch, touchpad, record, compileNotice, trophyNotice, mouseGyro, stickGyro, padAutoAssign, nativeRt, invertCameraX, invertCameraY;
        bool nativeRtAmd;   // the ray tracing box was drawn for an AMD card
        NumericUpDown sensitivity, gyroScale, tiltDegrees;
        TrackBar volumeSlider, padSpeakerSlider, triggerSlider, rumbleSlider, padHapticsSlider;

        static readonly string[][] Resolutions = {
            new[] { "auto", "res.auto" }, new[] { "1920x1080", "1920 x 1080" }, new[] { "2560x1440", "2560 x 1440" },
            new[] { "3840x2160", "3840 x 2160 (4K)" } };
        static readonly string[][] Aspects = {
            new[] { "16:9", "16:9" }, new[] { "16:10", "16:10" }, new[] { "21:9", "21:9" }, new[] { "21:10", "21:10" } };
        static readonly string[][] Windows = { new[] { "windowed", "win.windowed" }, new[] { "fullscreen", "win.fullscreen" }, new[] { "borderless", "win.borderless" } };
        static readonly string[][] FpsLimits = { new[] { "0", "fps.60" }, new[] { "120", "fps.120" }, new[] { "30", "fps.30" } };
        static readonly string[][] Timesteps = { new[] { "realtime", "ts.realtime" }, new[] { "fixed", "ts.fixed" } };
        static readonly string[][] PresentModes = { new[] { "Mailbox", "vsync.off" }, new[] { "Fifo", "vsync.on" }, new[] { "Immediate", "vsync.tear" } };
        static readonly string[][] UpscaleTypes = { new[] { "original", "up.original" }, new[] { "dlss", "NVIDIA DLSS" } };
        static readonly string[][] DlssModes = {
            new[] { "quality", "Quality" }, new[] { "balanced", "Balanced" }, new[] { "performance", "Performance" },
            new[] { "ultra-performance", "Ultra Performance" } };
        static readonly string[][] RenderScales = {
            new[] { "native", "rs.native" }, new[] { "quality", "rs.quality" }, new[] { "balanced", "rs.balanced" },
            new[] { "performance", "rs.performance" }, new[] { "ultra-performance", "rs.ultra" } };
        static readonly string[][] OutputFilters = { new[] { "off", "filter.off" }, new[] { "fsr", "filter.fsr" }, new[] { "cmaa2", "filter.cmaa2" }, new[] { "rcas", "filter.rcas" } };
        static readonly string[][] MemoryModes = { new[] { "auto", "a.memory.auto" }, new[] { "performance", "a.memory.performance" }, new[] { "saving", "a.memory.saving" } };
        static readonly string[][] PipelineModes = { new[] { "default", "a.shaders.default" }, new[] { "2", "a.shaders.fewer" }, new[] { "0", "a.shaders.wait" } };
        static readonly string[][] Languages = {
            new[] { "auto", "a.followWindows" }, new[] { "1", "English (US)" }, new[] { "18", "English (UK)" }, new[] { "5", "Italiano" },
            new[] { "2", "Français" }, new[] { "4", "Deutsch" }, new[] { "3", "Español" }, new[] { "20", "Español (Latinoamérica)" },
            new[] { "7", "Português (Portugal)" }, new[] { "17", "Português (Brasil)" }, new[] { "6", "Nederlands" }, new[] { "8", "Русский" },
            new[] { "16", "Polski" }, new[] { "0", "日本語" }, new[] { "9", "한국어" }, new[] { "11", "中文 (简体)" },
            new[] { "10", "中文 (繁體)" } };
        static readonly string[][] TouchKeys = { new[] { "Left Alt", "Left Alt" }, new[] { "Left Ctrl", "Left Ctrl" }, new[] { "CapsLock", "Caps Lock" },
            new[] { "Mouse X1", "key.x1" }, new[] { "Mouse X2", "key.x2" }, new[] { "off", "key.off" } };
        static readonly string[][] Overlays = { new[] { "0", "a.overlay.off" }, new[] { "1", "a.overlay.fps" }, new[] { "2", "a.overlay.full" } };

        public MainWindow(Settings settings, string startPage, bool updated)
        {
            this.settings = settings;
            L.Use(settings["uiLanguage"]);
            Text = Project.Name + " - Astro's Playroom";
            var area = Screen.FromPoint(Cursor.Position).WorkingArea;
            Ui.Scale = Ui.ScaleOf(area.Location);
            Font = Ui.Font("Segoe UI", 9.5f);
            AutoScaleMode = AutoScaleMode.None;   // done here, see Ui
            BackColor = CardBack;
            ForeColor = Color.White;
            DoubleBuffered = true;
            KeyPreview = true;
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = Smallest(area);
            Size = new Size(Math.Min(Ui.Px(1200), area.Width), Math.Min(Ui.Px(800), area.Height));
            art = LoadArt();
            RenderBackground();   // setting Size above drew it before the art was loaded
            BuildUi();
            ShowPage(pages.ContainsKey(startPage ?? "") ? startPage : "home");
            KeyDown += (sender, e) =>
            {
                if (e.KeyCode == Keys.F11) { SetFullscreen(!fullscreen); e.Handled = true; }
                else if (e.KeyCode == Keys.Escape && fullscreen) { SetFullscreen(false); e.Handled = true; }
            };
            Shown += delegate
            {
                if (updated)
                {
                    // Started by the updater: the new runtime converts the game again (the dump is only read).
                    MessageBox.Show(this, L.F("upd.done", Updater.Current() ?? ""), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    if (Game.Converted && NativePrepare.Available && Game.CheckDump(settings["dumpDir"]) == null) ConvertHere();
                }
                if (settings["launcherFullscreen"] == "1" || System.Environment.GetEnvironmentVariable("RECOMPLAUNCHER_MODE") == "bigpicture") SetFullscreen(true);
            };
            FormClosing += delegate { Collect(); SaveSettings(false); };
        }

        // ---- Background -------------------------------------------------------------------------------------------

        Bitmap LoadArt()
        {
            var places = new List<string>();
            foreach (var name in new[] { "pic1.png", "pic0.png" }) places.Add(Path.Combine(Game.GameDir, "app0", "sce_sys", name));
            var dump = settings["dumpDir"].Trim().Trim('"');
            if (dump.Length > 0 && Directory.Exists(dump))
                foreach (var name in new[] { "pic1.png", "pic0.png" }) places.Add(Path.Combine(dump, "sce_sys", name));
            foreach (var place in places)
            {
                try
                {
                    if (!File.Exists(place)) continue;
                    using (var stream = new MemoryStream(File.ReadAllBytes(place)))
                    using (var image = Image.FromStream(stream))
                    {
                        // No larger than the screen shows it: a fraction of the 4K file's memory on a smaller one.
                        var screen = Screen.FromPoint(Cursor.Position).Bounds;
                        double scale = Math.Min(1.0, Math.Max((double)screen.Width / image.Width, (double)screen.Height / image.Height));
                        var copy = new Bitmap(Math.Max(1, (int)(image.Width * scale)), Math.Max(1, (int)(image.Height * scale)));
                        using (var g = Graphics.FromImage(copy))
                        {
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            g.DrawImage(image, 0, 0, copy.Width, copy.Height);
                        }
                        return copy;
                    }
                }
                catch (Exception) { }
            }
            return null;
        }

        void RenderBackground()
        {
            var size = ClientSize;
            if (size.Width < 1 || size.Height < 1) return;
            var next = new Bitmap(size.Width, size.Height);
            using (var g = Graphics.FromImage(next))
            {
                g.InterpolationMode = resizing ? InterpolationMode.Low : InterpolationMode.HighQualityBicubic;
                var whole = new Rectangle(Point.Empty, size);
                if (art != null)
                {
                    // Cover: fill the window, cropping the art's sides or top and bottom, keeping the right side in view.
                    double scale = Math.Max((double)size.Width / art.Width, (double)size.Height / art.Height);
                    int width = (int)Math.Ceiling(art.Width * scale), height = (int)Math.Ceiling(art.Height * scale);
                    g.DrawImage(art, size.Width - width, (size.Height - height) / 2, width, height);
                }
                else
                {
                    using (var brush = new LinearGradientBrush(whole, Color.FromArgb(4, 30, 120), Color.FromArgb(0, 120, 230), 20f))
                        g.FillRectangle(brush, whole);
                    using (var glow = new GraphicsPath())
                    {
                        glow.AddEllipse(size.Width * 0.45f, -size.Height * 0.3f, size.Width * 0.8f, size.Height * 1.2f);
                        using (var brush = new PathGradientBrush(glow) { CenterColor = Color.FromArgb(120, 120, 200, 255), SurroundColors = new[] { Color.FromArgb(0, 0, 120, 230) } })
                            g.FillPath(brush, glow);
                    }
                }
                // Darker on the left, where the text is.
                using (var shade = new LinearGradientBrush(whole, Color.FromArgb(205, 3, 8, 26), Color.FromArgb(25, 3, 8, 26), 0f))
                {
                    shade.InterpolationColors = new ColorBlend
                    {
                        Colors = new[] { Color.FromArgb(215, 3, 8, 26), Color.FromArgb(150, 3, 8, 26), Color.FromArgb(10, 3, 8, 26) },
                        Positions = new[] { 0f, 0.45f, 1f }
                    };
                    g.FillRectangle(shade, whole);
                }
            }
            var old = background;
            background = next;
            if (old != null) old.Dispose();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (background == null || background.Size != ClientSize) RenderBackground();
            if (background != null) e.Graphics.DrawImageUnscaled(background, 0, 0);
            else e.Graphics.Clear(CardBack);
        }

        protected override void OnResizeBegin(EventArgs e)
        {
            resizing = true;
            base.OnResizeBegin(e);
        }

        protected override void OnResizeEnd(EventArgs e)
        {
            base.OnResizeEnd(e);
            resizing = false;
            RenderBackground();
            Invalidate(true);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (WindowState == FormWindowState.Minimized) return;
            RenderBackground();
            LayoutPages();
            Invalidate(true);
        }

        static Size Smallest(Rectangle area)
        {
            return new Size(Math.Min(Ui.Px(1130), area.Width), Math.Min(Ui.Px(660), area.Height));
        }

        // Moved to a screen with another scaling, or the scaling was changed: everything is built again at the new size.
        protected override void WndProc(ref Message m)
        {
            const int DpiChanged = 0x02E0;
            if (m.Msg == Ui.SetIcon)
            {
                var icon = Ui.Icon(m.WParam);
                if (icon != IntPtr.Zero) m.LParam = icon;
            }
            base.WndProc(ref m);
            if (m.Msg != DpiChanged || sidebar == null) return;
            var scale = (m.WParam.ToInt64() & 0xFFFF) / 96f;
            if (Math.Abs(scale - Ui.Scale) < 0.001f) return;
            Collect();
            Ui.Scale = scale;
            var place = Ui.SuggestedPlace(m.LParam);
            var page = currentPage;
            Font = Ui.Font("Segoe UI", 9.5f);
            MinimumSize = Size.Empty;
            BuildUi();
            Bounds = fullscreen ? Screen.FromRectangle(place).Bounds : place;
            MinimumSize = Smallest(Screen.FromRectangle(place).WorkingArea);
            Ui.RenewIcons(this);
            ShowPage(page);
        }

        void SetFullscreen(bool on)
        {
            if (on == fullscreen) return;
            fullscreen = on;
            if (on)
            {
                windowedBounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
                FormBorderStyle = FormBorderStyle.None;
                WindowState = FormWindowState.Normal;
                Bounds = Screen.FromControl(this).Bounds;
            }
            else
            {
                FormBorderStyle = FormBorderStyle.Sizable;
                Bounds = windowedBounds.Width > 0 ? windowedBounds : new Rectangle(Location, Ui.Size(1200, 800));
            }
            settings["launcherFullscreen"] = on ? "1" : "0";
            if (fullscreenButton != null) fullscreenButton.Text = (on ? "⤡  " + L.S("ui.windowed") : "⤢  " + L.S("ui.fullscreen")) + "   (F11)";
        }

        // ---- Building the window ------------------------------------------------------------------------------------

        void BuildUi()
        {
            SuspendLayout();
            rowTitleFont = Ui.Font("Segoe UI Semibold", 11f);
            rowFont = Ui.Font("Segoe UI", 9f);
            foreach (Control control in Controls.Cast<Control>().ToList()) control.Dispose();
            Controls.Clear();
            pages.Clear();
            navButtons.Clear();
            if (tips != null) tips.Dispose();
            if (tipTimer != null) { tipTimer.Dispose(); tipTimer = null; }
            if (tipSlide != null) { tipSlide.Dispose(); tipSlide = null; }
            tips = new ToolTip { AutoPopDelay = 20000 };

            BuildSidebar();
            card = new Pane { BackColor = CardBack };
            card.Paint += (sender, e) =>
            {
                using (var pen = new Pen(Color.FromArgb(60, 120, 170, 255))) e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
            };
            Controls.Add(card);
            BuildHome();
            pages["graphics"] = BuildGraphics();
            pages["audio"] = BuildAudio();
            pages["controls"] = BuildControls();
            pages["trophies"] = BuildTrophies();
            pages["advanced"] = BuildAdvanced();
            pages["about"] = BuildAbout();
            foreach (var page in pages.Values.Where(p => p != home)) card.Controls.Add(page);
            LayoutPages();
            ResumeLayout(true);
            RefreshStatus();
        }

        void BuildSidebar()
        {
            sidebar = new Pane { BackColor = Color.FromArgb(175, 5, 10, 30) };
            Controls.Add(sidebar);
            var name = new Label { Text = Project.Name, AutoSize = true, BackColor = Color.Transparent, ForeColor = Color.White, Font = Ui.Font("Segoe UI Semibold", 17f) };
            name.Location = Ui.At(20, 22);
            sidebar.Controls.Add(name);
            var tag = new Label { Text = L.S("app.subtitle"), BackColor = Color.Transparent, ForeColor = Muted, Font = Ui.Font("Segoe UI", 8.5f), AutoSize = false };
            Ui.Place(tag, 22, 60, SidebarWidth - 34, 36);
            sidebar.Controls.Add(tag);
            int y = 112;
            foreach (var entry in new[] { new[] { "home", "▶", "nav.home" }, new[] { "trophies", "★", "nav.trophies" }, new[] { "graphics", "▣", "nav.graphics" }, new[] { "audio", "♪", "nav.audio" }, new[] { "controls", "◉", "nav.controls" },
                                          new[] { "advanced", "⚙", "nav.advanced" }, new[] { "about", "ⓘ", "nav.about" } })
            {
                var id = entry[0];
                var button = new Button
                {
                    AccessibleName = L.S(entry[2]), FlatStyle = FlatStyle.Flat,
                    ForeColor = Color.White, BackColor = Color.Transparent, Font = Ui.Font("Segoe UI Semibold", 11f), Cursor = Cursors.Hand
                };
                // The signs have different widths: each stands in the middle of its own place, so that the names line up.
                string sign = entry[1], label = L.S(entry[2]);
                button.Paint += (sender, e) =>
                {
                    const TextFormatFlags Middle = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
                    TextRenderer.DrawText(e.Graphics, sign, button.Font, new Rectangle(Ui.Px(6), 0, Ui.Px(38), button.Height), Color.White, Middle | TextFormatFlags.HorizontalCenter);
                    TextRenderer.DrawText(e.Graphics, label, button.Font, new Rectangle(Ui.Px(46), 0, button.Width - Ui.Px(46), button.Height), Color.White, Middle | TextFormatFlags.EndEllipsis);
                };
                button.FlatAppearance.BorderSize = 0;
                button.FlatAppearance.MouseOverBackColor = Color.FromArgb(70, 0, 112, 243);
                button.FlatAppearance.MouseDownBackColor = Color.FromArgb(120, 0, 112, 243);
                Ui.Place(button, 10, y, SidebarWidth - 20, 46);
                button.Click += delegate { ShowPage(id); };
                sidebar.Controls.Add(button);
                navButtons[id] = button;
                y += 52;
            }
            var languageLabel = new Label { Text = L.S("ui.language"), AutoSize = true, BackColor = Color.Transparent, ForeColor = Muted };
            languageLabel.Name = "languageLabel";
            sidebar.Controls.Add(languageLabel);
            uiLanguage = Field(new DropBox(false));
            uiLanguage.Items.AddRange(L.Names);
            uiLanguage.SelectedIndex = Math.Max(0, Array.IndexOf(L.Codes, L.Code));
            // Later, not inside the combo's own event: rebuilding the window disposes the combo.
            uiLanguage.SelectedIndexChanged += delegate
            {
                var code = L.Codes[uiLanguage.SelectedIndex];
                BeginInvoke((MethodInvoker)delegate { ChangeLanguage(code); });
            };
            sidebar.Controls.Add(uiLanguage);
            fullscreenButton = FlatButton("", FieldBack);
            fullscreenButton.Text = (fullscreen ? "⤡  " + L.S("ui.windowed") : "⤢  " + L.S("ui.fullscreen")) + "   (F11)";
            fullscreenButton.Click += delegate { SetFullscreen(!fullscreen); };
            sidebar.Controls.Add(fullscreenButton);
        }

        void BuildHome()
        {
            home = new Pane { BackColor = Color.Transparent };
            Controls.Add(home);
            pages["home"] = home;
            homeTitle = new Label { Text = "ASTRO'S PLAYROOM", AutoSize = true, BackColor = Color.Transparent, ForeColor = Color.White, Font = Ui.Font("Segoe UI Black", 34f) };
            home.Controls.Add(homeTitle);
            homeSubtitle = new Label { Text = L.S("app.subtitle"), AutoSize = true, BackColor = Color.Transparent, ForeColor = Color.FromArgb(205, 220, 245), Font = Ui.Font("Segoe UI", 12f) };
            home.Controls.Add(homeSubtitle);
            play = FlatButton(L.S("home.play"), Accent);
            play.Font = Ui.Font("Segoe UI Black", 20f);
            play.FlatAppearance.MouseOverBackColor = Color.FromArgb(30, 140, 255);
            play.FlatAppearance.MouseDownBackColor = AccentDark;
            play.Click += delegate { Play(false); };
            home.Controls.Add(play);
            AcceptButton = play;
            status = new Label { BackColor = Color.Transparent, ForeColor = Good, Font = Ui.Font("Segoe UI Semibold", 10f), AutoSize = false };
            home.Controls.Add(status);

            dumpBoxPanel = new Pane { BackColor = Color.FromArgb(160, 5, 12, 34) };
            home.Controls.Add(dumpBoxPanel);
            var dumpLabel = new Label { Text = L.S("home.dump"), AutoSize = true, BackColor = Color.Transparent, ForeColor = Muted, Location = Ui.At(14, 10) };
            dumpBoxPanel.Controls.Add(dumpLabel);
            dumpBox = Field(new TextBox { Text = settings["dumpDir"] });
            dumpBox.TextChanged += delegate { RefreshStatus(); };
            tips.SetToolTip(dumpBox, L.S("home.dumpTip"));
            dumpBoxPanel.Controls.Add(dumpBox);
            folderButton = FlatButton(L.S("home.folder"), FieldBack);
            folderButton.Click += delegate { Browse(); };
            dumpBoxPanel.Controls.Add(folderButton);
            zarButton = FlatButton(".zar...", FieldBack);
            zarButton.Click += delegate { BrowseArchive(); };
            dumpBoxPanel.Controls.Add(zarButton);
            convert = FlatButton(L.S("home.convert"), AccentDark);
            convert.Click += delegate { Convert(); };
            dumpBoxPanel.Controls.Add(convert);

            savesButton = FlatButton(L.S("home.saves"), FieldBack);
            savesButton.Click += delegate { OpenFolder(Game.SaveDir); };
            home.Controls.Add(savesButton);
            logsButton = FlatButton(L.S("home.logs"), FieldBack);
            logsButton.Click += delegate { OpenFolder(Game.LogDir); };
            home.Controls.Add(logsButton);
            prepareButton = FlatButton(L.S("home.prepare"), FieldBack);
            prepareButton.Click += delegate { Play(true); };
            tips.SetToolTip(prepareButton, L.S("home.prepareTip"));
            home.Controls.Add(prepareButton);

            gpuInfo = new Label { BackColor = Color.Transparent, ForeColor = Color.FromArgb(215, 228, 250), AutoSize = false };
            var cards = GraphicsCards.Names().Where(n => settings["gpu"].Trim().Length == 0 || n.IndexOf(settings["gpu"].Trim(), StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            var lines = new List<string> { L.F("home.card", cards.Count > 0 ? string.Join(" / ", cards) : "?") };
            if (GraphicsCards.DlssCapable(settings["gpu"])) lines.Add(L.S("home.dlssOk"));
            else lines.Add(L.S("home.noDlss"));
            var withoutMesh = GraphicsCards.WithoutMeshShaders(settings["gpu"]);
            if (HostCpu.TooOld) lines.Insert(0, L.F("home.oldCpu", HostCpu.Name));
            if (HostCpu.SteamInputHidesPlayStationPads) lines.Add(L.S("home.steamInput"));
            if (withoutMesh.Count != 0) lines.Insert(1, L.F("home.noMesh", string.Join(" / ", withoutMesh)));
            else if (GraphicsCards.SoftwareRayTracing(settings["gpu"])) lines.Add(L.S("home.gtx"));
            try
            {
                var book = TrophyBook.Load(settings["dumpDir"], L.Code);
                if (book != null) lines.Add("★  " + L.F("home.trophies", book.UnlockedCount, book.Trophies.Count));
            }
            catch (Exception) { }
            gpuInfo.Text = string.Join("\r\n", lines);
            home.Controls.Add(gpuInfo);

            padsPanel = new Pane { BackColor = Color.FromArgb(160, 5, 12, 34), Cursor = Cursors.Hand };
            home.Controls.Add(padsPanel);
            padsTitle = new Label { Text = "💡  " + L.S("tips.title"), AutoSize = true, BackColor = Color.Transparent, ForeColor = Color.White, Font = Ui.Font("Segoe UI Semibold", 10.5f), Location = Ui.At(14, 10) };
            padsPanel.Controls.Add(padsTitle);
            padsText = new Label { Text = Tip(tipIndex), BackColor = Color.Transparent, ForeColor = Color.FromArgb(205, 220, 245), AutoSize = false, Location = Ui.At(14, 36), Font = Ui.Font("Segoe UI", 10f) };
            padsPanel.Controls.Add(padsText);
            padsPanel.Paint += (sender, e) =>
            {
                // One dot per tip, the current one bright.
                int dot = Ui.Px(6), gap = Ui.Px(6);
                int left = padsPanel.Width - Ui.Px(14) - TipCount * (dot + gap) + gap, top = Ui.Px(16);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                for (int index = 0; index < TipCount; ++index)
                    using (var brush = new SolidBrush(index == tipIndex ? Color.White : Color.FromArgb(80, 255, 255, 255)))
                        e.Graphics.FillEllipse(brush, left + index * (dot + gap), top, dot, dot);
            };
            EventHandler next = delegate { NextTip(); };
            padsPanel.Click += next;
            padsText.Click += next;
            padsTitle.Click += next;
            tipTimer = new System.Windows.Forms.Timer { Interval = 8000 };
            tipTimer.Tick += delegate { NextTip(); };
            tipTimer.Start();
            tipSlide = new System.Windows.Forms.Timer { Interval = 15 };
            tipSlide.Tick += delegate
            {
                // Slides the new tip in from the right, slowing down at the end.
                ++tipSlideStep;
                var t = Math.Min(1.0, tipSlideStep / 16.0);
                padsText.Left = Ui.Px(14 + (1 - (1 - Math.Pow(1 - t, 3))) * 60);
                if (t >= 1) tipSlide.Stop();
            };
        }

        Control BuildGraphics()
        {
            var page = NewPage(L.S("nav.graphics"));
            int y = 70;
            resolution = Choice(Resolutions, "resolution", true);
            Row(page, ref y, "g.resolution", resolution, 300, "g.resolution.d");
            aspect = Choice(Aspects, "aspect", false);
            Row(page, ref y, "g.aspect", aspect, 300, "g.aspect.d");
            window = Choice(Windows, "window", false);
            Row(page, ref y, "g.window", window, 300, "g.window.d");
            fps = Choice(FpsLimits, "fpsLimit", false);
            Row(page, ref y, "g.fps", fps, 300, "g.fps.d");
            timestep = Choice(Timesteps, "timestep", false);
            Row(page, ref y, "g.timestep", timestep, 300, "g.timestep.d");
            // Fixed game steps need 60 frames per second: the frame rate limit does not apply then. At 120 FPS the game's
            // steps are 1/60 s anyway, so there is nothing to choose.
            EventHandler together = delegate
            {
                var fixedSteps = ChoiceValue(timestep) == "fixed";
                fps.Enabled = !fixedSteps;
                timestep.Enabled = fixedSteps || ChoiceValue(fps) != "120";
            };
            timestep.SelectedIndexChanged += together;
            fps.SelectedIndexChanged += together;
            together(null, EventArgs.Empty);
            present = Choice(PresentModes, "presentMode", false);
            Row(page, ref y, "g.vsync", present, 300, null);
            upscaleType = Choice(UpscaleTypes, "upscaleType", false);
            Row(page, ref y, "g.upscale", upscaleType, 300, null);
            dlssMode = Choice(DlssModes, "dlssMode", false);
            Row(page, ref y, "g.dlssMode", dlssMode, 300, null);
            renderScale = Choice(RenderScales, "renderScale", false);
            Row(page, ref y, "g.renderScale", renderScale, 300, "g.renderScale.d");
            var dlssCapable = GraphicsCards.DlssCapable(settings["gpu"]);
            if (!dlssCapable)
            {
                upscaleType.SelectedIndex = 0;
                upscaleType.Enabled = false;
                var notice = new Label { Text = L.S("home.noDlss"), ForeColor = Color.FromArgb(255, 170, 120), Font = Ui.Font("Segoe UI Semibold", 10f), AutoSize = true, MaximumSize = Ui.Size(640, 0), BackColor = Color.Transparent };
                notice.Location = Ui.At(28, y);
                page.Controls.Add(notice);
                y += Ui.Units(notice.PreferredHeight) + 18;
            }
            dlssMode.Enabled = ChoiceValue(upscaleType) == "dlss";
            renderScale.Enabled = !dlssMode.Enabled;
            upscaleType.SelectedIndexChanged += delegate { dlssMode.Enabled = ChoiceValue(upscaleType) == "dlss"; renderScale.Enabled = !dlssMode.Enabled; };
            if (dlssCapable && NvidiaIndicator.On())
            {
                var hide = FlatButton(L.S("g.indicator"), AccentDark);
                Ui.Place(hide, 28, y, 600, 34);
                hide.Click += delegate { MessageBox.Show(this, L.S("g.indicator.how"), Text, MessageBoxButtons.OK, MessageBoxIcon.Information); };
                tips.SetToolTip(hide, L.S("g.indicator.d"));
                page.Controls.Add(hide);
                y += 46;
            }
            outputFilter = Choice(OutputFilters, "upscale", false);
            Row(page, ref y, "g.filter", outputFilter, 300, "g.filter.d");
            hdr = Check("g.hdr", settings["hdr"] == "1");
            CheckRow(page, ref y, hdr, null);
            stretch = Check("g.stretch", settings["stretch"] == "1");
            CheckRow(page, ref y, stretch, null);
            return page;
        }

        Control BuildControls()
        {
            var page = NewPage(L.S("nav.controls"));
            int y = 70;
            stickGyro = Check("c.stick", settings["stickGyro"] != "0");
            CheckRow(page, ref y, stickGyro, "c.stick.d");
            invertCameraY = Check("c.invertY", settings["invertCameraY"] == "1");
            CheckRow(page, ref y, invertCameraY, null);
            invertCameraX = Check("c.invertX", settings["invertCameraX"] == "1");
            CheckRow(page, ref y, invertCameraX, "c.invert.d");
            padAutoAssign = Check("c.autoAssign", settings["padAutoAssign"] != "0");
            CheckRow(page, ref y, padAutoAssign, "c.autoAssign.d");
            triggerSlider = new TrackBar();
            SliderRow(page, ref y, "c.triggers", triggerSlider, 100, (int)Clamp(settings["triggerStrength"], 0, 100, 66), TriggerText, "c.triggers.d");
            rumbleSlider = new TrackBar();
            SliderRow(page, ref y, "c.vibration", rumbleSlider, 100, (int)Clamp(settings["rumble"], 0, 100, 100), PercentText, "c.vibration.d");
            padHapticsSlider = new TrackBar();
            SliderRow(page, ref y, "c.padHaptics", padHapticsSlider, 100, (int)Clamp(settings["padHaptics"], 0, 100, 0), PercentText, "c.padHaptics.d");
            tiltDegrees = Number(10, 90, 5, 0, Clamp(settings["tiltDegrees"], 10, 90, 45));
            Row(page, ref y, "c.tilt", tiltDegrees, 90, "c.tilt.d");
            sensitivity = Number(0.1m, 10m, 0.5m, 1, Clamp(settings["mouseSensitivity"], 0.1m, 10m, 4m));
            Row(page, ref y, "c.mouse", sensitivity, 90, "c.mouse.d");
            touchpad = Check("c.mouseTouch", settings["mouseTouchpad"] != "0");
            CheckRow(page, ref y, touchpad, null);
            touchKey = Choice(TouchKeys, "touchKey", false);
            Row(page, ref y, "c.touchKey", touchKey, 300, "c.touchKey.d");
            mouseGyro = Check("c.mouseTilt", settings["mouseGyro"] == "1");
            CheckRow(page, ref y, mouseGyro, null);
            gyroScale = Number(0.1m, 3m, 0.1m, 1, Clamp(settings["mouseGyroScale"], 0.1m, 3m, 0.5m));
            Row(page, ref y, "c.mouseTiltStrength", gyroScale, 90, null);
            return page;
        }

        Control BuildAudio()
        {
            var page = NewPage(L.S("nav.audio"));
            int y = 70;
            volumeSlider = new TrackBar();
            SliderRow(page, ref y, "s.volume", volumeSlider, 100, (int)Clamp(settings["volume"], 0, 100, 100), PercentText, "s.volume.d");
            speaker = Field(new DropBox(false));
            Row(page, ref y, "s.speaker", speaker, 470, "s.speaker.d");
            muteInBackground = Check("s.mute", settings["muteInBackground"] == "1");
            CheckRow(page, ref y, muteInBackground, null);
            padSpeakerSlider = new TrackBar();
            SliderRow(page, ref y, "s.pad", padSpeakerSlider, 200, (int)Clamp(settings["padSpeaker"], 0, 200, 100), NormalText, "s.pad.d");
            microphone = Field(new DropBox(false));
            Row(page, ref y, "c.mic", microphone, 470, "c.mic.d");
            FillAudioDevices(settings["speaker"], settings["microphone"]);
            return page;
        }

        // Read again each time the page is shown, so a device that was plugged in meanwhile appears.
        void FillAudioDevices(string chosenSpeaker, string chosenMicrophone)
        {
            FillDevices(speaker, new[] { new[] { "", DefaultText(AudioDevices.DefaultSpeaker()) } }, AudioDevices.Speakers(), chosenSpeaker);
            FillDevices(microphone, new[] { new[] { "dualsense", L.S("c.mic.pad") }, new[] { "", DefaultText(AudioDevices.DefaultMicrophone()) } },
                AudioDevices.Microphones(), chosenMicrophone);
        }

        static string DefaultText(string name)
        {
            return name == null ? L.S("c.mic.default") : L.F("s.default.now", name);
        }

        // A chosen device that is not there now stays in the list.
        static void FillDevices(ComboBox box, string[][] first, List<string> names, string chosen)
        {
            var values = first.Select(entry => entry[0]).ToList();
            box.Items.Clear();
            foreach (var entry in first) box.Items.Add(entry[1]);
            if (!values.Contains(chosen) && !names.Contains(chosen)) names.Add(chosen);
            foreach (var name in names) { values.Add(name); box.Items.Add(name); }
            box.Tag = values;
            box.SelectedIndex = values.IndexOf(chosen);
            box.DropDownWidth = Math.Max(box.Width, box.Items.Cast<string>().Max(text => TextRenderer.MeasureText(text, box.Font).Width) + SystemInformation.VerticalScrollBarWidth);
        }

        static string DeviceValue(ComboBox box) { return ((List<string>)box.Tag)[box.SelectedIndex]; }

        Control BuildTrophies()
        {
            trophiesPage = NewPage(L.S("nav.trophies"));
            FillTrophies();
            return trophiesPage;
        }

        // The list is read again each time the page is shown, so trophies won in the last session appear.
        void FillTrophies()
        {
            var page = trophiesPage;
            page.SuspendLayout();
            foreach (var old in page.Controls.Cast<Control>().Skip(1).ToList()) { page.Controls.Remove(old); old.Dispose(); }
            trophyRows.Clear();
            page.AutoScrollPosition = Point.Empty;
            int y = 70;
            TrophyBook book = null;
            try { book = TrophyBook.Load(settings["dumpDir"], L.Code); } catch (Exception) { }
            if (book == null)
            {
                Description(page, y, "t.none", 28);
                page.ResumeLayout();
                return;
            }
            trophyNotice = Check("t.notice", settings["trophyNotice"] != "0");
            Ui.Place(trophyNotice, 26, y, 760, 26);
            // Kept at once: the page is rebuilt each time it is shown.
            trophyNotice.CheckedChanged += delegate { settings["trophyNotice"] = trophyNotice.Checked ? "1" : "0"; };
            page.Controls.Add(trophyNotice);
            y += 36;
            int total = book.Trophies.Count, got = book.UnlockedCount;
            var summary = new Label { Text = L.F("t.summary", got, total, total == 0 ? 0 : got * 100 / total), AutoSize = true, Font = Ui.Font("Segoe UI Semibold", 13f), ForeColor = Color.White, BackColor = Color.Transparent, Location = Ui.At(28, y) };
            page.Controls.Add(summary);
            y += 36;
            var bar = new Pane { BackColor = FieldBack };
            Ui.Place(bar, 30, y, 520, 10);
            bar.Paint += (sender, e) =>
            {
                using (var fill = new SolidBrush(Accent)) e.Graphics.FillRectangle(fill, 0, 0, total == 0 ? 0 : bar.Width * got / total, bar.Height);
            };
            page.Controls.Add(bar);
            y += 22;
            y = Description(page, y, "t.note", 28) + 16;
            foreach (var trophy in book.Trophies.OrderBy(t => t.Grade == 'P' ? 0 : 1).ThenBy(t => t.Id))
            {
                var row = TrophyRow(trophy);
                Ui.Place(row, 26, y, 760, 76);
                page.Controls.Add(row);
                trophyRows[trophy.Id] = row;
                y += 82;
            }
            page.ResumeLayout();
            var missing = book.Trophies.Select(t => t.Id).Where(id => !trophyIcons.ContainsKey(id)).ToList();
            if (missing.Count == 0) return;
            new Thread(() =>
            {
                foreach (var id in missing)
                {
                    var icon = book.LoadIcon(id);
                    if (IsDisposed) return;
                    try
                    {
                        BeginInvoke((MethodInvoker)delegate
                        {
                            trophyIcons[id] = icon;
                            Control shown;
                            if (trophyRows.TryGetValue(id, out shown)) shown.Invalidate();
                        });
                    }
                    catch (InvalidOperationException) { return; }   // the window closed meanwhile
                }
            }) { IsBackground = true }.Start();
        }

        Control TrophyRow(TrophyEntry trophy)
        {
            var row = new Pane { BackColor = CardBack };
            row.Paint += (sender, e) =>
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                bool got = trophy.Unlocked.HasValue, secret = trophy.Hidden && !got;
                using (var back = new SolidBrush(got ? Color.FromArgb(28, 48, 92) : Color.FromArgb(20, 29, 54))) g.FillRectangle(back, 0, 0, row.Width, row.Height);
                var iconRect = Ui.Box(6, 6, 64, 64);
                Image icon;
                trophyIcons.TryGetValue(trophy.Id, out icon);
                if (icon != null && !secret)
                {
                    if (got) g.DrawImage(icon, iconRect);
                    else
                    {
                        // Locked: grey and faded, as on the console.
                        var matrix = new System.Drawing.Imaging.ColorMatrix(new[] {
                            new[] { 0.3f, 0.3f, 0.3f, 0f, 0f }, new[] { 0.59f, 0.59f, 0.59f, 0f, 0f }, new[] { 0.11f, 0.11f, 0.11f, 0f, 0f },
                            new[] { 0f, 0f, 0f, 0.45f, 0f }, new[] { 0f, 0f, 0f, 0f, 1f } });
                        using (var attributes = new System.Drawing.Imaging.ImageAttributes())
                        {
                            attributes.SetColorMatrix(matrix);
                            g.DrawImage(icon, iconRect, 0, 0, icon.Width, icon.Height, GraphicsUnit.Pixel, attributes);
                        }
                    }
                }
                else
                {
                    using (var box = new SolidBrush(FieldBack)) g.FillRectangle(box, iconRect);
                    TextRenderer.DrawText(g, "?", rowTitleFont, iconRect, Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
                var gradeColor = trophy.Grade == 'P' ? Color.FromArgb(190, 215, 240) : trophy.Grade == 'G' ? Color.FromArgb(240, 190, 40) :
                                 trophy.Grade == 'S' ? Color.FromArgb(200, 205, 215) : Color.FromArgb(205, 130, 70);
                int right = Ui.Units(row.Width) - 170;
                using (var dot = new SolidBrush(gradeColor)) g.FillEllipse(dot, Ui.Box(right + 10, 12, 12, 12));
                TextRenderer.DrawText(g, L.S("t." + trophy.Grade), rowFont, Ui.Box(right + 28, 8, 140, 20), gradeColor, TextFormatFlags.Left | TextFormatFlags.NoPrefix);
                var name = secret ? L.S("t.hidden") : trophy.Name;
                var detail = secret ? L.S("t.hiddenDetail") : trophy.Detail;
                TextRenderer.DrawText(g, name, rowTitleFont, Ui.Box(82, 8, right - 88, 24), Color.White, TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, detail, rowFont, Ui.Box(82, 33, right - 88, 40), Muted, TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                string status;
                if (got) status = L.F("t.unlocked", trophy.Unlocked.Value.ToString("d", CultureInfo.CurrentCulture));
                else if (trophy.Target.HasValue && trophy.Target.Value > 1) status = Math.Min(trophy.Progress ?? 0, trophy.Target.Value) + " / " + trophy.Target.Value;
                else status = L.S("t.locked");
                TextRenderer.DrawText(g, status, rowFont, Ui.Box(right + 8, 32, 158, 20), got ? Good : Muted, TextFormatFlags.Left | TextFormatFlags.NoPrefix);
                if (!got && trophy.Target.HasValue && trophy.Target.Value > 1)
                {
                    var share = Math.Min(1.0, (trophy.Progress ?? 0) / (double)trophy.Target.Value);
                    using (var track = new SolidBrush(FieldBack)) g.FillRectangle(track, Ui.Box(right + 10, 56, 140, 6));
                    using (var fill = new SolidBrush(Accent)) g.FillRectangle(fill, Ui.Box(right + 10, 56, (int)(140 * share), 6));
                }
            };
            return row;
        }

        Control BuildAdvanced()
        {
            var page = NewPage(L.S("nav.advanced"));
            int y = 70;
            language = Choice(Languages, "language", false);
            Row(page, ref y, "a.gameLanguage", language, 300, null);
            overlay = Choice(Overlays, "overlay", false);
            Row(page, ref y, "a.overlay", overlay, 300, null);
            pipelines = Choice(PipelineModes, "pipelines", false);
            Row(page, ref y, "a.shaders", pipelines, 300, "a.shaders.d");
            memoryMode = Choice(MemoryModes, "memoryMode", false);
            Row(page, ref y, "a.memory", memoryMode, 300, "a.memory.d");
            gpu = Field(new TextBox { Text = settings["gpu"] });
            Row(page, ref y, "a.gpu", gpu, 220, "a.gpu.d");
            var amdRt = GraphicsCards.AmdRayTracing(settings["gpu"]);
            nativeRtAmd = amdRt;
            nativeRt = Check(amdRt ? "a.rt.amd" : "a.rt", Settings.NativeRtTicked(settings["nativeRt"], amdRt));
            if (GraphicsCards.SoftwareRayTracing(settings["gpu"]))
            {
                nativeRt.Checked = false;
                nativeRt.Enabled = false;
                nativeRt.Text = L.S("a.rt.gtx");
            }
            CheckRow(page, ref y, nativeRt, "a.rt.d");
            compileNotice = Check("a.notice", settings["compileNotice"] != "0");
            CheckRow(page, ref y, compileNotice, null);
            record = Check("a.record", settings["record"] == "1");
            CheckRow(page, ref y, record, "a.record.d");
            var clearCache = FlatButton(L.S("a.cache"), FieldBack);
            Ui.Place(clearCache, 28, y, 320, 32);
            clearCache.Click += delegate { ClearShaderCache(); };
            page.Controls.Add(clearCache);
            y += 40;
            y = Description(page, y, "a.cache.d", 46) + 10;
            return page;
        }

        // Same folder as RecompLauncher's "Shader cache" action (game/_PipelineCache). The engine builds it again.
        void ClearShaderCache()
        {
            if (running) { MessageBox.Show(this, L.S("a.cache.busy"), Text, MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            var folder = Path.Combine(Game.GameDir, "_PipelineCache");
            var files = Directory.Exists(folder) ? new DirectoryInfo(folder).GetFiles("*", SearchOption.AllDirectories) : new FileInfo[0];
            if (files.Length == 0) { MessageBox.Show(this, L.S("a.cache.empty"), Text, MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            long bytes = 0;
            foreach (var file in files) bytes += file.Length;
            var size = (bytes / 1048576.0).ToString("0.#", CultureInfo.CurrentCulture) + " MB";
            if (MessageBox.Show(this, L.F("a.cache.ask", size), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            string failed = null;
            foreach (var file in files)
            {
                try { file.Delete(); }
                catch (Exception error) { if (failed == null) failed = error.Message; }
            }
            foreach (var directory in new DirectoryInfo(folder).GetDirectories())
            {
                try { directory.Delete(true); }
                catch (Exception) { }
            }
            if (failed != null) MessageBox.Show(this, L.S("a.cache.error") + failed, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            else MessageBox.Show(this, L.S("a.cache.done"), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        Control BuildAbout()
        {
            var page = NewPage(L.S("about.title"));
            int y = 70;
            Action<string, Font, Color> add = (text, font, color) =>
            {
                var label = new Label { Text = text, Font = font, ForeColor = color, AutoSize = true, MaximumSize = Ui.Size(660, 0), BackColor = Color.Transparent };
                label.Location = Ui.At(28, y);
                page.Controls.Add(label);
                y += Ui.Units(label.PreferredHeight) + 14;
            };
            add(L.F("about.version", Version()), Ui.Font("Segoe UI Semibold", 11f), Color.White);
            add(L.S("about.text"), Font, Muted);
            add(L.S("upd.title"), Ui.Font("Segoe UI Semibold", 11f), Color.White);
            // No network: the launcher only opens the releases page in the browser (Updater.cs).
            var updateText = new Label { Font = Font, AutoSize = true, MaximumSize = Ui.Size(660, 0), BackColor = Color.Transparent, ForeColor = Muted, Location = Ui.At(28, y) };
            updateText.Text = !Updater.Available ? (Updater.ManagedByRecompLauncher ? L.S("upd.recomp") : L.S("upd.source")) : L.F("upd.version", Updater.Current());
            page.Controls.Add(updateText);
            y += Ui.Units(updateText.PreferredHeight) + 10;
            if (Updater.Available)
            {
                var open = FlatButton(L.S("upd.check"), FieldBack);
                Ui.Place(open, 28, y, 320, 32);
                open.Click += delegate
                {
                    try { Updater.OpenPage(); }
                    catch (Exception) { }
                };
                page.Controls.Add(open);
                y += 46;
            }
            add(L.S("about.credits"), Ui.Font("Segoe UI Semibold", 11f), Color.White);
            add(L.S("about.creditList"), Font, Muted);
            add(L.S("about.links"), Ui.Font("Segoe UI Semibold", 11f), Color.White);
            var link = new LinkLabel { Text = "github.com/" + Project.Repository, AutoSize = true, LinkColor = Color.FromArgb(120, 190, 255), ActiveLinkColor = Color.White, BackColor = Color.Transparent };
            link.Location = Ui.At(28, y);
            link.LinkClicked += delegate { OpenUrl(Project.Page); };
            page.Controls.Add(link);
            y += 30;
            var original = new LinkLabel { Text = "github.com/KakaoXI/PlayroomNative", AutoSize = true, LinkColor = Color.FromArgb(120, 190, 255), ActiveLinkColor = Color.White, BackColor = Color.Transparent };
            original.Location = Ui.At(28, y);
            original.LinkClicked += delegate { OpenUrl("https://github.com/KakaoXI/PlayroomNative"); };
            page.Controls.Add(original);
            y += 40;
            add(L.S("about.license"), Ui.Font("Segoe UI", 8.5f), Muted);
            return page;
        }

        // ---- Layout -----------------------------------------------------------------------------------------------

        void LayoutPages()
        {
            if (sidebar == null) return;
            var size = new Size(Ui.Units(ClientSize.Width), Ui.Units(ClientSize.Height));
            Ui.Place(sidebar, 0, 0, SidebarWidth, size.Height);
            var languageLabel = sidebar.Controls["languageLabel"];
            if (languageLabel != null) languageLabel.Location = Ui.At(22, size.Height - 112);
            Ui.Place(uiLanguage, 20, size.Height - 88, SidebarWidth - 40, 26);
            Ui.Place(fullscreenButton, 20, size.Height - 52, SidebarWidth - 40, 34);

            int left = SidebarWidth + 32, top = 28;
            int width = Math.Min(size.Width - left - 32, 900);
            Ui.Place(card, left, top, width, size.Height - top * 2);
            foreach (var page in pages.Values.Where(p => p != home)) page.SetBounds(1, 1, card.Width - 2, card.Height - 2);
            foreach (var row in trophyRows.Values) row.Width = Math.Max(Ui.Px(520), trophiesPage.ClientSize.Width - Ui.Px(56));

            Ui.Place(home, SidebarWidth, 0, size.Width - SidebarWidth, size.Height);
            int x = 48, w = Math.Min(size.Width - SidebarWidth - 96, 760);
            int y = Math.Max(36, (size.Height - 640) / 2 + 36);
            homeTitle.Location = Ui.At(x - 4, y);
            homeSubtitle.Location = Ui.At(x, y + 66);
            Ui.Place(play, x, y + 118, 300, 72);
            Ui.Place(status, x, y + 202, w, 44);
            Ui.Place(dumpBoxPanel, x, y + 252, w, 76);
            int buttons = 96 + 70 + 120 + 30;
            Ui.Place(dumpBox, 14, 34, Math.Max(120, w - 28 - buttons), 26);
            Ui.Place(folderButton, Ui.Units(dumpBox.Right) + 8, 32, 96, 30);
            Ui.Place(zarButton, Ui.Units(folderButton.Right) + 6, 32, 70, 30);
            Ui.Place(convert, Ui.Units(zarButton.Right) + 6, 32, 120, 30);
            Ui.Place(savesButton, x, y + 340, 140, 34);
            Ui.Place(logsButton, x + 150, y + 340, 140, 34);
            Ui.Place(prepareButton, x + 300, y + 340, 220, 34);
            Ui.Place(gpuInfo, x, y + 388, w, 64);
            Ui.Place(padsPanel, x, y + 462, Math.Min(w, 620), 112);
            Ui.Place(padsText, 14, 36, Ui.Units(padsPanel.Width) - 28, 72);
        }

        static string Tip(int index)
        {
            return L.S("tip." + (index + 1).ToString("00", CultureInfo.InvariantCulture));
        }

        void NextTip()
        {
            if (padsText == null || padsText.IsDisposed) return;
            tipIndex = (tipIndex + 1) % TipCount;
            padsText.Text = Tip(tipIndex);
            padsText.Left = Ui.Px(14 + 60);
            tipSlideStep = 0;
            tipSlide.Start();
            tipTimer.Stop();   // a click restarts the eight seconds
            tipTimer.Start();
            padsPanel.Invalidate();
        }

        void ShowPage(string id)
        {
            currentPage = id;
            foreach (var pair in pages) pair.Value.Visible = pair.Key == id;
            card.Visible = id != "home";
            foreach (var pair in navButtons)
            {
                var selected = pair.Key == id;
                pair.Value.BackColor = selected ? Color.FromArgb(150, 0, 112, 243) : Color.Transparent;
            }
            if (id == "home") RefreshStatus();
            if (id == "audio") FillAudioDevices(DeviceValue(speaker), DeviceValue(microphone));
            if (id == "trophies") { FillTrophies(); LayoutPages(); }
        }

        void ChangeLanguage(string code)
        {
            if (code == L.Code) return;
            Collect();
            settings["uiLanguage"] = code;
            SaveSettings(false);
            L.Use(code);
            var page = currentPage;
            BuildUi();
            ShowPage(page);
        }

        // ---- Control helpers --------------------------------------------------------------------------------------

        Pane NewPage(string title)
        {
            var page = new Pane { BackColor = CardBack, AutoScroll = true };
            var heading = new Label { Text = title, AutoSize = true, Font = Ui.Font("Segoe UI Semibold", 18f), ForeColor = Color.White, BackColor = Color.Transparent, Location = Ui.At(24, 18) };
            page.Controls.Add(heading);
            return page;
        }

        void Row(Control page, ref int y, string labelKey, Control control, int width, string descriptionKey)
        {
            var label = new Label { Text = L.S(labelKey), AutoSize = false, ForeColor = Color.White, BackColor = Color.Transparent, Font = Ui.Font("Segoe UI Semibold", 10f) };
            int lines = Math.Max(22, Ui.Units(label.GetPreferredSize(Ui.Size(256, 0)).Height));   // a long name takes two
            Ui.Place(label, 28, y + 4, 256, lines);
            page.Controls.Add(label);
            Ui.Place(control, 290, y, width, Ui.Units(control.Height));
            page.Controls.Add(control);
            int below = y + 4 + lines;
            y += Math.Max(32, Ui.Units(control.Height) + 8);
            y = Math.Max(below, Description(page, y, descriptionKey, 290)) + 10;
        }

        void CheckRow(Control page, ref int y, CheckBox box, string descriptionKey)
        {
            Ui.Place(box, 26, y, 760, 26);
            page.Controls.Add(box);
            y += 28;
            y = Description(page, y, descriptionKey, 46) + 10;
        }

        void SliderRow(Control page, ref int y, string labelKey, TrackBar slider, int most, int value, Func<int, string> text, string descriptionKey)
        {
            var label = new Label { Text = L.S(labelKey), AutoSize = false, ForeColor = Color.White, BackColor = Color.Transparent, Font = Ui.Font("Segoe UI Semibold", 10f) };
            Ui.Place(label, 28, y + 4, 250, 22);
            page.Controls.Add(label);
            slider.AutoSize = false;
            slider.BackColor = CardBack;
            slider.Minimum = 0;
            slider.Maximum = most;
            slider.TickFrequency = most / 10;
            slider.SmallChange = 1;
            slider.LargeChange = 10;
            slider.Value = Math.Max(0, Math.Min(most, value));
            Ui.Place(slider, 284, y - 2, 300, 30);
            page.Controls.Add(slider);
            var shown = new Label { Text = text(slider.Value), AutoSize = false, ForeColor = Color.White, BackColor = Color.Transparent, Font = Ui.Font("Segoe UI Semibold", 10f) };
            Ui.Place(shown, 592, y + 4, 180, 22);
            page.Controls.Add(shown);
            slider.ValueChanged += delegate { shown.Text = text(slider.Value); };
            y += 34;
            y = Description(page, y, descriptionKey, 290) + 10;
        }

        int Description(Control page, int y, string key, int x)
        {
            if (key == null) return y;
            var text = new Label { Text = L.S(key), AutoSize = true, MaximumSize = Ui.Size(Math.Max(300, 780 - x), 0), ForeColor = Muted, BackColor = Color.Transparent, Font = Ui.Font("Segoe UI", 8.75f) };
            text.Location = Ui.At(x, y - 4);
            page.Controls.Add(text);
            return y - 4 + Ui.Units(text.PreferredHeight);
        }

        static T Field<T>(T control) where T : Control
        {
            control.BackColor = FieldBack;
            control.ForeColor = Color.White;
            var combo = control as ComboBox;
            if (combo != null) combo.FlatStyle = FlatStyle.Flat;
            var text = control as TextBox;
            if (text != null) text.BorderStyle = BorderStyle.FixedSingle;
            var number = control as NumericUpDown;
            if (number != null) number.BorderStyle = BorderStyle.FixedSingle;
            return control;
        }

        ComboBox Choice(string[][] choices, string key, bool editable)
        {
            var box = Field(new DropBox(editable));
            foreach (var choice in choices) box.Items.Add(L.S(choice[1]));
            var current = settings[key].Trim();
            int selected = -1;
            for (int index = 0; index < choices.Length; ++index)
                if (string.Equals(choices[index][0], current, StringComparison.OrdinalIgnoreCase)) selected = index;
            if (selected >= 0) box.SelectedIndex = selected;
            else if (editable) box.Text = current;
            else box.SelectedIndex = 0;
            box.Tag = choices;
            return box;
        }

        static string ChoiceValue(ComboBox box)
        {
            var choices = (string[][])box.Tag;
            if (box.SelectedIndex >= 0 && box.SelectedIndex < choices.Length && box.Text == L.S(choices[box.SelectedIndex][1])) return choices[box.SelectedIndex][0];
            foreach (var choice in choices) if (L.S(choice[1]) == box.Text) return choice[0];
            return box.Text.Trim().Replace(" ", "").ToLowerInvariant();   // typed value, e.g. 3440x1440
        }

        CheckBox Check(string key, bool value)
        {
            return new CheckBox { Text = L.S(key), Checked = value, ForeColor = Color.White, BackColor = Color.Transparent, FlatStyle = FlatStyle.Standard, Font = Ui.Font("Segoe UI Semibold", 10f) };
        }

        static NumericUpDown Number(decimal min, decimal max, decimal step, int decimals, decimal value)
        {
            var number = Field(new NumericUpDown { Minimum = min, Maximum = max, Increment = step, DecimalPlaces = decimals });
            number.Value = Math.Max(min, Math.Min(max, value));
            return number;
        }

        Button FlatButton(string text, Color back)
        {
            var button = new Button { Text = text, FlatStyle = FlatStyle.Flat, BackColor = back, ForeColor = Color.White, Cursor = Cursors.Hand, Font = Ui.Font("Segoe UI Semibold", 9.5f) };
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = ControlPaint.Light(back, 0.25f);
            return button;
        }

        static decimal Clamp(string text, decimal min, decimal max, decimal fallback)
        {
            decimal value;
            if (!decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)) return fallback;
            return Math.Max(min, Math.Min(max, value));
        }

        static string PercentText(int value)
        {
            return value == 0 ? L.S("pct.off") : value + "%";
        }

        static string NormalText(int value)
        {
            return value == 100 ? L.F("pct.normal", value) : PercentText(value);
        }

        static string TriggerText(int value)
        {
            if (value == 0) return L.S("pct.off");
            if (value == 33) return L.F("pct.weak", value);
            if (value == 66) return L.F("pct.ps5", value);
            if (value == 100) return L.F("pct.strong", value);
            return value + "%";
        }

        static string Version()
        {
            try
            {
                var readme = Path.Combine(Game.Root, "README.txt");
                if (File.Exists(readme))
                {
                    var first = File.ReadLines(readme).FirstOrDefault() ?? "";
                    var parts = first.Split(' ');
                    if (parts.Length > 1 && parts[0] == Project.Name) return parts[1];
                }
            }
            catch (Exception) { }
            return "(source build)";
        }

        static void OpenUrl(string url)
        {
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch (Exception) { }
        }

        static void OpenFolder(string path)
        {
            Directory.CreateDirectory(path);
            Process.Start("explorer.exe", "\"" + path + "\"");
        }

        // ---- Settings, game and conversion ------------------------------------------------------------------------

        void Collect()
        {
            if (dumpBox == null) return;
            settings["dumpDir"] = dumpBox.Text.Trim();
            settings["resolution"] = ChoiceValue(resolution);
            settings["aspect"] = ChoiceValue(aspect);
            settings["window"] = ChoiceValue(window);
            settings["fpsLimit"] = ChoiceValue(fps);
            settings["timestep"] = ChoiceValue(timestep);
            settings["presentMode"] = ChoiceValue(present);
            settings["upscaleType"] = ChoiceValue(upscaleType);
            settings["dlssMode"] = ChoiceValue(dlssMode);
            settings["renderScale"] = ChoiceValue(renderScale);
            settings["upscale"] = ChoiceValue(outputFilter);
            settings["hdr"] = hdr.Checked ? "1" : "0";
            settings["stretch"] = stretch.Checked ? "1" : "0";
            settings["mouseSensitivity"] = sensitivity.Value.ToString("0.0", CultureInfo.InvariantCulture);
            settings["mouseTouchpad"] = touchpad.Checked ? "1" : "0";
            settings["mouseGyro"] = mouseGyro.Checked ? "1" : "0";
            settings["mouseGyroScale"] = gyroScale.Value.ToString("0.0", CultureInfo.InvariantCulture);
            settings["touchKey"] = ChoiceValue(touchKey);
            settings["stickGyro"] = stickGyro.Checked ? "1" : "0";
            settings["volume"] = volumeSlider.Value.ToString(CultureInfo.InvariantCulture);
            settings["speaker"] = DeviceValue(speaker);
            settings["muteInBackground"] = muteInBackground.Checked ? "1" : "0";
            settings["padSpeaker"] = padSpeakerSlider.Value.ToString(CultureInfo.InvariantCulture);
            settings["microphone"] = DeviceValue(microphone);
            settings["rumble"] = rumbleSlider.Value.ToString(CultureInfo.InvariantCulture);
            settings["padHaptics"] = padHapticsSlider.Value.ToString(CultureInfo.InvariantCulture);
            settings["triggerStrength"] = triggerSlider.Value.ToString(CultureInfo.InvariantCulture);
            settings["tiltDegrees"] = ((int)tiltDegrees.Value).ToString(CultureInfo.InvariantCulture);
            settings["padAutoAssign"] = padAutoAssign.Checked ? "1" : "0";
            settings["invertCameraX"] = invertCameraX.Checked ? "1" : "0";
            settings["invertCameraY"] = invertCameraY.Checked ? "1" : "0";
            if (nativeRt.Enabled) settings["nativeRt"] = Settings.NativeRtFromBox(settings["nativeRt"], nativeRt.Checked, nativeRtAmd, GraphicsCards.AmdRayTracing(gpu.Text));
            settings["language"] = ChoiceValue(language);
            settings["overlay"] = ChoiceValue(overlay);
            settings["pipelines"] = ChoiceValue(pipelines);
            settings["memoryMode"] = ChoiceValue(memoryMode);
            settings["gpu"] = gpu.Text.Trim();
            settings["record"] = record.Checked ? "1" : "0";
            settings["compileNotice"] = compileNotice.Checked ? "1" : "0";
            if (trophyNotice != null && !trophyNotice.IsDisposed) settings["trophyNotice"] = trophyNotice.Checked ? "1" : "0";
        }

        void SaveSettings(bool show)
        {
            try { settings.Save(); }
            catch (Exception error) { MessageBox.Show(this, L.S("ui.saveError") + error.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }

        void RefreshStatus()
        {
            if (status == null) return;
            var problem = Game.CheckDump(dumpBox.Text.Trim());
            if (Game.Converted)
            {
                status.Text = L.F("home.ready", File.GetLastWriteTime(Game.Exe).ToString("g")) + (problem != null ? "\r\n" + L.S("home.dumpProblem") + problem : "");
                status.ForeColor = Good;
                convert.Text = L.S("home.update");
            }
            else
            {
                status.Text = problem ?? L.S("home.found");
                status.ForeColor = problem != null ? Bad : Color.White;
                convert.Text = L.S("home.convert");
            }
            play.Enabled = prepareButton.Enabled = Game.Converted && !running;
            play.BackColor = play.Enabled ? Accent : Color.FromArgb(60, 70, 100);
        }

        void Browse()
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = L.S("dialog.dumpFolder");
                if (Directory.Exists(dumpBox.Text)) dialog.SelectedPath = dumpBox.Text;
                if (dialog.ShowDialog(this) == DialogResult.OK) dumpBox.Text = dialog.SelectedPath;
            }
        }

        void BrowseArchive()
        {
            using (var dialog = new OpenFileDialog())
            {
                dialog.Title = L.S("dialog.zar");
                dialog.Filter = "ZArchive (*.zar)|*.zar";
                if (File.Exists(dumpBox.Text)) dialog.FileName = dumpBox.Text;
                if (dialog.ShowDialog(this) == DialogResult.OK) dumpBox.Text = dialog.FileName;
            }
        }

        void Convert()
        {
            Collect();
            var problem = Game.CheckDump(settings["dumpDir"]);
            if (problem != null) { MessageBox.Show(this, problem, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            SaveSettings(false);
            if (NativePrepare.Available) { ConvertHere(); return; }
            MessageBox.Show(this, L.S("convert.sourceBuild"), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // Release package: converts in this process and shows the steps in a small window.
        void ConvertHere()
        {
            var dialog = new Form { Text = L.S("convert.title"), FormBorderStyle = FormBorderStyle.FixedDialog, ControlBox = false,
                StartPosition = FormStartPosition.CenterParent, AutoScaleMode = AutoScaleMode.None, ClientSize = Ui.Size(560, 320), Font = Ui.Font("Segoe UI", 9f), BackColor = CardBack, ForeColor = Color.White };
            var bar = new ProgressBar { Maximum = 1000 };
            Ui.Place(bar, 12, 12, 536, 22);
            var lines = new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BackColor = FieldBack, ForeColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
            Ui.Place(lines, 12, 44, 536, 226);
            var done = FlatButton(L.S("ui.close"), Accent);
            done.Enabled = false;
            Ui.Place(done, 448, 280, 100, 30);
            done.Click += delegate { dialog.Close(); };
            dialog.Controls.AddRange(new Control[] { bar, lines, done });
            Action<string> add = text => dialog.BeginInvoke((MethodInvoker)delegate { lines.AppendText(text + System.Environment.NewLine); });
            var dump = settings["dumpDir"];
            // The worker starts once the window is shown: BeginInvoke needs the window's handle to exist
            // (starting it before ShowDialog failed on some PCs: "window handle has not been created").
            dialog.Shown += delegate
            {
                new Thread(() =>
                {
                    int code = NativePrepare.Run(dump, (fraction, text) => dialog.BeginInvoke((MethodInvoker)delegate
                    {
                        bar.Value = (int)Math.Round(Math.Max(0, Math.Min(1, fraction)) * 1000);
                        lines.AppendText("> " + text + System.Environment.NewLine);
                    }), add);
                    add(code == 0 ? L.S("convert.done") : L.S("convert.failed"));
                    dialog.BeginInvoke((MethodInvoker)delegate { done.Enabled = true; });
                }) { IsBackground = true }.Start();
            };
            dialog.ShowDialog(this);
            RefreshStatus();
            ReloadArt();
        }

        // After a first conversion the game's art is there to show.
        void ReloadArt()
        {
            if (art != null) return;
            art = LoadArt();
            if (art == null) return;
            RenderBackground();
            Invalidate(true);
        }

        // prepareOnly: the game's window shows the preparation of the shaders and closes when it is finished.
        void Play(bool prepareOnly)
        {
            Collect();
            SaveSettings(false);
            // A processor without the PS5's instructions stops the game at once (HostCpu.TooOld): say so first.
            if (HostCpu.TooOld &&
                MessageBox.Show(this, L.F("play.oldCpu", HostCpu.Name), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;
            // A graphics card without mesh shaders closes the game at once (GraphicsCards.MeshShaders): say so first.
            var withoutMesh = GraphicsCards.WithoutMeshShaders(settings["gpu"]);
            if (withoutMesh.Count != 0 &&
                MessageBox.Show(this, L.F("play.noMesh", string.Join(" / ", withoutMesh)), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;
            // An update leaves the converted game with the earlier engine: convert it again first (NativePrepare).
            if (NativePrepare.RuntimeChanged && Game.CheckDump(settings["dumpDir"]) == null)
            {
                MessageBox.Show(this, L.S("play.reconvert"), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                ConvertHere();
                if (!Game.Converted || NativePrepare.RuntimeChanged) return;   // the conversion window said what failed
            }
            // Game files the start-up needs (Game.MissingGameFiles): an incomplete dump or a stale app0\data link.
            var missingFiles = Game.MissingGameFiles();
            if (missingFiles.Count != 0 &&
                MessageBox.Show(this, L.F("play.missingFiles", string.Join("\n", missingFiles)), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;
            if (settings.UpscaleType == "dlss")
            {
                try
                {
                    DlssFix.Offer(this, DlssProfiles.ModelDirectory());
                }
                catch (InvalidOperationException) { DlssFix.OfferMissing(this); return; }
            }
            var launchSettings = new Settings(settings);
            running = true;
            var watcher = settings["trophyNotice"] != "0" && !prepareOnly ? new TrophyWatcher(settings) : null;
            if (watcher != null) watcher.Start();
            play.Enabled = prepareButton.Enabled = convert.Enabled = false;
            play.Text = L.S("home.starting");
            new Thread(() =>
            {
                string message, report = null;
                bool prepared = false;
                try
                {
                    using (var process = Game.Start(launchSettings, prepareOnly))
                    {
                        if (watcher != null) watcher.GameProcess = process;
                        if (IsDisposed) return;
                        BeginInvoke((MethodInvoker)delegate
                        {
                            play.Text = L.S("home.running");
                            WindowState = FormWindowState.Minimized;
                        });
                        process.WaitForExit();
                        prepared = prepareOnly && Game.ShadersPrepared();
                        if (launchSettings["record"] == "1" && !prepareOnly)
                        {
                            try { report = Recording.Summarize(Game.LastRecording, launchSettings); }
                            catch (Exception) { report = null; }
                        }
                        message = Game.ExitMessage(process.ExitCode);
                        if (message != null) message += "\r\n" + L.S("play.logHint");
                    }
                }
                catch (Exception error) { message = error.Message; }
                if (IsDisposed) return;
                BeginInvoke((MethodInvoker)delegate
                {
                    running = false;
                    if (watcher != null) watcher.Dispose();
                    play.Text = L.S("home.play");
                    convert.Enabled = true;
                    RefreshStatus();
                    WindowState = FormWindowState.Normal;
                    if (message != null) MessageBox.Show(this, message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    else if (prepareOnly) MessageBox.Show(this, L.S(prepared ? "home.prepared" : "home.prepareStopped"), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    if (report != null)
                    {
                        // Show the report in its folder, selected, so it can be attached to a bug report.
                        MessageBox.Show(this, L.S("rec.saved"), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                        try { Process.Start("explorer.exe", "/select,\"" + report + "\""); }
                        catch (Exception) { }
                    }
                });
            }) { IsBackground = true }.Start();
        }
    }
}
