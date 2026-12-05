using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using NanoBlox.Core;
using NanoBlox.Models;

namespace NanoBlox.UI
{
    public sealed class MainForm : Form
    {
        private NanoConfig _config;
        private HardwareSnapshot _hardware;
        private bool _isBinding;
        private List<BloatCategory> _scannedBloat;
        private ActiveServerInfo _lastDetectedServer;
        private System.Windows.Forms.Timer _logWatchTimer;
        private bool _regionCheckInFlight;

        // Navigation
        private Button[] _navButtons;
        private Panel[] _tabPanels;
        private int _activeTab;

        // Header & status strip
        private Label _lblVersionBadge;
        private Label _lblProtocolBadge;
        private Label _lblBannerFeedback;

        // Launch tab controls
        private Panel _cardMaxFps;
        private Panel _cardCompetitive;
        private Panel _cardBalanced;
        private TextBox _txtQuickJoin;
        private Label _lblHardwareSummary;
        private ComboBox _cmbPreferredRegion;
        private CheckBox _chkAutoWatchLog;
        private Label _lblRegionPill;
        private Label _lblRegionDetails;

        // Graphics tab controls
        private ComboBox _cmbGraphicsApi;
        private CheckBox _chkTexOverride;
        private ComboBox _cmbTexQuality;
        private ComboBox _cmbMsaa;
        private CheckBox _chkCsgLod;
        private TextBox _txtCsgDist;
        private TextBox _txtCsgL12;
        private TextBox _txtCsgL23;
        private TextBox _txtCsgL34;
        private TextBox _txtFrmOverride;
        private CheckBox _chkDisableGrass;
        private CheckBox _chkPauseVoxelizer;
        private CheckBox _chkGraySky;
        private CheckBox _chkAltEnter;
        private CheckBox _chkDisableDpiFlag;
        private CheckBox _chkSyncXml;
        private CheckBox _chkLaunchFullscreen;
        private ComboBox _cmbFpsCap;
        private ComboBox _cmbSavedQuality;
        private CheckBox _chkReducedMotion;
        private CheckBox _chkDisableVr;
        private CheckBox _chkDisableMicroProfiler;
        private TextBox _txtJsonPreview;

        // Boost tab controls
        private CheckBox _chkHighPerfGpu;
        private CheckBox _chkDisplayCompat;
        private CheckBox _chkEnableGameModeDvr;
        private CheckBox _chkDisableTransparency;
        private ComboBox _cmbPriority;
        private ComboBox _cmbAffinity;
        private CheckBox _chkSchedMemIo;
        private CheckBox _chkTimerPower;
        private CheckBox _chkWifiLowLatency;
        private CheckBox _chkRamGuard;
        private CheckBox _chkCpuThrottle;
        private CheckBox _chkThrottleBrowsers;
        private CheckBox _chkSyncBloxstrap;
        private CheckBox _chkUpdateOnLaunch;

        // System tab controls
        private Label _lblProtocolDetails;
        private Label _lblUpdateDetails;
        private Button _btnRunUpdater;
        private CheckedListBox _chkBloatList;
        private Label _lblBloatSummary;

        public MainForm()
        {
            _config = ConfigStore.Load();
            _hardware = HardwareProfiler.Capture();
            _scannedBloat = new List<BloatCategory>();
            _lastDetectedServer = new ActiveServerInfo();

            Text = "NanoBlox";
            ClientSize = new Size(860, 570);
            MinimumSize = new Size(860, 570);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = DarkTheme.Bg;
            ForeColor = DarkTheme.Text;
            Font = DarkTheme.UiFont;

            try
            {
                Icon exeIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (exeIcon != null)
                {
                    this.Icon = exeIcon;
                }
            }
            catch
            {
            }

            BuildLayout();
            BindConfigToControls();
            RefreshEnvironmentStatus();
            SelectTab(0);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            DarkTheme.EnableDarkTitleBar(this.Handle);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (_logWatchTimer != null)
            {
                _logWatchTimer.Stop();
                _logWatchTimer.Dispose();
                _logWatchTimer = null;
            }
            base.OnFormClosed(e);
        }

        private void BuildLayout()
        {
            // Header (height 54)
            Panel header = new DoubleBufferedPanel();
            header.Dock = DockStyle.Top;
            header.Height = 54;
            header.BackColor = DarkTheme.Sidebar;
            header.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen pen = new Pen(DarkTheme.Border, 1))
                {
                    e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1);
                }

                // Crisp NanoBlox geometric N-prism emblem at (14, 11, 32, 32)
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (SolidBrush bgBrush = new SolidBrush(DarkTheme.Card))
                using (Pen borderPen = new Pen(DarkTheme.Border, 1.5f))
                {
                    e.Graphics.FillRectangle(bgBrush, 14, 11, 32, 32);
                    e.Graphics.DrawRectangle(borderPen, 14, 11, 32, 32);
                }
                using (SolidBrush leftBrush = new SolidBrush(Color.FromArgb(56, 189, 248)))
                using (SolidBrush rightBrush = new SolidBrush(Color.FromArgb(59, 130, 246)))
                using (SolidBrush slashBrush = new SolidBrush(Color.FromArgb(16, 185, 129)))
                {
                    e.Graphics.FillPolygon(leftBrush, new Point[]
                    {
                        new Point(20, 37), new Point(20, 17), new Point(24, 17), new Point(24, 37)
                    });
                    e.Graphics.FillPolygon(rightBrush, new Point[]
                    {
                        new Point(36, 37), new Point(36, 17), new Point(40, 17), new Point(40, 37)
                    });
                    e.Graphics.FillPolygon(slashBrush, new Point[]
                    {
                        new Point(24, 17), new Point(36, 31), new Point(36, 37), new Point(24, 23)
                    });
                }
            };

            Label lblTitle = DarkTheme.CreateLabel("NanoBlox", 56, 13, DarkTheme.TitleFont, DarkTheme.Text);
            Label lblVerPill = DarkTheme.CreatePillLabel("v1.0", DarkTheme.Accent, DarkTheme.Text, 152, 16, 38, 20);

            _lblVersionBadge = DarkTheme.CreatePillLabel("Client: --", DarkTheme.Card, DarkTheme.Text, 466, 15, 224, 24);
            _lblProtocolBadge = DarkTheme.CreatePillLabel("Handler: --", DarkTheme.Card, DarkTheme.Muted, 700, 15, 146, 24);

            header.Controls.AddRange(new Control[]
            {
                lblTitle, lblVerPill, _lblVersionBadge, _lblProtocolBadge
            });

            // Sidebar (width 172)
            Panel sidebar = new DoubleBufferedPanel();
            sidebar.Dock = DockStyle.Left;
            sidebar.Width = 172;
            sidebar.BackColor = DarkTheme.Sidebar;
            sidebar.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen pen = new Pen(DarkTheme.Border, 1))
                {
                    e.Graphics.DrawLine(pen, sidebar.Width - 1, 0, sidebar.Width - 1, sidebar.Height);
                }
            };

            string[] navTitles = new string[]
            {
                "Launch",
                "Graphics",
                "Boost",
                "System"
            };

            _navButtons = new Button[navTitles.Length];
            for (int i = 0; i < navTitles.Length; i++)
            {
                int tabIndex = i;
                Button navBtn = new Button();
                navBtn.Text = "   " + navTitles[i];
                navBtn.TextAlign = ContentAlignment.MiddleLeft;
                navBtn.Location = new Point(12, 18 + i * 44);
                navBtn.Size = new Size(148, 38);
                navBtn.FlatStyle = FlatStyle.Flat;
                navBtn.FlatAppearance.BorderSize = 0;
                navBtn.Font = DarkTheme.UiBold;
                navBtn.ForeColor = DarkTheme.Text;
                navBtn.BackColor = DarkTheme.Sidebar;
                navBtn.Cursor = Cursors.Hand;
                navBtn.UseMnemonic = false;
                navBtn.Paint += delegate(object s, PaintEventArgs e)
                {
                    if (_activeTab == tabIndex)
                    {
                        using (SolidBrush brush = new SolidBrush(DarkTheme.Accent))
                        {
                            e.Graphics.FillRectangle(brush, 0, 6, 3, navBtn.Height - 12);
                        }
                    }
                };
                navBtn.Click += delegate(object s, EventArgs e) { SelectTab(tabIndex); };
                _navButtons[i] = navBtn;
                sidebar.Controls.Add(navBtn);
            }

            Button btnSave = DarkTheme.CreateButton("Save Config", DarkTheme.Accent, 12, 442, 148, 34);
            btnSave.Click += delegate(object s, EventArgs e)
            {
                SaveCurrentConfig();
                SetBanner("Configuration saved.", DarkTheme.Success);
            };
            sidebar.Controls.Add(btnSave);

            Label lblFooterBrand = DarkTheme.CreateLabel("MIT · Open Source", 12, 486, DarkTheme.SmallFont, DarkTheme.SubtleText);
            sidebar.Controls.Add(lblFooterBrand);

            // Global status strip (bottom of content area)
            Panel statusStrip = new DoubleBufferedPanel();
            statusStrip.Dock = DockStyle.Bottom;
            statusStrip.Height = 26;
            statusStrip.BackColor = DarkTheme.Sidebar;
            statusStrip.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen pen = new Pen(DarkTheme.Border, 1))
                {
                    e.Graphics.DrawLine(pen, 0, 0, statusStrip.Width, 0);
                }
            };
            _lblBannerFeedback = DarkTheme.CreateLabel("Ready.", 18, 5, DarkTheme.SmallFont, DarkTheme.Success);
            _lblBannerFeedback.AutoSize = false;
            _lblBannerFeedback.Size = new Size(652, 18);
            statusStrip.Controls.Add(_lblBannerFeedback);

            // Content container (688 x 516 total, 490 above statusStrip)
            Panel content = new DoubleBufferedPanel();
            content.Dock = DockStyle.Fill;
            content.BackColor = DarkTheme.Bg;

            _tabPanels = new Panel[4];
            _tabPanels[0] = BuildLaunchTab();
            _tabPanels[1] = BuildGraphicsTab();
            _tabPanels[2] = BuildBoostTab();
            _tabPanels[3] = BuildSystemTab();

            for (int i = 0; i < _tabPanels.Length; i++)
            {
                _tabPanels[i].Dock = DockStyle.Fill;
                _tabPanels[i].BackColor = DarkTheme.Bg;
                _tabPanels[i].Visible = false;
                content.Controls.Add(_tabPanels[i]);
            }

            content.Controls.Add(statusStrip);

            Controls.Add(content);
            Controls.Add(sidebar);
            Controls.Add(header);
        }

        private Panel BuildLaunchTab()
        {
            Panel tab = new DoubleBufferedPanel();

            tab.Controls.Add(DarkTheme.CreateLabel("Profiles", 18, 15, DarkTheme.SectionFont, DarkTheme.Text));
            Button btnAutoTune = DarkTheme.CreateButton("Auto-Tune", DarkTheme.Success, 514, 10, 156, 30);
            btnAutoTune.Click += delegate(object s, EventArgs e) { HandleAutoTuneClicked(); };
            tab.Controls.Add(btnAutoTune);

            _cardMaxFps = CreatePresetCard(
                "Max FPS",
                "Maximum frame rate.\nD3D11, low textures,\nCSG 0, gray sky, 0.5ms.",
                18, 48, 209, 88, "MaxFps", DarkTheme.Accent);

            _cardCompetitive = CreatePresetCard(
                "Competitive",
                "Low latency.\nD3D11, low textures,\n240 FPS cap, 0.5ms.",
                239, 48, 209, 88, "Competitive", DarkTheme.Success);

            _cardBalanced = CreatePresetCard(
                "Balanced",
                "Clean visuals.\nAuto API, 144 FPS cap,\nstandard lighting.",
                460, 48, 210, 88, "Balanced", DarkTheme.Muted);

            tab.Controls.AddRange(new Control[] { _cardMaxFps, _cardCompetitive, _cardBalanced });

            Panel actionCard = DarkTheme.CreateCard(18, 146, 652, 118);
            actionCard.Controls.Add(DarkTheme.CreateLabel("Launch & Quick Join", 14, 10, DarkTheme.SectionFont, DarkTheme.Text));

            Button btnLaunchApp = DarkTheme.CreateButton("Launch Roblox", DarkTheme.Accent, 14, 38, 206, 36);
            btnLaunchApp.Click += delegate(object s, EventArgs e) { HandleLaunchClicked(null, true); };

            Button btnApplyOnly = DarkTheme.CreateButton("Apply Settings", DarkTheme.Success, 230, 38, 200, 36);
            btnApplyOnly.Click += delegate(object s, EventArgs e) { HandleApplyOnlyClicked(); };

            Button btnBoostLive = DarkTheme.CreateButton("Boost Live", DarkTheme.Warning, 440, 38, 198, 36);
            btnBoostLive.ForeColor = Color.FromArgb(11, 14, 20);
            btnBoostLive.Click += delegate(object s, EventArgs e) { HandleBoostRunningClicked(); };

            actionCard.Controls.Add(DarkTheme.CreateLabel("Place ID / URI:", 14, 86, DarkTheme.SmallFont, DarkTheme.Muted));
            _txtQuickJoin = DarkTheme.CreateTextBox(112, 82, 412, 24);
            Button btnQuickJoin = DarkTheme.CreateButton("Join", DarkTheme.CardHover, 534, 81, 104, 26);
            btnQuickJoin.Click += delegate(object s, EventArgs e)
            {
                string target = _txtQuickJoin.Text.Trim();
                if (string.IsNullOrEmpty(target))
                {
                    SetBanner("Enter a numeric Place ID or roblox:// URI first.", DarkTheme.Warning);
                    return;
                }
                HandleLaunchClicked(target, false);
            };

            actionCard.Controls.AddRange(new Control[]
            {
                btnLaunchApp, btnApplyOnly, btnBoostLive, _txtQuickJoin, btnQuickJoin
            });
            tab.Controls.Add(actionCard);

            Panel statusCard = DarkTheme.CreateAccentCard(18, 274, 652, 204, DarkTheme.Accent);
            statusCard.Controls.Add(DarkTheme.CreateLabel("Status & Server Region", 14, 12, DarkTheme.SectionFont, DarkTheme.Text));

            _lblHardwareSummary = DarkTheme.CreateLabel("Scanning...", 14, 38, DarkTheme.SmallFont, DarkTheme.Muted);
            _lblHardwareSummary.AutoSize = false;
            _lblHardwareSummary.Size = new Size(624, 56);
            statusCard.Controls.Add(_lblHardwareSummary);

            Panel divider = new Panel();
            divider.Location = new Point(14, 102);
            divider.Size = new Size(624, 1);
            divider.BackColor = DarkTheme.Border;
            statusCard.Controls.Add(divider);

            statusCard.Controls.Add(DarkTheme.CreateLabel("Preferred Region:", 14, 118, DarkTheme.SmallFont, DarkTheme.Muted));
            _cmbPreferredRegion = DarkTheme.CreateComboBox(126, 114, 74, new string[] { "NA", "EU", "SA", "APAC", "Any" });
            _cmbPreferredRegion.SelectedIndexChanged += delegate(object s, EventArgs e)
            {
                if (_isBinding) return;
                ReadControlsIntoConfig(false);
                ConfigStore.Save(_config);
                if (_lastDetectedServer != null && _lastDetectedServer.Found)
                {
                    UpdateRegionDisplay(_lastDetectedServer);
                }
            };

            _lblRegionPill = DarkTheme.CreatePillLabel("NO SERVER", DarkTheme.InputBg, DarkTheme.Muted, 210, 114, 118, 24);
            Button btnCheckServer = DarkTheme.CreateButton("Check Server", DarkTheme.CardHover, 338, 112, 116, 28);
            btnCheckServer.Click += delegate(object s, EventArgs e) { HandleDetectLiveServerAsync(); };

            _chkAutoWatchLog = DarkTheme.CreateCheckBox("Auto-watch (3s)", 468, 116, 140);
            _chkAutoWatchLog.CheckedChanged += delegate(object s, EventArgs e) { ToggleLogWatcher(_chkAutoWatchLog.Checked); };

            _lblRegionDetails = DarkTheme.CreateLabel(
                "Click 'Check Server' while in-game to inspect connected server location.",
                14, 152, DarkTheme.SmallFont, DarkTheme.Muted);
            _lblRegionDetails.AutoSize = false;
            _lblRegionDetails.Size = new Size(624, 38);

            statusCard.Controls.AddRange(new Control[]
            {
                _cmbPreferredRegion, _lblRegionPill, btnCheckServer, _chkAutoWatchLog, _lblRegionDetails
            });
            tab.Controls.Add(statusCard);

            return tab;
        }

        private Panel CreatePresetCard(string title, string desc, int x, int y, int w, int h, string presetKey, Color stripeColor)
        {
            DoubleBufferedPanel card = new DoubleBufferedPanel();
            card.Location = new Point(x, y);
            card.Size = new Size(w, h);
            card.BackColor = DarkTheme.Card;
            card.Cursor = Cursors.Hand;
            card.Tag = presetKey;
            card.Paint += delegate(object s, PaintEventArgs e)
            {
                bool active = string.Equals(_config.Profile, presetKey, StringComparison.OrdinalIgnoreCase);
                Color borderCol = active ? DarkTheme.BorderActive : DarkTheme.Border;
                int thickness = active ? 2 : 1;
                using (Pen pen = new Pen(borderCol, thickness))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
                }
                if (active)
                {
                    using (SolidBrush brush = new SolidBrush(stripeColor))
                    {
                        e.Graphics.FillRectangle(brush, 1, 1, card.Width - 2, 3);
                    }
                }
            };

            Label lblTitle = DarkTheme.CreateLabel(title, 12, 10, DarkTheme.UiBold, DarkTheme.Text);
            Label lblDesc = DarkTheme.CreateLabel(desc, 12, 32, DarkTheme.SmallFont, DarkTheme.Muted);

            EventHandler onClick = delegate(object s, EventArgs e)
            {
                _config = NanoConfig.CreatePreset(presetKey);
                ConfigStore.Save(_config);
                BindConfigToControls();
                RefreshEnvironmentStatus();
                SetBanner(string.Format("Switched to {0} preset.", title), DarkTheme.Accent);
            };
            EventHandler onEnter = delegate(object s, EventArgs e) { card.BackColor = DarkTheme.CardHover; };
            EventHandler onLeave = delegate(object s, EventArgs e) { card.BackColor = DarkTheme.Card; };

            card.Click += onClick;
            lblTitle.Click += onClick;
            lblDesc.Click += onClick;
            card.MouseEnter += onEnter;
            lblTitle.MouseEnter += onEnter;
            lblDesc.MouseEnter += onEnter;
            card.MouseLeave += onLeave;

            card.Controls.Add(lblTitle);
            card.Controls.Add(lblDesc);
            return card;
        }

        private Panel BuildGraphicsTab()
        {
            Panel tab = new DoubleBufferedPanel();

            Panel leftCard = DarkTheme.CreateCard(18, 12, 368, 466);
            leftCard.Controls.Add(DarkTheme.CreateLabel("Allowlisted FastFlags & Client XML", 14, 10, DarkTheme.SectionFont, DarkTheme.Text));

            int y = 38;
            leftCard.Controls.Add(DarkTheme.CreateLabel("Graphics API:", 14, y + 3, DarkTheme.SmallFont, DarkTheme.Muted));
            _cmbGraphicsApi = DarkTheme.CreateComboBox(108, y, 104, new string[] { "Auto", "D3D11", "Vulkan", "OpenGL" });
            leftCard.Controls.Add(_cmbGraphicsApi);

            leftCard.Controls.Add(DarkTheme.CreateLabel("MSAA:", 224, y + 3, DarkTheme.SmallFont, DarkTheme.Muted));
            _cmbMsaa = DarkTheme.CreateComboBox(272, y, 80, new string[] { "-1", "0", "1", "2", "4" });
            leftCard.Controls.Add(_cmbMsaa);

            y += 30;
            _chkTexOverride = DarkTheme.CreateCheckBox("Texture Quality", 14, y, 144);
            _cmbTexQuality = DarkTheme.CreateComboBox(166, y - 2, 186, new string[] { "0 - Lowest", "1 - Low", "2 - Medium", "3 - High" });
            leftCard.Controls.Add(_chkTexOverride);
            leftCard.Controls.Add(_cmbTexQuality);

            y += 30;
            _chkCsgLod = DarkTheme.CreateCheckBox("CSG LOD:", 14, y, 100);
            _txtCsgDist = DarkTheme.CreateTextBox(122, y - 1, 50, 22);
            _txtCsgL12 = DarkTheme.CreateTextBox(180, y - 1, 50, 22);
            _txtCsgL23 = DarkTheme.CreateTextBox(238, y - 1, 50, 22);
            _txtCsgL34 = DarkTheme.CreateTextBox(296, y - 1, 56, 22);
            leftCard.Controls.AddRange(new Control[] { _chkCsgLod, _txtCsgDist, _txtCsgL12, _txtCsgL23, _txtCsgL34 });

            y += 28;
            leftCard.Controls.Add(DarkTheme.CreateLabel("FRM Quality (0=Auto, 1-21):", 14, y + 3, DarkTheme.SmallFont, DarkTheme.Muted));
            _txtFrmOverride = DarkTheme.CreateTextBox(198, y, 56, 22);
            leftCard.Controls.Add(_txtFrmOverride);

            y += 28;
            _chkDisableGrass = DarkTheme.CreateCheckBox("Disable Grass & Grass Motion", 14, y, 310);
            leftCard.Controls.Add(_chkDisableGrass);

            y += 24;
            _chkPauseVoxelizer = DarkTheme.CreateCheckBox("Pause Voxelizer (Max FPS lighting)", 14, y, 310);
            leftCard.Controls.Add(_chkPauseVoxelizer);

            y += 24;
            _chkGraySky = DarkTheme.CreateCheckBox("Flat Gray Sky (FFlagDebugSkyGray)", 14, y, 310);
            leftCard.Controls.Add(_chkGraySky);

            y += 24;
            _chkAltEnter = DarkTheme.CreateCheckBox("Alt+Enter Exclusive Fullscreen", 14, y, 310);
            leftCard.Controls.Add(_chkAltEnter);

            y += 24;
            _chkDisableDpiFlag = DarkTheme.CreateCheckBox("Disable Client DPI Scaling", 14, y, 310);
            leftCard.Controls.Add(_chkDisableDpiFlag);

            y += 32;
            leftCard.Controls.Add(DarkTheme.CreateLabel("GlobalBasicSettings_13.xml Sync", 14, y, DarkTheme.SectionFont, DarkTheme.Text));
            y += 24;
            _chkSyncXml = DarkTheme.CreateCheckBox("Sync Official Roblox XML Preferences", 14, y, 310);
            leftCard.Controls.Add(_chkSyncXml);

            y += 28;
            leftCard.Controls.Add(DarkTheme.CreateLabel("FPS Cap:", 14, y + 3, DarkTheme.SmallFont, DarkTheme.Muted));
            _cmbFpsCap = DarkTheme.CreateComboBox(74, y, 88, new string[] { "0", "60", "100", "120", "144", "180", "200", "240", "360" });
            leftCard.Controls.Add(_cmbFpsCap);

            leftCard.Controls.Add(DarkTheme.CreateLabel("Quality (0-10):", 174, y + 3, DarkTheme.SmallFont, DarkTheme.Muted));
            _cmbSavedQuality = DarkTheme.CreateComboBox(272, y, 80, new string[] { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9", "10" });
            leftCard.Controls.Add(_cmbSavedQuality);

            y += 30;
            _chkReducedMotion = DarkTheme.CreateCheckBox("Reduced Motion", 14, y, 126);
            _chkDisableVr = DarkTheme.CreateCheckBox("Disable VR", 148, y, 96);
            _chkLaunchFullscreen = DarkTheme.CreateCheckBox("Fullscreen", 252, y, 102);
            leftCard.Controls.AddRange(new Control[] { _chkReducedMotion, _chkDisableVr, _chkLaunchFullscreen });

            y += 24;
            _chkDisableMicroProfiler = DarkTheme.CreateCheckBox("Disable MicroProfiler Web Server", 14, y, 310);
            leftCard.Controls.Add(_chkDisableMicroProfiler);

            Panel rightCard = DarkTheme.CreateCard(398, 12, 272, 466);
            rightCard.Controls.Add(DarkTheme.CreateLabel("ClientAppSettings.json", 14, 12, DarkTheme.SectionFont, DarkTheme.Text));
            rightCard.Controls.Add(DarkTheme.CreatePillLabel("Allowlisted", DarkTheme.InputBg, DarkTheme.Success, 178, 11, 80, 22));

            _txtJsonPreview = new TextBox();
            _txtJsonPreview.Location = new Point(14, 42);
            _txtJsonPreview.Size = new Size(244, 372);
            _txtJsonPreview.Multiline = true;
            _txtJsonPreview.ReadOnly = true;
            _txtJsonPreview.ScrollBars = ScrollBars.Vertical;
            _txtJsonPreview.BackColor = DarkTheme.InputBg;
            _txtJsonPreview.ForeColor = Color.FromArgb(148, 226, 213);
            _txtJsonPreview.BorderStyle = BorderStyle.FixedSingle;
            _txtJsonPreview.Font = DarkTheme.MonoFont;
            rightCard.Controls.Add(_txtJsonPreview);

            Button btnCopyJson = DarkTheme.CreateButton("Copy", DarkTheme.CardHover, 14, 424, 114, 30);
            btnCopyJson.Click += delegate(object s, EventArgs e)
            {
                Clipboard.SetText(_txtJsonPreview.Text);
                SetBanner("Copied ClientAppSettings.json to clipboard.", DarkTheme.Success);
            };
            Button btnApplyNow = DarkTheme.CreateButton("Apply", DarkTheme.Accent, 140, 424, 118, 30);
            btnApplyNow.Click += delegate(object s, EventArgs e) { HandleApplyOnlyClicked(); };
            rightCard.Controls.Add(btnCopyJson);
            rightCard.Controls.Add(btnApplyNow);

            tab.Controls.Add(leftCard);
            tab.Controls.Add(rightCard);

            WireFastFlagControlEvents();
            return tab;
        }

        private Panel BuildBoostTab()
        {
            Panel tab = new DoubleBufferedPanel();

            Panel gpuCard = DarkTheme.CreateCard(18, 12, 652, 156);
            gpuCard.Controls.Add(DarkTheme.CreateLabel("Windows & Display (Per-User, Non-Admin)", 14, 10, DarkTheme.SectionFont, DarkTheme.Text));
            _chkHighPerfGpu = DarkTheme.CreateCheckBox("Force High-Performance GPU (DirectX GpuPreference)", 14, 38, 460);
            _chkDisplayCompat = DarkTheme.CreateCheckBox("Disable Fullscreen Optimizations & Override High DPI Scaling", 14, 66, 460);
            _chkEnableGameModeDvr = DarkTheme.CreateCheckBox("Enable Windows Game Mode & Disable Xbox GameDVR (backed up)", 14, 94, 460);
            _chkDisableTransparency = DarkTheme.CreateCheckBox("Disable Windows Transparency Effects (lighter DWM composition)", 14, 122, 460);

            Button btnRestoreGaming = DarkTheme.CreateButton("Restore Defaults", DarkTheme.CardHover, 494, 34, 144, 30);
            btnRestoreGaming.Click += delegate(object s, EventArgs e)
            {
                string msg = WindowsOptimizer.RestoreWindowsGamingTweaks();
                RefreshEnvironmentStatus();
                SetBanner(msg, DarkTheme.Success);
            };

            Button btnOpenNvcp = DarkTheme.CreateButton("NVIDIA Panel", DarkTheme.CardHover, 494, 72, 144, 30);
            btnOpenNvcp.Click += delegate(object s, EventArgs e) { OpenNvidiaControlPanel(); };

            Button btnNvidiaTips = DarkTheme.CreateButton("3D Guide", DarkTheme.CardHover, 494, 110, 144, 30);
            btnNvidiaTips.Click += delegate(object s, EventArgs e) { ShowNvidiaTipsDialog(); };

            gpuCard.Controls.AddRange(new Control[]
            {
                _chkHighPerfGpu, _chkDisplayCompat, _chkEnableGameModeDvr, _chkDisableTransparency,
                btnRestoreGaming, btnOpenNvcp, btnNvidiaTips
            });

            Panel sessionCard = DarkTheme.CreateCard(18, 178, 652, 254);
            sessionCard.Controls.Add(DarkTheme.CreateLabel("Live Session Engine (Hyperion-Safe, Auto-Restored on Exit)", 14, 10, DarkTheme.SectionFont, DarkTheme.Text));

            sessionCard.Controls.Add(DarkTheme.CreateLabel("Priority:", 14, 42, DarkTheme.UiFont, DarkTheme.Muted));
            _cmbPriority = DarkTheme.CreateComboBox(78, 39, 136, new string[] { "Normal", "AboveNormal", "High" });
            sessionCard.Controls.Add(DarkTheme.CreateLabel("Affinity:", 238, 42, DarkTheme.UiFont, DarkTheme.Muted));
            _cmbAffinity = DarkTheme.CreateComboBox(300, 39, 136, new string[] { "AllCores", "SkipCore0" });

            _chkSchedMemIo = DarkTheme.CreateCheckBox("Disable Windows 11 EcoQoS & Protect Memory / I/O Priority", 14, 74, 560);
            _chkTimerPower = DarkTheme.CreateCheckBox("0.5ms Sub-Millisecond Timer & Auto-Switch High Performance Power Plan", 14, 102, 590);
            _chkWifiLowLatency = DarkTheme.CreateCheckBox("Wi-Fi Streaming Low-Latency Mode (disable background scan spikes)", 14, 130, 560);
            _chkRamGuard = DarkTheme.CreateCheckBox("Trim Background RAM + Continuous RAM Guard (< 1.3 GB free)", 14, 158, 560);
            _chkCpuThrottle = DarkTheme.CreateCheckBox("Throttle Background Apps CPU", 14, 186, 260);
            _chkThrottleBrowsers = DarkTheme.CreateCheckBox("Also throttle Browsers", 292, 186, 220);

            _chkSyncBloxstrap = DarkTheme.CreateCheckBox("Sync FastFlags to Bloxstrap if present", 14, 218, 290);
            _chkUpdateOnLaunch = DarkTheme.CreateCheckBox("Check updates on launch", 320, 218, 220);

            sessionCard.Controls.AddRange(new Control[]
            {
                _cmbPriority, _cmbAffinity,
                _chkSchedMemIo, _chkTimerPower, _chkWifiLowLatency, _chkRamGuard,
                _chkCpuThrottle, _chkThrottleBrowsers, _chkSyncBloxstrap, _chkUpdateOnLaunch
            });

            tab.Controls.Add(DarkTheme.CreateLabel("Session watchers exit automatically with 0 MB overhead when Roblox closes.", 18, 450, DarkTheme.SmallFont, DarkTheme.Muted));
            Button btnApplyOs = DarkTheme.CreateButton("Save & Apply", DarkTheme.Accent, 514, 442, 156, 34);
            btnApplyOs.Click += delegate(object s, EventArgs e) { HandleApplyOnlyClicked(); };

            tab.Controls.AddRange(new Control[] { gpuCard, sessionCard, btnApplyOs });

            EventHandler onChanged = delegate(object s, EventArgs e)
            {
                if (_isBinding) return;
                ReadControlsIntoConfig(true);
                ConfigStore.Save(_config);
                RefreshEnvironmentStatus();
            };

            _chkHighPerfGpu.CheckedChanged += onChanged;
            _chkEnableGameModeDvr.CheckedChanged += onChanged;
            _chkDisableTransparency.CheckedChanged += onChanged;
            _cmbPriority.SelectedIndexChanged += onChanged;
            _cmbAffinity.SelectedIndexChanged += onChanged;
            _chkWifiLowLatency.CheckedChanged += onChanged;
            _chkCpuThrottle.CheckedChanged += onChanged;
            _chkThrottleBrowsers.CheckedChanged += onChanged;
            _chkSyncBloxstrap.CheckedChanged += onChanged;
            _chkUpdateOnLaunch.CheckedChanged += onChanged;

            _chkDisplayCompat.CheckedChanged += delegate(object s, EventArgs e)
            {
                if (_isBinding) return;
                _config.DisableFullscreenOptimizations = _chkDisplayCompat.Checked;
                _config.DisableDpiScalingCompat = _chkDisplayCompat.Checked;
                _config.Profile = "Custom";
                RefreshPresetCards();
                ConfigStore.Save(_config);
                RefreshEnvironmentStatus();
            };

            _chkSchedMemIo.CheckedChanged += delegate(object s, EventArgs e)
            {
                if (_isBinding) return;
                _config.DisableEcoQos = _chkSchedMemIo.Checked;
                _config.EnableMemoryAndIoPriority = _chkSchedMemIo.Checked;
                _config.Profile = "Custom";
                RefreshPresetCards();
                ConfigStore.Save(_config);
                RefreshEnvironmentStatus();
            };

            _chkTimerPower.CheckedChanged += delegate(object s, EventArgs e)
            {
                if (_isBinding) return;
                _config.EnableTimerResolutionWatcher = _chkTimerPower.Checked;
                _config.EnableSubMsTimerResolution = _chkTimerPower.Checked;
                _config.SwitchHighPerfPowerPlan = _chkTimerPower.Checked;
                _config.Profile = "Custom";
                RefreshPresetCards();
                ConfigStore.Save(_config);
                RefreshEnvironmentStatus();
            };

            _chkRamGuard.CheckedChanged += delegate(object s, EventArgs e)
            {
                if (_isBinding) return;
                _config.EnableBackgroundRamTrim = _chkRamGuard.Checked;
                _config.EnableContinuousRamGuard = _chkRamGuard.Checked;
                _config.Profile = "Custom";
                RefreshPresetCards();
                ConfigStore.Save(_config);
                RefreshEnvironmentStatus();
            };

            return tab;
        }

        private Panel BuildSystemTab()
        {
            Panel tab = new DoubleBufferedPanel();

            Panel protoCard = DarkTheme.CreateCard(18, 12, 652, 108);
            protoCard.Controls.Add(DarkTheme.CreateLabel("URI Protocol Handler (roblox-player: & roblox:)", 14, 10, DarkTheme.SectionFont, DarkTheme.Text));
            _lblProtocolDetails = DarkTheme.CreateLabel("Checking...", 14, 34, DarkTheme.SmallFont, DarkTheme.Muted);
            _lblProtocolDetails.AutoSize = false;
            _lblProtocolDetails.Size = new Size(624, 32);

            Button btnRegister = DarkTheme.CreateButton("Register NanoBlox", DarkTheme.Accent, 14, 68, 180, 30);
            btnRegister.Click += delegate(object s, EventArgs e)
            {
                ProtocolRegistrar.Register(Application.ExecutablePath);
                RefreshEnvironmentStatus();
                SetBanner("Registered NanoBlox as protocol handler (previous handler backed up).", DarkTheme.Success);
            };

            Button btnRestoreProto = DarkTheme.CreateButton("Restore Previous", DarkTheme.CardHover, 206, 68, 180, 30);
            btnRestoreProto.Click += delegate(object s, EventArgs e)
            {
                string msg = ProtocolRegistrar.RestorePrevious();
                RefreshEnvironmentStatus();
                SetBanner(msg, DarkTheme.Success);
            };

            protoCard.Controls.AddRange(new Control[] { _lblProtocolDetails, btnRegister, btnRestoreProto });

            Panel updCard = DarkTheme.CreateCard(18, 130, 652, 92);
            updCard.Controls.Add(DarkTheme.CreateLabel("Roblox Client Version & Official Updater", 14, 10, DarkTheme.SectionFont, DarkTheme.Text));
            _lblUpdateDetails = DarkTheme.CreateLabel("Click 'Check for Updates' to query clientsettingscdn.roblox.com.", 14, 34, DarkTheme.SmallFont, DarkTheme.Muted);
            _lblUpdateDetails.AutoSize = false;
            _lblUpdateDetails.Size = new Size(624, 18);

            Button btnCheckUpdate = DarkTheme.CreateButton("Check for Updates", DarkTheme.CardHover, 14, 54, 160, 28);
            btnCheckUpdate.Click += delegate(object s, EventArgs e) { HandleCheckUpdatesAsync(); };

            _btnRunUpdater = DarkTheme.CreateButton("Run Official Updater", DarkTheme.Success, 186, 54, 175, 28);
            _btnRunUpdater.Enabled = false;
            _btnRunUpdater.Click += delegate(object s, EventArgs e)
            {
                RobloxInstallation cur = RobloxLocator.FindPrimaryInstallation();
                string msg;
                bool ok = RobloxLocator.RunOfficialUpdater(cur, out msg);
                if (ok)
                {
                    LaunchEngine.ApplyOptimizations(_config);
                    RefreshEnvironmentStatus();
                }
                SetBanner(msg, ok ? DarkTheme.Success : DarkTheme.Danger);
            };

            updCard.Controls.AddRange(new Control[] { _lblUpdateDetails, btnCheckUpdate, _btnRunUpdater });

            Panel bloatCard = DarkTheme.CreateCard(18, 232, 652, 246);
            bloatCard.Controls.Add(DarkTheme.CreateLabel("Safe Cache & Shader Cleaner", 14, 10, DarkTheme.SectionFont, DarkTheme.Text));
            bloatCard.Controls.Add(DarkTheme.CreateLabel("Safety guarantee: Active player version and all Roblox Studio versions remain untouched.", 14, 32, DarkTheme.SmallFont, DarkTheme.Success));

            _chkBloatList = new CheckedListBox();
            _chkBloatList.Location = new Point(14, 54);
            _chkBloatList.Size = new Size(624, 142);
            _chkBloatList.BackColor = DarkTheme.InputBg;
            _chkBloatList.ForeColor = DarkTheme.Text;
            _chkBloatList.BorderStyle = BorderStyle.FixedSingle;
            _chkBloatList.CheckOnClick = true;
            _chkBloatList.Font = DarkTheme.SmallFont;

            Button btnScanBloat = DarkTheme.CreateButton("Scan Cache", DarkTheme.Accent, 14, 204, 130, 30);
            btnScanBloat.Click += delegate(object s, EventArgs e) { HandleScanBloat(); };

            Button btnCleanBloat = DarkTheme.CreateButton("Clean Selected", DarkTheme.Danger, 156, 204, 145, 30);
            btnCleanBloat.Click += delegate(object s, EventArgs e) { HandleCleanBloat(); };

            _lblBloatSummary = DarkTheme.CreateLabel("Click 'Scan Cache' to inspect reclaimable space.", 314, 211, DarkTheme.SmallFont, DarkTheme.Muted);

            bloatCard.Controls.AddRange(new Control[] { _chkBloatList, btnScanBloat, btnCleanBloat, _lblBloatSummary });

            tab.Controls.AddRange(new Control[] { protoCard, updCard, bloatCard });
            return tab;
        }

        private void WireFastFlagControlEvents()
        {
            EventHandler onChange = delegate(object s, EventArgs e)
            {
                if (_isBinding) return;
                ReadControlsIntoConfig(true);
                UpdateJsonPreview();
                ConfigStore.Save(_config);
                RefreshEnvironmentStatus();
            };

            _cmbGraphicsApi.SelectedIndexChanged += onChange;
            _chkTexOverride.CheckedChanged += onChange;
            _cmbTexQuality.SelectedIndexChanged += onChange;
            _cmbMsaa.SelectedIndexChanged += onChange;
            _chkCsgLod.CheckedChanged += onChange;
            _txtCsgDist.TextChanged += onChange;
            _txtCsgL12.TextChanged += onChange;
            _txtCsgL23.TextChanged += onChange;
            _txtCsgL34.TextChanged += onChange;
            _txtFrmOverride.TextChanged += onChange;
            _chkDisableGrass.CheckedChanged += onChange;
            _chkPauseVoxelizer.CheckedChanged += onChange;
            _chkGraySky.CheckedChanged += onChange;
            _chkAltEnter.CheckedChanged += onChange;
            _chkDisableDpiFlag.CheckedChanged += onChange;
            _chkSyncXml.CheckedChanged += onChange;
            _chkLaunchFullscreen.CheckedChanged += onChange;
            _cmbFpsCap.SelectedIndexChanged += onChange;
            _cmbSavedQuality.SelectedIndexChanged += onChange;
            _chkReducedMotion.CheckedChanged += onChange;
            _chkDisableVr.CheckedChanged += onChange;
            _chkDisableMicroProfiler.CheckedChanged += onChange;
        }

        private void SelectTab(int index)
        {
            _activeTab = index;
            for (int i = 0; i < _tabPanels.Length; i++)
            {
                _tabPanels[i].Visible = (i == index);
                _navButtons[i].BackColor = (i == index) ? DarkTheme.Card : DarkTheme.Sidebar;
                _navButtons[i].ForeColor = (i == index) ? DarkTheme.Text : DarkTheme.Muted;
                _navButtons[i].Invalidate();
            }
        }

        private void BindConfigToControls()
        {
            _isBinding = true;
            try
            {
                SelectComboValue(_cmbPreferredRegion, _config.PreferredRegion);
                SelectComboValue(_cmbGraphicsApi, _config.GraphicsApi);
                _chkTexOverride.Checked = _config.TextureQualityOverrideEnabled;
                if (_config.TextureQualityOverride >= 0 && _config.TextureQualityOverride < _cmbTexQuality.Items.Count)
                {
                    _cmbTexQuality.SelectedIndex = _config.TextureQualityOverride;
                }
                SelectComboValue(_cmbMsaa, _config.ForceMsaaSamples.ToString());

                _chkCsgLod.Checked = _config.EnableCsgLodOverride;
                _txtCsgDist.Text = _config.CsgLodDistance.ToString();
                _txtCsgL12.Text = _config.CsgLodL12.ToString();
                _txtCsgL23.Text = _config.CsgLodL23.ToString();
                _txtCsgL34.Text = _config.CsgLodL34.ToString();
                _txtFrmOverride.Text = _config.FrmQualityLevelOverride.ToString();

                _chkDisableGrass.Checked = _config.DisableGrass;
                _chkPauseVoxelizer.Checked = _config.PauseVoxelizer;
                _chkGraySky.Checked = _config.GraySky;
                _chkAltEnter.Checked = _config.AltEnterFullscreen;
                _chkDisableDpiFlag.Checked = _config.DisableDpiScale;

                _chkSyncXml.Checked = _config.SyncGlobalBasicSettings;
                _chkLaunchFullscreen.Checked = _config.LaunchFullscreen;
                SelectComboValue(_cmbFpsCap, _config.FramerateCap.ToString());
                SelectComboValue(_cmbSavedQuality, _config.SavedQualityLevel.ToString());
                _chkReducedMotion.Checked = _config.ReducedMotion;
                _chkDisableVr.Checked = _config.DisableVr;
                _chkDisableMicroProfiler.Checked = _config.DisableMicroProfiler;

                _chkHighPerfGpu.Checked = _config.ForceHighPerfGpu;
                _chkDisplayCompat.Checked = _config.DisableFullscreenOptimizations && _config.DisableDpiScalingCompat;
                _chkEnableGameModeDvr.Checked = _config.EnableGameModeAndDisableDvr;
                _chkDisableTransparency.Checked = _config.DisableWindowsTransparency;
                SelectComboValue(_cmbPriority, _config.ProcessPriority);
                SelectComboValue(_cmbAffinity, _config.AffinityMode);
                _chkSchedMemIo.Checked = _config.DisableEcoQos && _config.EnableMemoryAndIoPriority;
                _chkTimerPower.Checked = _config.EnableSubMsTimerResolution || _config.SwitchHighPerfPowerPlan;
                _chkWifiLowLatency.Checked = _config.EnableWifiLowLatencyMode;
                _chkRamGuard.Checked = _config.EnableContinuousRamGuard;
                _chkCpuThrottle.Checked = _config.EnableBackgroundCpuThrottle;
                _chkThrottleBrowsers.Checked = _config.ThrottleBrowsersDuringGame;
                _chkSyncBloxstrap.Checked = _config.SyncBloxstrapVersionIfPresent;
                _chkUpdateOnLaunch.Checked = _config.CheckUpdatesOnLaunch;

                UpdateJsonPreview();
                RefreshPresetCards();
            }
            finally
            {
                _isBinding = false;
            }
        }

        private void ReadControlsIntoConfig(bool markCustomIfModified)
        {
            if (markCustomIfModified)
            {
                _config.Profile = "Custom";
                RefreshPresetCards();
            }

            if (_cmbPreferredRegion.SelectedItem != null) _config.PreferredRegion = _cmbPreferredRegion.SelectedItem.ToString();
            if (_cmbGraphicsApi.SelectedItem != null) _config.GraphicsApi = _cmbGraphicsApi.SelectedItem.ToString();
            _config.TextureQualityOverrideEnabled = _chkTexOverride.Checked;
            if (_cmbTexQuality.SelectedIndex >= 0) _config.TextureQualityOverride = _cmbTexQuality.SelectedIndex;

            int msaaVal;
            if (_cmbMsaa.SelectedItem != null && int.TryParse(_cmbMsaa.SelectedItem.ToString(), out msaaVal))
            {
                _config.ForceMsaaSamples = msaaVal;
            }

            _config.EnableCsgLodOverride = _chkCsgLod.Checked;
            _config.CsgLodDistance = ParseIntOrDefault(_txtCsgDist.Text, _config.CsgLodDistance);
            _config.CsgLodL12 = ParseIntOrDefault(_txtCsgL12.Text, _config.CsgLodL12);
            _config.CsgLodL23 = ParseIntOrDefault(_txtCsgL23.Text, _config.CsgLodL23);
            _config.CsgLodL34 = ParseIntOrDefault(_txtCsgL34.Text, _config.CsgLodL34);
            _config.FrmQualityLevelOverride = ParseIntOrDefault(_txtFrmOverride.Text, _config.FrmQualityLevelOverride);

            _config.DisableGrass = _chkDisableGrass.Checked;
            _config.PauseVoxelizer = _chkPauseVoxelizer.Checked;
            _config.GraySky = _chkGraySky.Checked;
            _config.AltEnterFullscreen = _chkAltEnter.Checked;
            _config.DisableDpiScale = _chkDisableDpiFlag.Checked;

            _config.SyncGlobalBasicSettings = _chkSyncXml.Checked;
            _config.LaunchFullscreen = _chkLaunchFullscreen.Checked;
            if (_cmbFpsCap.SelectedItem != null)
            {
                _config.FramerateCap = ParseIntOrDefault(_cmbFpsCap.SelectedItem.ToString(), _config.FramerateCap);
            }
            if (_cmbSavedQuality.SelectedItem != null)
            {
                _config.SavedQualityLevel = ParseIntOrDefault(_cmbSavedQuality.SelectedItem.ToString(), _config.SavedQualityLevel);
            }
            _config.ReducedMotion = _chkReducedMotion.Checked;
            _config.DisableVr = _chkDisableVr.Checked;
            _config.DisableMicroProfiler = _chkDisableMicroProfiler.Checked;

            _config.ForceHighPerfGpu = _chkHighPerfGpu.Checked;
            _config.EnableGameModeAndDisableDvr = _chkEnableGameModeDvr.Checked;
            _config.DisableWindowsTransparency = _chkDisableTransparency.Checked;
            if (_cmbPriority.SelectedItem != null) _config.ProcessPriority = _cmbPriority.SelectedItem.ToString();
            if (_cmbAffinity.SelectedItem != null) _config.AffinityMode = _cmbAffinity.SelectedItem.ToString();
            _config.EnableWifiLowLatencyMode = _chkWifiLowLatency.Checked;
            _config.EnableBackgroundCpuThrottle = _chkCpuThrottle.Checked;
            _config.ThrottleBrowsersDuringGame = _chkThrottleBrowsers.Checked;
            _config.SyncBloxstrapVersionIfPresent = _chkSyncBloxstrap.Checked;
            _config.CheckUpdatesOnLaunch = _chkUpdateOnLaunch.Checked;
        }

        private void SaveCurrentConfig()
        {
            ReadControlsIntoConfig(false);
            ConfigStore.Save(_config);
        }

        private void UpdateJsonPreview()
        {
            _txtJsonPreview.Text = FastFlagAllowlist.RenderJson(_config);
        }

        private void RefreshPresetCards()
        {
            if (_cardMaxFps != null) _cardMaxFps.Invalidate();
            if (_cardCompetitive != null) _cardCompetitive.Invalidate();
            if (_cardBalanced != null) _cardBalanced.Invalidate();
        }

        private void RefreshEnvironmentStatus()
        {
            _hardware = HardwareProfiler.Capture();

            RobloxInstallation install = RobloxLocator.FindPrimaryInstallation();
            ProtocolStatus proto = ProtocolRegistrar.GetStatus();

            _lblVersionBadge.Text = install != null
                ? string.Format("Client: {0}", install.VersionName)
                : "Client: Not Found";
            _lblProtocolBadge.Text = string.Format("Handler: {0}", proto.CurrentHandler);

            _lblProtocolDetails.Text = string.Format(
                "Active Handler: {0}  |  Backup Present: {1}\nCommand: {2}",
                proto.CurrentHandler,
                proto.HasBackup ? "Yes" : "No",
                string.IsNullOrEmpty(proto.Command) ? "(none)" : proto.Command);

            string netText = string.IsNullOrEmpty(_hardware.ConnectedWifiAdapter) ? "Ethernet" : "Wi-Fi";
            int activeFlags = FastFlagAllowlist.BuildFlagDictionary(_config).Count;
            List<string> recs = HardwareProfiler.BuildRecommendations(_hardware);
            string advisory = recs.Count > 0 ? recs[0] : "System ready.";

            _lblHardwareSummary.Text = string.Format(
                "System: {0} ({1}T) · {2:F1}/{3:F1} GB free · {4} Hz · {5} · Power: {6}\n" +
                "Active: {7} · {8} FastFlags · {9} FPS · 0.5ms={10} · WiFi-LL={11} · Guard={12}\n" +
                "Tip: {13}",
                _hardware.CpuName,
                _hardware.LogicalProcessors,
                _hardware.AvailableRamMb / 1024.0,
                _hardware.TotalRamMb / 1024.0,
                _hardware.RefreshRateHz,
                netText,
                _hardware.ActivePowerPlanName,
                _config.Profile,
                activeFlags,
                _config.FramerateCap,
                _config.EnableSubMsTimerResolution ? "On" : "Off",
                _config.EnableWifiLowLatencyMode ? "On" : "Off",
                _config.EnableContinuousRamGuard ? "On" : "Off",
                advisory);

            if (_lastDetectedServer != null && _lastDetectedServer.Found)
            {
                UpdateRegionDisplay(_lastDetectedServer);
            }
        }

        private void ToggleLogWatcher(bool enable)
        {
            if (enable)
            {
                if (_logWatchTimer == null)
                {
                    _logWatchTimer = new System.Windows.Forms.Timer();
                    _logWatchTimer.Interval = 3000;
                    _logWatchTimer.Tick += delegate(object s, EventArgs e) { HandleDetectLiveServerAsync(); };
                }
                _logWatchTimer.Start();
                HandleDetectLiveServerAsync();
            }
            else if (_logWatchTimer != null)
            {
                _logWatchTimer.Stop();
            }
        }

        private void HandleDetectLiveServerAsync()
        {
            if (_regionCheckInFlight) return;
            _regionCheckInFlight = true;

            ThreadPool.QueueUserWorkItem(delegate(object state)
            {
                ActiveServerInfo info = ServerSniper.ParseLatestRobloxLog();
                if (info.Found && !string.IsNullOrEmpty(info.ServerIp))
                {
                    IpGeoResult geo = ServerSniper.ResolveIpGeo(info.ServerIp, 2500);
                    info.CountryCode = geo.CountryCode;
                    info.RegionLabel = geo.DisplayLabel;
                }

                if (!IsDisposed)
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        _regionCheckInFlight = false;
                        _lastDetectedServer = info;
                        UpdateRegionDisplay(info);
                    });
                }
                else
                {
                    _regionCheckInFlight = false;
                }
            });
        }

        private void UpdateRegionDisplay(ActiveServerInfo info)
        {
            if (info == null || !info.Found)
            {
                _lblRegionPill.Text = "NO SERVER";
                _lblRegionPill.BackColor = DarkTheme.InputBg;
                _lblRegionPill.ForeColor = DarkTheme.Muted;
                _lblRegionDetails.Text = "No active or recent server connection found in Roblox logs.";
                return;
            }

            bool matches = ServerSniper.MatchesPreferredRegion(info.CountryCode, _config.PreferredRegion);
            if (string.IsNullOrEmpty(info.CountryCode))
            {
                _lblRegionPill.Text = "DETECTED";
                _lblRegionPill.BackColor = DarkTheme.InputBg;
                _lblRegionPill.ForeColor = DarkTheme.Warning;
            }
            else if (matches)
            {
                _lblRegionPill.Text = "LOCAL ✓";
                _lblRegionPill.BackColor = Color.FromArgb(16, 65, 48);
                _lblRegionPill.ForeColor = DarkTheme.Success;
            }
            else
            {
                _lblRegionPill.Text = "OUT OF REGION";
                _lblRegionPill.BackColor = Color.FromArgb(75, 22, 28);
                _lblRegionPill.ForeColor = DarkTheme.Danger;
            }

            _lblRegionDetails.Text = string.Format(
                "Location: {0}  |  Place: {1}  |  Server: {2}:{3}\nJob ID: {4}",
                string.IsNullOrEmpty(info.RegionLabel) ? "Unknown" : info.RegionLabel,
                string.IsNullOrEmpty(info.PlaceId) ? "?" : info.PlaceId,
                string.IsNullOrEmpty(info.ServerIp) ? "?" : info.ServerIp,
                string.IsNullOrEmpty(info.ServerPort) ? "?" : info.ServerPort,
                string.IsNullOrEmpty(info.JobId) ? "?" : info.JobId);
        }

        private void HandleAutoTuneClicked()
        {
            _hardware = HardwareProfiler.Capture();
            _config = NanoConfig.CreateHardwareTunedPreset(_hardware);
            ConfigStore.Save(_config);
            BindConfigToControls();
            RefreshEnvironmentStatus();
            SetBanner(
                string.Format(
                    "Auto-tuned for {0} threads, {1:F1} GB RAM, {2} Hz.",
                    _hardware.LogicalProcessors,
                    _hardware.TotalRamMb / 1024.0,
                    _hardware.RefreshRateHz),
                DarkTheme.Success);
        }

        private void HandleApplyOnlyClicked()
        {
            SaveCurrentConfig();
            ApplySummary summary = LaunchEngine.ApplyOptimizations(_config);
            RefreshEnvironmentStatus();
            SetBanner(summary.Message, summary.Success ? DarkTheme.Success : DarkTheme.Danger);
        }

        private void HandleBoostRunningClicked()
        {
            SaveCurrentConfig();
            string boostMsg;
            bool ok = LaunchEngine.BoostRunning(_config, false, out boostMsg);

            if (ok && LaunchEngine.RequiresSessionWatcher(_config))
            {
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo();
                    psi.FileName = Application.ExecutablePath;
                    psi.Arguments = "--boost";
                    psi.UseShellExecute = false;
                    Process.Start(psi);
                }
                catch
                {
                }
            }

            RefreshEnvironmentStatus();
            SetBanner(boostMsg, ok ? DarkTheme.Success : DarkTheme.Warning);
        }

        private void HandleLaunchClicked(string target, bool isAppMode)
        {
            SaveCurrentConfig();
            ApplySummary summary = LaunchEngine.ApplyOptimizations(_config);
            if (!summary.Success)
            {
                SetBanner(summary.Message, DarkTheme.Danger);
                return;
            }

            string cleanTarget = target != null ? target.Trim().Trim('"') : string.Empty;
            string args;
            if (isAppMode)
            {
                args = "--app";
            }
            else if (cleanTarget.StartsWith("roblox", StringComparison.OrdinalIgnoreCase))
            {
                args = string.Format("--launch \"{0}\"", cleanTarget);
            }
            else
            {
                args = string.Format("--play \"{0}\"", cleanTarget);
            }

            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = Application.ExecutablePath;
            psi.Arguments = args;
            psi.UseShellExecute = false;
            Process.Start(psi);

            RefreshEnvironmentStatus();
            SetBanner(
                string.Format("Launched Roblox ({0}) using {1} profile.", isAppMode ? "App" : cleanTarget, _config.Profile),
                DarkTheme.Success);
        }

        private void OpenNvidiaControlPanel()
        {
            try
            {
                string classicPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                    @"NVIDIA Corporation\Control Panel Client\nvcplui.exe");
                if (File.Exists(classicPath))
                {
                    Process.Start(classicPath);
                    return;
                }

                Process.Start("explorer.exe", @"shell:AppsFolder\NVIDIACorp.NVIDIAControlPanel_56jybvy8sckqj!NVIDIACorp.NVIDIAControlPanel");
            }
            catch
            {
                ShowNvidiaTipsDialog();
            }
        }

        private void ShowNvidiaTipsDialog()
        {
            MessageBox.Show(
                "NVIDIA Control Panel -> Manage 3D Settings:\n\n" +
                "Global Settings:\n" +
                "  • Shader Cache Size: 10 GB (avoids 1024 MB DXCache stutters)\n\n" +
                "Program Settings -> RobloxPlayerBeta.exe:\n" +
                "  • Low Latency Mode: Ultra\n" +
                "  • Power management mode: Prefer maximum performance\n" +
                "  • Texture filtering - Quality: High performance\n" +
                "  • Vertical sync: Off\n" +
                "  • Threaded optimization: On",
                "NVIDIA Recommended 3D Settings",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void HandleCheckUpdatesAsync()
        {
            _lblUpdateDetails.Text = "Querying clientsettingscdn.roblox.com...";
            _btnRunUpdater.Enabled = false;

            ThreadPool.QueueUserWorkItem(delegate(object state)
            {
                RobloxInstallation local = RobloxLocator.FindPrimaryInstallation();
                RemoteVersionInfo remote = RobloxLocator.CheckLatestVersion(3500);

                if (!IsDisposed)
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        if (!remote.Success)
                        {
                            _lblUpdateDetails.Text = "Update check failed: " + remote.ErrorMessage;
                            return;
                        }

                        string localVer = local != null ? local.VersionName : "(none)";
                        bool match = string.Equals(localVer, remote.ClientVersionUpload, StringComparison.OrdinalIgnoreCase);
                        _lblUpdateDetails.Text = match
                            ? string.Format("Up to date: {0} (v{1})", remote.ClientVersionUpload, remote.Version)
                            : string.Format("Update available! Local: {0} -> Latest: {1} (v{2})", localVer, remote.ClientVersionUpload, remote.Version);
                        _btnRunUpdater.Enabled = !match;
                    });
                }
            });
        }

        private void HandleScanBloat()
        {
            RobloxInstallation local = RobloxLocator.FindPrimaryInstallation();
            string activeVer = local != null ? local.VersionName : string.Empty;
            _scannedBloat = BloatCleaner.Scan(activeVer);

            _chkBloatList.Items.Clear();
            long totalBytes = 0;
            for (int i = 0; i < _scannedBloat.Count; i++)
            {
                BloatCategory cat = _scannedBloat[i];
                totalBytes += cat.TotalBytes;
                string line = string.Format("{0}  —  {1} ({2} items)", cat.Label, BloatCleaner.FormatBytes(cat.TotalBytes), cat.ItemCount);
                _chkBloatList.Items.Add(line, cat.DefaultChecked && cat.TotalBytes > 0);
            }

            _lblBloatSummary.Text = string.Format("Total reclaimable: {0}", BloatCleaner.FormatBytes(totalBytes));
        }

        private void HandleCleanBloat()
        {
            if (_scannedBloat == null || _scannedBloat.Count == 0)
            {
                SetBanner("Scan cache first before cleaning.", DarkTheme.Warning);
                return;
            }

            List<BloatCategory> selected = new List<BloatCategory>();
            long selectedBytes = 0;
            for (int i = 0; i < _chkBloatList.Items.Count; i++)
            {
                if (_chkBloatList.GetItemChecked(i) && i < _scannedBloat.Count)
                {
                    selected.Add(_scannedBloat[i]);
                    selectedBytes += _scannedBloat[i].TotalBytes;
                }
            }

            if (selected.Count == 0 || selectedBytes == 0)
            {
                SetBanner("No non-empty cache categories selected.", DarkTheme.Warning);
                return;
            }

            DialogResult confirm = MessageBox.Show(
                string.Format(
                    "Clean {0} across {1} categories?\n\nActive player version and all Roblox Studio versions will NOT be touched.",
                    BloatCleaner.FormatBytes(selectedBytes),
                    selected.Count),
                "Confirm Safe Cache Clean",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes)
            {
                return;
            }

            CleanResult res = BloatCleaner.Clean(selected);
            HandleScanBloat();
            RefreshEnvironmentStatus();
            SetBanner(
                string.Format(
                    "Freed {0} ({1} items deleted, {2} locked skipped).",
                    BloatCleaner.FormatBytes(res.BytesFreed),
                    res.ItemsDeleted,
                    res.SkippedLockedCount),
                DarkTheme.Success);
        }

        private void SetBanner(string text, Color color)
        {
            if (_lblBannerFeedback != null)
            {
                _lblBannerFeedback.Text = text;
                _lblBannerFeedback.ForeColor = color;
            }
        }

        private static void SelectComboValue(ComboBox cb, string value)
        {
            for (int i = 0; i < cb.Items.Count; i++)
            {
                if (string.Equals(cb.Items[i].ToString(), value, StringComparison.OrdinalIgnoreCase))
                {
                    cb.SelectedIndex = i;
                    return;
                }
            }
            if (cb.Items.Count > 0)
            {
                cb.SelectedIndex = 0;
            }
        }

        private static int ParseIntOrDefault(string text, int fallback)
        {
            int parsed;
            if (int.TryParse(text, out parsed))
            {
                return parsed;
            }
            return fallback;
        }
    }
}
