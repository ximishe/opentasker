using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Media;
using System.Windows.Forms;
using OpenTasker.Core;
using OpenTasker.Model;

namespace OpenTasker.UI
{
    public class MainForm : Form
    {
        private AppSettings _settings;
        private TaskMacro _currentMacro;
        private MacroSequence _currentSequence;
        private MacroSequenceForm _sequenceForm;
        private MacroRecorder _recorder;
        private MacroPlayer _player;
        private GlobalHotkeyHook _hotkeyHook;

        // UI Controls - Kompaktowy pasek z dużymi ikonkami w stylu TinyTask
        private Panel _toolbarPanel;
        private Button _btnOpen;
        private Button _btnSave;
        private Button _btnRecord;
        private Button _btnPlay;
        private Button _btnPrefs;
        private Button _btnMacros;
        private Button _btnSchedule;

        private Timer _scheduleTimer;
        private DateTime _nextIntervalTrigger;
        private string _lastTriggeredMinuteKey;

        private StatusStrip _statusStrip;
        private ToolStripStatusLabel _statusLabel;
        private ContextMenuStrip _prefsMenu;
        private ToolTip _toolTip;
        private NotifyIcon _trayIcon;
        private ContextMenuStrip _trayMenu;

        public MainForm() : this(null)
        {
        }

        public MainForm(string initialFilePath)
        {
            _settings = new AppSettings();
            _currentSequence = new MacroSequence();
            _recorder = new MacroRecorder();
            _player = new MacroPlayer();
            _hotkeyHook = new GlobalHotkeyHook();

            InitializeComponent();
            SetupTrayIcon();
            SetupScheduler();
            SetupPrefsDropdown();
            SetupEvents();
            ApplySettings();

            _hotkeyHook.Install();

            if (!string.IsNullOrEmpty(initialFilePath))
            {
                LoadMacroFromFile(initialFilePath);
            }
        }

        private void InitializeComponent()
        {
            this.Text = "OpenTasker";
            this.ClientSize = new Size(398, 72);
            this.MinimumSize = new Size(398, 110);
            this.MaximumSize = new Size(450, 115);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            this.BackColor = Color.FromArgb(242, 244, 248);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.MinimizeBox = true;

            _toolTip = new ToolTip();
            _toolTip.InitialDelay = 350;
            _toolTip.ReshowDelay = 100;

            _toolbarPanel = new Panel();
            _toolbarPanel.Dock = DockStyle.Top;
            _toolbarPanel.Height = 52;
            _toolbarPanel.Padding = new Padding(3, 2, 3, 0);
            _toolbarPanel.BackColor = Color.FromArgb(238, 240, 245);

            int btnW = 53;
            int btnH = 46;
            int gap = 3;
            int x = 4;

            _btnOpen = CreateBigIconButton("📂", Localization.T("btn_open"), x, btnW, btnH);
            _toolTip.SetToolTip(_btnOpen, Localization.T("tip_open"));
            x += btnW + gap;

            _btnSave = CreateBigIconButton("💾", Localization.T("btn_save"), x, btnW, btnH);
            _toolTip.SetToolTip(_btnSave, Localization.T("tip_save"));
            x += btnW + gap;

            _btnRecord = CreateBigIconButton("⏺", Localization.T("btn_rec"), x, btnW, btnH);
            _btnRecord.BackColor = Color.FromArgb(253, 237, 237);
            _btnRecord.ForeColor = Color.FromArgb(192, 57, 43);
            _toolTip.SetToolTip(_btnRecord, Localization.Tf("tip_rec", GlobalHotkeyHook.FormatHotkey(_settings.RecordHotkey)));
            x += btnW + gap;

            _btnPlay = CreateBigIconButton("▶", Localization.T("btn_play"), x, btnW, btnH);
            _btnPlay.BackColor = Color.FromArgb(235, 248, 240);
            _btnPlay.ForeColor = Color.FromArgb(39, 174, 96);
            _toolTip.SetToolTip(_btnPlay, Localization.Tf("tip_play", GlobalHotkeyHook.FormatHotkey(_settings.PlayHotkey)));
            x += btnW + gap;

            _btnPrefs = CreateBigIconButton("⚙", Localization.T("btn_prefs"), x, btnW, btnH);
            _toolTip.SetToolTip(_btnPrefs, Localization.T("tip_prefs"));
            x += btnW + gap;

            _btnMacros = CreateBigIconButton("📋", Localization.T("btn_macros"), x, btnW, btnH);
            _btnMacros.BackColor = Color.FromArgb(238, 244, 253);
            _btnMacros.ForeColor = Color.FromArgb(41, 128, 185);
            _toolTip.SetToolTip(_btnMacros, Localization.T("tip_macros"));
            x += btnW + gap;

            _btnSchedule = CreateBigIconButton("⏰", Localization.T("btn_schedule"), x, btnW, btnH);
            _btnSchedule.BackColor = Color.FromArgb(253, 247, 232);
            _btnSchedule.ForeColor = Color.FromArgb(183, 110, 0);
            _toolTip.SetToolTip(_btnSchedule, Localization.T("tip_schedule"));

            _toolbarPanel.Controls.Add(_btnOpen);
            _toolbarPanel.Controls.Add(_btnSave);
            _toolbarPanel.Controls.Add(_btnRecord);
            _toolbarPanel.Controls.Add(_btnPlay);
            _toolbarPanel.Controls.Add(_btnPrefs);
            _toolbarPanel.Controls.Add(_btnMacros);
            _toolbarPanel.Controls.Add(_btnSchedule);

            // Pasek statusu
            _statusStrip = new StatusStrip();
            _statusStrip.SizingGrip = false;
            _statusStrip.ShowItemToolTips = true;
            _statusStrip.BackColor = Color.FromArgb(230, 233, 238);
            _statusStrip.Height = 20;

            _statusLabel = new ToolStripStatusLabel();
            _statusLabel.Text = "Gotowy (F8: Rec, F12: Play)";
            _statusLabel.Font = new Font("Segoe UI", 7.5F, FontStyle.Regular);
            _statusLabel.ForeColor = Color.FromArgb(70, 80, 90);
            _statusLabel.Spring = true;
            _statusLabel.TextAlign = ContentAlignment.MiddleLeft;

            _statusStrip.Items.Add(_statusLabel);

            this.Controls.Add(_toolbarPanel);
            this.Controls.Add(_statusStrip);
        }

        private Button CreateBigIconButton(string icon, string label, int x, int w, int h)
        {
            Button btn = new Button();
            btn.Text = icon + "\r\n" + label;
            btn.Location = new Point(x, 3);
            btn.Size = new Size(w, h);
            btn.BackColor = Color.FromArgb(248, 249, 252);
            btn.ForeColor = Color.FromArgb(44, 62, 80);
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = Color.FromArgb(200, 206, 216);
            btn.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            btn.Cursor = Cursors.Hand;
            btn.TextAlign = ContentAlignment.MiddleCenter;
            btn.Padding = new Padding(0);
            return btn;
        }

        private void SetupPrefsDropdown()
        {
            if (_prefsMenu == null)
            {
                _prefsMenu = new ContextMenuStrip();
                _prefsMenu.Font = new Font("Segoe UI", 9F);

                _btnPrefs.Click += delegate
                {
                    RefreshPrefsChecks();
                    _prefsMenu.Show(_btnPrefs, 0, _btnPrefs.Height);
                };

                this.ContextMenuStrip = _prefsMenu;
                _toolbarPanel.ContextMenuStrip = _prefsMenu;
            }
            else
            {
                _prefsMenu.Items.Clear();
            }

            // 1. PRĘDKOŚĆ ODTWARZANIA
            ToolStripMenuItem speedMenu = new ToolStripMenuItem(Localization.T("menu_speed"));
            double[] speeds = new double[] { 0.5, 1.0, 2.0, 5.0, 10.0, 20.0, 0.0 };
            string[] speedLabels = new string[] {
                Localization.T("speed_05"),
                Localization.T("speed_10"),
                "2.0x",
                "5.0x",
                "10.0x",
                "20.0x",
                Localization.T("speed_max")
            };

            for (int i = 0; i < speeds.Length; i++)
            {
                double sp = speeds[i];
                ToolStripMenuItem item = new ToolStripMenuItem(speedLabels[i]);
                item.Tag = sp;
                item.Click += delegate(object sender, EventArgs e)
                {
                    ToolStripMenuItem clicked = (ToolStripMenuItem)sender;
                    _settings.PlaybackSpeed = (double)clicked.Tag;
                    RefreshPrefsChecks();
                };
                speedMenu.DropDownItems.Add(item);
            }

            speedMenu.DropDownItems.Add(new ToolStripSeparator());

            ToolStripMenuItem customSpeedItem = new ToolStripMenuItem(Localization.T("speed_custom"));
            customSpeedItem.Click += delegate
            {
                PromptCustomSpeed();
            };
            speedMenu.DropDownItems.Add(customSpeedItem);
            _prefsMenu.Items.Add(speedMenu);

            // 2. ODTWARZANIE CIĄGŁE
            ToolStripMenuItem contItem = new ToolStripMenuItem(Localization.T("menu_cont"));
            contItem.Click += delegate
            {
                _settings.LoopCount = (_settings.LoopCount == 0) ? 1 : 0;
                RefreshPrefsChecks();
            };
            _prefsMenu.Items.Add(contItem);

            // 3. LICZBA POWTÓRZEŃ
            ToolStripMenuItem loopMenu = new ToolStripMenuItem(Localization.T("menu_loops"));
            int[] loops = new int[] { 1, 2, 3, 5, 10, 50, 100 };
            for (int i = 0; i < loops.Length; i++)
            {
                int lp = loops[i];
                ToolStripMenuItem item = new ToolStripMenuItem(lp + "x");
                item.Tag = lp;
                item.Click += delegate(object sender, EventArgs e)
                {
                    ToolStripMenuItem clicked = (ToolStripMenuItem)sender;
                    _settings.LoopCount = (int)clicked.Tag;
                    RefreshPrefsChecks();
                };
                loopMenu.DropDownItems.Add(item);
            }

            ToolStripMenuItem customLoopItem = new ToolStripMenuItem(Localization.T("loop_custom"));
            customLoopItem.Click += delegate
            {
                PromptCustomLoop();
            };
            loopMenu.DropDownItems.Add(customLoopItem);
            _prefsMenu.Items.Add(loopMenu);

            _prefsMenu.Items.Add(new ToolStripSeparator());

            // 4. KLAWISZ NAGRYWANIA
            ToolStripMenuItem recKeyMenu = new ToolStripMenuItem(Localization.T("menu_rec_key"));
            PopulateHotkeyMenu(recKeyMenu, true);
            _prefsMenu.Items.Add(recKeyMenu);

            // 5. KLAWISZ ODTWARZANIA
            ToolStripMenuItem playKeyMenu = new ToolStripMenuItem(Localization.T("menu_play_key"));
            PopulateHotkeyMenu(playKeyMenu, false);
            _prefsMenu.Items.Add(playKeyMenu);

            _prefsMenu.Items.Add(new ToolStripSeparator());

            // 6. NAGRYWAJ KLAWIATURĘ / MYSZ
            ToolStripMenuItem recKeyboardItem = new ToolStripMenuItem(Localization.T("menu_rec_kb"));
            recKeyboardItem.Click += delegate
            {
                _settings.RecordKeyboard = !_settings.RecordKeyboard;
                if (!_settings.RecordKeyboard && !_settings.RecordMouse)
                {
                    _settings.RecordMouse = true;
                }
                ApplySettings();
                RefreshPrefsChecks();
            };
            _prefsMenu.Items.Add(recKeyboardItem);

            ToolStripMenuItem recMouseItem = new ToolStripMenuItem(Localization.T("menu_rec_mouse"));
            recMouseItem.Click += delegate
            {
                _settings.RecordMouse = !_settings.RecordMouse;
                if (!_settings.RecordMouse && !_settings.RecordKeyboard)
                {
                    _settings.RecordKeyboard = true;
                }
                ApplySettings();
                RefreshPrefsChecks();
            };
            _prefsMenu.Items.Add(recMouseItem);

            // 7. NAGRYWAJ RUCHY MYSZY
            ToolStripMenuItem mouseMovesItem = new ToolStripMenuItem(Localization.T("menu_rec_moves"));
            mouseMovesItem.Click += delegate
            {
                _settings.RecordMouseMoves = !_settings.RecordMouseMoves;
                ApplySettings();
                RefreshPrefsChecks();
            };
            _prefsMenu.Items.Add(mouseMovesItem);

            // 8. IGNORUJ KLAWISZE PODCZAS NAGRYWANIA
            ToolStripMenuItem ignoreKeysMenu = new ToolStripMenuItem(Localization.T("menu_ignore_keys"));
            _prefsMenu.Items.Add(ignoreKeysMenu);

            // 9. SKALUJ DO ROZDZIELCZOŚCI EKRANU
            ToolStripMenuItem scaleItem = new ToolStripMenuItem(Localization.T("menu_scale_screen"));
            scaleItem.Click += delegate
            {
                _settings.ScaleToScreen = !_settings.ScaleToScreen;
                ApplySettings();
                RefreshPrefsChecks();
            };
            _prefsMenu.Items.Add(scaleItem);

            // 10. DŹWIĘK PO ZAKOŃCZENIU
            ToolStripMenuItem soundItem = new ToolStripMenuItem(Localization.T("menu_sound_finish"));
            soundItem.Click += delegate
            {
                _settings.PlaySoundOnFinish = !_settings.PlaySoundOnFinish;
                ApplySettings();
                RefreshPrefsChecks();
            };
            _prefsMenu.Items.Add(soundItem);

            // 11. MINIMALIZUJ DO TRAYA
            ToolStripMenuItem trayItem = new ToolStripMenuItem(Localization.T("menu_tray"));
            trayItem.Click += delegate
            {
                _settings.MinimizeToTray = !_settings.MinimizeToTray;
                ApplySettings();
                RefreshPrefsChecks();
            };
            _prefsMenu.Items.Add(trayItem);

            // 12. ALWAYS ON TOP
            ToolStripMenuItem topItem = new ToolStripMenuItem(Localization.T("menu_top"));
            topItem.Click += delegate
            {
                _settings.AlwaysOnTop = !_settings.AlwaysOnTop;
                ApplySettings();
                RefreshPrefsChecks();
            };
            _prefsMenu.Items.Add(topItem);

            _prefsMenu.Items.Add(new ToolStripSeparator());

            // 10. JĘZYK (LANG)
            ToolStripMenuItem langMenu = new ToolStripMenuItem(Localization.T("menu_lang"));
            for (int i = 0; i < Localization.LanguageCodes.Length; i++)
            {
                string code = Localization.LanguageCodes[i];
                ToolStripMenuItem li = new ToolStripMenuItem(Localization.LanguageNames[i]);
                li.Tag = code;
                li.Click += delegate(object sender, EventArgs e)
                {
                    string selectedCode = (string)((ToolStripMenuItem)sender).Tag;
                    _settings.Language = selectedCode;
                    ApplyLanguage();
                };
                langMenu.DropDownItems.Add(li);
            }
            _prefsMenu.Items.Add(langMenu);

            RefreshPrefsChecks();
        }

        private void PromptCustomSpeed()
        {
            using (Form prompt = new Form())
            {
                prompt.Text = Localization.T("prompt_speed_title");
                prompt.Size = new Size(260, 130);
                prompt.StartPosition = FormStartPosition.CenterParent;
                prompt.FormBorderStyle = FormBorderStyle.FixedDialog;
                prompt.MaximizeBox = false;
                prompt.MinimizeBox = false;
                prompt.Font = new Font("Segoe UI", 9F);

                NumericUpDown num = new NumericUpDown();
                num.DecimalPlaces = 1;
                num.Increment = 0.5m;
                num.Minimum = 0.1m;
                num.Maximum = 100.0m;
                num.Value = (_settings.PlaybackSpeed > 0) ? (decimal)_settings.PlaybackSpeed : 1.0m;
                num.Location = new Point(30, 18);
                num.Size = new Size(180, 24);

                Button btnOk = new Button();
                btnOk.Text = Localization.T("btn_ok_save");
                btnOk.DialogResult = DialogResult.OK;
                btnOk.Location = new Point(80, 52);
                btnOk.Size = new Size(80, 28);

                prompt.Controls.Add(num);
                prompt.Controls.Add(btnOk);
                prompt.AcceptButton = btnOk;

                if (prompt.ShowDialog(this) == DialogResult.OK)
                {
                    _settings.PlaybackSpeed = (double)num.Value;
                    RefreshPrefsChecks();
                }
            }
        }

        private void PromptCustomLoop()
        {
            using (Form prompt = new Form())
            {
                prompt.Text = Localization.T("prompt_loop_title");
                prompt.Size = new Size(260, 130);
                prompt.StartPosition = FormStartPosition.CenterParent;
                prompt.FormBorderStyle = FormBorderStyle.FixedDialog;
                prompt.MaximizeBox = false;
                prompt.MinimizeBox = false;
                prompt.Font = new Font("Segoe UI", 9F);

                NumericUpDown num = new NumericUpDown();
                num.Minimum = 1;
                num.Maximum = 999999;
                num.Value = (_settings.LoopCount > 0) ? _settings.LoopCount : 1;
                num.Location = new Point(30, 18);
                num.Size = new Size(180, 24);

                Button btnOk = new Button();
                btnOk.Text = Localization.T("btn_ok_save");
                btnOk.DialogResult = DialogResult.OK;
                btnOk.Location = new Point(80, 52);
                btnOk.Size = new Size(80, 28);

                prompt.Controls.Add(num);
                prompt.Controls.Add(btnOk);
                prompt.AcceptButton = btnOk;

                if (prompt.ShowDialog(this) == DialogResult.OK)
                {
                    _settings.LoopCount = (int)num.Value;
                    RefreshPrefsChecks();
                }
            }
        }

        private void RefreshPrefsChecks()
        {
            // Prędkość
            ToolStripMenuItem speedMenu = (ToolStripMenuItem)_prefsMenu.Items[0];
            bool standardMatched = false;
            for (int i = 0; i < speedMenu.DropDownItems.Count; i++)
            {
                ToolStripMenuItem mi = speedMenu.DropDownItems[i] as ToolStripMenuItem;
                if (mi != null && mi.Tag != null)
                {
                    double sp = (double)mi.Tag;
                    bool match = (Math.Abs(sp - _settings.PlaybackSpeed) < 0.001);
                    mi.Checked = match;
                    if (match) standardMatched = true;
                }
            }

            // Ostatni element: Custom speed
            ToolStripMenuItem customSpeedItem = speedMenu.DropDownItems[speedMenu.DropDownItems.Count - 1] as ToolStripMenuItem;
            if (customSpeedItem != null)
            {
                if (!standardMatched)
                {
                    customSpeedItem.Checked = true;
                    customSpeedItem.Text = Localization.Tf("speed_custom_val", _settings.PlaybackSpeed);
                }
                else
                {
                    customSpeedItem.Checked = false;
                    customSpeedItem.Text = Localization.T("speed_custom");
                }
            }

            // Ciągłe
            ToolStripMenuItem contItem = (ToolStripMenuItem)_prefsMenu.Items[1];
            contItem.Checked = (_settings.LoopCount == 0);

            // Pętle
            ToolStripMenuItem loopMenu = (ToolStripMenuItem)_prefsMenu.Items[2];
            bool standardLoopMatched = false;
            foreach (ToolStripItem it in loopMenu.DropDownItems)
            {
                ToolStripMenuItem mi = it as ToolStripMenuItem;
                if (mi != null && mi.Tag != null)
                {
                    int lp = (int)mi.Tag;
                    bool match = (_settings.LoopCount == lp);
                    mi.Checked = match;
                    if (match) standardLoopMatched = true;
                }
            }

            ToolStripMenuItem customLoopItem = loopMenu.DropDownItems[loopMenu.DropDownItems.Count - 1] as ToolStripMenuItem;
            if (customLoopItem != null)
            {
                if (_settings.LoopCount > 0 && !standardLoopMatched)
                {
                    customLoopItem.Checked = true;
                    customLoopItem.Text = Localization.Tf("loop_custom_val", _settings.LoopCount);
                }
                else
                {
                    customLoopItem.Checked = false;
                    customLoopItem.Text = Localization.T("loop_custom");
                }
            }

            // Klawisz nagrywania (Record Hotkey)
            ToolStripMenuItem recKeyMenu = (ToolStripMenuItem)_prefsMenu.Items[4];
            RefreshHotkeyMenuChecks(recKeyMenu, _settings.RecordHotkey);

            // Klawisz odtwarzania (Play Hotkey)
            ToolStripMenuItem playKeyMenu = (ToolStripMenuItem)_prefsMenu.Items[5];
            RefreshHotkeyMenuChecks(playKeyMenu, _settings.PlayHotkey);

            // Klawiatura / Mysz
            ToolStripMenuItem recKeyboardItem = (ToolStripMenuItem)_prefsMenu.Items[7];
            recKeyboardItem.Checked = _settings.RecordKeyboard;

            ToolStripMenuItem recMouseItem = (ToolStripMenuItem)_prefsMenu.Items[8];
            recMouseItem.Checked = _settings.RecordMouse;

            // Ruchy myszy
            ToolStripMenuItem mouseMovesItem = (ToolStripMenuItem)_prefsMenu.Items[9];
            mouseMovesItem.Checked = _settings.RecordMouseMoves;
            mouseMovesItem.Enabled = _settings.RecordMouse;

            // Ignoruj klawisze
            ToolStripMenuItem ignoreKeysMenu = (ToolStripMenuItem)_prefsMenu.Items[10];
            RebuildIgnoreKeysMenu(ignoreKeysMenu);

            // Skalowanie / Dźwięk / Tray
            ToolStripMenuItem scaleItem = (ToolStripMenuItem)_prefsMenu.Items[11];
            scaleItem.Checked = _settings.ScaleToScreen;

            ToolStripMenuItem soundItem = (ToolStripMenuItem)_prefsMenu.Items[12];
            soundItem.Checked = _settings.PlaySoundOnFinish;

            ToolStripMenuItem trayItem = (ToolStripMenuItem)_prefsMenu.Items[13];
            trayItem.Checked = _settings.MinimizeToTray;

            // Zawsze na wierzchu (Always On Top)
            ToolStripMenuItem topItem = (ToolStripMenuItem)_prefsMenu.Items[14];
            topItem.Checked = _settings.AlwaysOnTop;

            // Język (Lang)
            if (_prefsMenu.Items.Count > 16)
            {
                ToolStripMenuItem langMenu = (ToolStripMenuItem)_prefsMenu.Items[16];
                foreach (ToolStripItem it in langMenu.DropDownItems)
                {
                    ToolStripMenuItem mi = it as ToolStripMenuItem;
                    if (mi != null && mi.Tag is string)
                    {
                        mi.Checked = string.Equals((string)mi.Tag, _settings.Language, StringComparison.OrdinalIgnoreCase);
                    }
                }
            }

            UpdateStatusSummary();
        }

        private void ApplyLanguage()
        {
            Localization.CurrentLanguage = string.IsNullOrEmpty(_settings.Language) ? "PL" : _settings.Language;

            _btnOpen.Text = "📂\r\n" + Localization.T("btn_open");
            _btnSave.Text = "💾\r\n" + Localization.T("btn_save");
            _btnPrefs.Text = "⚙\r\n" + Localization.T("btn_prefs");
            _btnMacros.Text = "📋\r\n" + Localization.T("btn_macros");
            _btnSchedule.Text = "⏰\r\n" + Localization.T("btn_schedule");

            _toolTip.SetToolTip(_btnOpen, Localization.T("tip_open"));
            _toolTip.SetToolTip(_btnSave, Localization.T("tip_save"));
            _toolTip.SetToolTip(_btnPrefs, Localization.T("tip_prefs"));
            _toolTip.SetToolTip(_btnMacros, Localization.T("tip_macros"));
            _toolTip.SetToolTip(_btnSchedule, Localization.T("tip_schedule"));

            ApplySettings();
            SetupPrefsDropdown();
            RebuildTrayMenu();

            if (_sequenceForm != null && !_sequenceForm.IsDisposed)
            {
                _sequenceForm.ApplyLanguage();
            }
        }

        private void UpdateStatusSummary()
        {
            if (_recorder.IsRecording || _player.IsPlaying) return;

            string recKey = GlobalHotkeyHook.FormatHotkey(_settings.RecordHotkey);
            string playKey = GlobalHotkeyHook.FormatHotkey(_settings.PlayHotkey);
            string speedStr = (_settings.PlaybackSpeed <= 0.001) ? "Max" : string.Format("{0:0.##}x", _settings.PlaybackSpeed);
            string loopStr = (_settings.LoopCount <= 0) ? "∞" : string.Format("{0}x", _settings.LoopCount);

            string summary = Localization.Tf("status_summary", recKey, playKey, speedStr, loopStr);
            if (_currentSequence != null && _currentSequence.Schedule != null && _currentSequence.Schedule.Enabled)
            {
                summary += " | ⏰";
            }
            _statusLabel.Text = summary;
            _statusLabel.ToolTipText = Localization.Tf("status_summary_tip", recKey, playKey, speedStr, loopStr);
        }

        private void SetupEvents()
        {
            _btnOpen.Click += delegate { OpenFile(); };
            _btnSave.Click += delegate { SaveFile(); };
            _btnRecord.Click += delegate { ToggleRecording(); };
            _btnPlay.Click += delegate { TogglePlayback(); };
            _btnMacros.Click += delegate { OpenMacroSequence(); };
            _btnSchedule.Click += delegate { OpenSchedule(); };

            // Eventy nagrywarki
            _recorder.ActionCountChanged += delegate(int count)
            {
                this.BeginInvoke(new Action(delegate
                {
                    _statusLabel.Text = Localization.Tf("status_rec_count", count);
                }));
            };

            _recorder.HotkeyStopTriggered += delegate
            {
                this.BeginInvoke(new Action(delegate
                {
                    if (_recorder.IsRecording)
                    {
                        ToggleRecording();
                    }
                }));
            };

            // Eventy odtwarzacza
            _player.PlaybackStarted += delegate
            {
                this.BeginInvoke(new Action(delegate
                {
                    SetPlayingUI(true);
                }));
            };

            _player.ProgressChanged += delegate(int currentLoop, int totalLoops, int currentAction, int totalActions)
            {
                this.BeginInvoke(new Action(delegate
                {
                    string loopStr = (totalLoops < 0)
                        ? Localization.Tf("status_loop_inf", currentLoop)
                        : Localization.Tf("status_loop_cnt", currentLoop, totalLoops);
                    _statusLabel.Text = Localization.Tf("status_play_progress", loopStr, currentAction, totalActions);
                }));
            };

            _player.SequenceStatusChanged += delegate(string status)
            {
                this.BeginInvoke(new Action(delegate
                {
                    _statusLabel.Text = "▶ " + status;
                }));
            };

            _player.PlaybackFinished += delegate(bool cancelled)
            {
                this.BeginInvoke(new Action(delegate
                {
                    SetPlayingUI(false);
                    if (cancelled)
                    {
                        _statusLabel.Text = Localization.T("status_play_stopped");
                    }
                    else
                    {
                        _statusLabel.Text = Localization.T("status_play_done");
                        if (_settings.PlaySoundOnFinish)
                        {
                            try { SystemSounds.Asterisk.Play(); } catch { }
                        }
                    }
                }));
            };

            // Globalne skróty
            _hotkeyHook.RecordHotkeyPressed += delegate
            {
                this.BeginInvoke(new Action(delegate
                {
                    ToggleRecording();
                }));
            };

            _hotkeyHook.PlayHotkeyPressed += delegate
            {
                this.BeginInvoke(new Action(delegate
                {
                    TogglePlayback();
                }));
            };

            _hotkeyHook.EscapePressed += delegate
            {
                this.BeginInvoke(new Action(delegate
                {
                    if (_player.IsPlaying)
                    {
                        _player.Stop();
                    }
                    else if (_recorder.IsRecording)
                    {
                        ToggleRecording();
                    }
                }));
            };

            this.Resize += delegate
            {
                if (_settings.MinimizeToTray && this.WindowState == FormWindowState.Minimized)
                {
                    this.Hide();
                }
            };

            this.FormClosing += delegate
            {
                _hotkeyHook.Dispose();
                _recorder.Dispose();
                if (_player.IsPlaying)
                {
                    _player.Stop();
                }
                if (_trayIcon != null)
                {
                    _trayIcon.Visible = false;
                    _trayIcon.Dispose();
                }
                if (_scheduleTimer != null)
                {
                    _scheduleTimer.Stop();
                    _scheduleTimer.Dispose();
                }
            };
        }

        private void SetupScheduler()
        {
            if (_currentSequence.Schedule == null)
            {
                _currentSequence.Schedule = new ScheduleConfig();
            }

            _scheduleTimer = new Timer();
            _scheduleTimer.Interval = 1000;
            _scheduleTimer.Tick += ScheduleTimer_Tick;
            _scheduleTimer.Start();
        }

        private void OpenSchedule()
        {
            if (_currentSequence.Schedule == null)
            {
                _currentSequence.Schedule = new ScheduleConfig();
            }

            using (ScheduleForm form = new ScheduleForm(_currentSequence.Schedule, _settings.AlwaysOnTop))
            {
                if (form.ShowDialog(this) == DialogResult.OK)
                {
                    _currentSequence.Schedule.CopyFrom(form.Config);
                    _lastTriggeredMinuteKey = null;
                    if (_currentSequence.Schedule.Enabled && _currentSequence.Schedule.Mode == ScheduleMode.Interval)
                    {
                        int mins = (_currentSequence.Schedule.IntervalMinutes > 0) ? _currentSequence.Schedule.IntervalMinutes : 15;
                        _nextIntervalTrigger = DateTime.Now.AddMinutes(mins);
                    }
                    UpdateScheduleButtonVisual();
                    UpdateStatusSummary();
                }
            }
        }

        private void UpdateScheduleButtonVisual()
        {
            bool enabled = (_currentSequence != null && _currentSequence.Schedule != null && _currentSequence.Schedule.Enabled);
            _btnSchedule.BackColor = enabled ? Color.FromArgb(254, 235, 200) : Color.FromArgb(253, 247, 232);
        }

        private void ScheduleTimer_Tick(object sender, EventArgs e)
        {
            if (_currentSequence == null || _currentSequence.Schedule == null || !_currentSequence.Schedule.Enabled)
                return;

            if (_recorder.IsRecording || _player.IsPlaying)
                return;

            ScheduleConfig sched = _currentSequence.Schedule;
            DateTime now = DateTime.Now;
            bool shouldTrigger = false;

            if (sched.Mode == ScheduleMode.SpecificTimes)
            {
                if (sched.SpecificTimes != null && sched.SpecificTimes.Count > 0)
                {
                    string hhmm = now.ToString("HH:mm");
                    string minuteKey = now.ToString("yyyy-MM-dd HH:mm");
                    if (_lastTriggeredMinuteKey != minuteKey && sched.SpecificTimes.Contains(hhmm))
                    {
                        _lastTriggeredMinuteKey = minuteKey;
                        shouldTrigger = true;
                        if (sched.RunOnce)
                        {
                            sched.SpecificTimes.Remove(hhmm);
                            if (sched.SpecificTimes.Count == 0)
                            {
                                sched.Enabled = false;
                            }
                        }
                    }
                }
            }
            else if (sched.Mode == ScheduleMode.Interval)
            {
                if (_nextIntervalTrigger == DateTime.MinValue)
                {
                    int mins = (sched.IntervalMinutes > 0) ? sched.IntervalMinutes : 15;
                    _nextIntervalTrigger = now.AddMinutes(mins);
                }
                else if (now >= _nextIntervalTrigger)
                {
                    shouldTrigger = true;
                    if (sched.RunOnce)
                    {
                        sched.Enabled = false;
                    }
                    else
                    {
                        int mins = (sched.IntervalMinutes > 0) ? sched.IntervalMinutes : 15;
                        _nextIntervalTrigger = now.AddMinutes(mins);
                    }
                }
            }

            if (shouldTrigger)
            {
                UpdateScheduleButtonVisual();
                UpdateStatusSummary();
                if (HasActiveSequence() || (_currentMacro != null && _currentMacro.Actions.Count > 0))
                {
                    TogglePlayback();
                }
            }
        }

        private void SetupTrayIcon()
        {
            _trayMenu = new ContextMenuStrip();
            _trayIcon = new NotifyIcon();
            _trayIcon.Icon = SystemIcons.Application;
            _trayIcon.Text = "OpenTasker";
            _trayIcon.ContextMenuStrip = _trayMenu;
            _trayIcon.Visible = true;
            _trayIcon.DoubleClick += delegate { ToggleWindowVisibility(); };

            RebuildTrayMenu();
        }

        private void RebuildTrayMenu()
        {
            if (_trayMenu == null) return;
            _trayMenu.Items.Clear();

            ToolStripMenuItem showItem = new ToolStripMenuItem(Localization.T("tray_show"));
            showItem.Click += delegate { ToggleWindowVisibility(); };
            _trayMenu.Items.Add(showItem);

            _trayMenu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem recItem = new ToolStripMenuItem("⏺ " + Localization.T("btn_rec"));
            recItem.Click += delegate { ToggleRecording(); };
            _trayMenu.Items.Add(recItem);

            ToolStripMenuItem playItem = new ToolStripMenuItem("▶ " + Localization.T("btn_play") + " / " + Localization.T("btn_stop"));
            playItem.Click += delegate { TogglePlayback(); };
            _trayMenu.Items.Add(playItem);

            ToolStripMenuItem macrosItem = new ToolStripMenuItem("📋 " + Localization.T("btn_macros"));
            macrosItem.Click += delegate { ShowFromTray(); OpenMacroSequence(); };
            _trayMenu.Items.Add(macrosItem);

            _trayMenu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem exitItem = new ToolStripMenuItem(Localization.T("tray_exit"));
            exitItem.Click += delegate { this.Close(); };
            _trayMenu.Items.Add(exitItem);
        }

        private void ShowFromTray()
        {
            this.Show();
            if (this.WindowState == FormWindowState.Minimized)
            {
                this.WindowState = FormWindowState.Normal;
            }
            this.Activate();
        }

        private void ToggleWindowVisibility()
        {
            if (!this.Visible || this.WindowState == FormWindowState.Minimized)
            {
                ShowFromTray();
            }
            else
            {
                this.Hide();
            }
        }

        private void OpenMacroSequence()
        {
            if (_sequenceForm != null && !_sequenceForm.IsDisposed)
            {
                _sequenceForm.Activate();
                return;
            }

            _sequenceForm = new MacroSequenceForm(_currentSequence, _player, _settings);
            _sequenceForm.FormClosed += delegate
            {
                _sequenceForm = null;
            };
            _sequenceForm.Show(this);
        }

        private void PopulateHotkeyMenu(ToolStripMenuItem menu, bool isRecord)
        {
            foreach (Keys k in GlobalHotkeyHook.PredefinedHotkeys)
            {
                Keys cur = k;
                ToolStripMenuItem ki = new ToolStripMenuItem(GlobalHotkeyHook.FormatHotkey(cur));
                ki.Tag = cur;
                ki.Click += delegate
                {
                    if (isRecord) _settings.RecordHotkey = cur;
                    else _settings.PlayHotkey = cur;
                    ApplySettings();
                    RefreshPrefsChecks();
                };
                menu.DropDownItems.Add(ki);
            }

            menu.DropDownItems.Add(new ToolStripSeparator());

            ToolStripMenuItem customItem = new ToolStripMenuItem(Localization.T("hotkey_add_custom"));
            customItem.Click += delegate
            {
                PromptCustomHotkey(isRecord);
            };
            menu.DropDownItems.Add(customItem);
        }

        private void RefreshHotkeyMenuChecks(ToolStripMenuItem menu, Keys currentHotkey)
        {
            bool predefinedMatched = false;
            foreach (ToolStripItem it in menu.DropDownItems)
            {
                ToolStripMenuItem mi = it as ToolStripMenuItem;
                if (mi != null && mi.Tag is Keys)
                {
                    bool match = ((Keys)mi.Tag == currentHotkey);
                    mi.Checked = match;
                    if (match) predefinedMatched = true;
                }
            }

            ToolStripMenuItem customItem = menu.DropDownItems[menu.DropDownItems.Count - 1] as ToolStripMenuItem;
            if (customItem != null)
            {
                if (!predefinedMatched)
                {
                    customItem.Checked = true;
                    customItem.Text = Localization.Tf("hotkey_custom_val", GlobalHotkeyHook.FormatHotkey(currentHotkey));
                }
                else
                {
                    customItem.Checked = false;
                    customItem.Text = Localization.T("hotkey_add_custom");
                }
            }
        }

        private void PromptCustomHotkey(bool isRecord)
        {
            string title = isRecord ? Localization.T("prompt_rec_key_title") : Localization.T("prompt_play_key_title");
            Keys current = isRecord ? _settings.RecordHotkey : _settings.PlayHotkey;

            _hotkeyHook.Enabled = false;
            try
            {
                using (HotkeyPromptForm prompt = new HotkeyPromptForm(title, current))
                {
                    if (prompt.ShowDialog(this) == DialogResult.OK)
                    {
                        if (isRecord) _settings.RecordHotkey = prompt.SelectedHotkey;
                        else _settings.PlayHotkey = prompt.SelectedHotkey;
                        ApplySettings();
                        RefreshPrefsChecks();
                    }
                }
            }
            finally
            {
                _hotkeyHook.Enabled = true;
            }
        }

        private void RebuildIgnoreKeysMenu(ToolStripMenuItem menu)
        {
            menu.DropDownItems.Clear();

            int count = (_settings.IgnoredKeys != null) ? _settings.IgnoredKeys.Count : 0;
            menu.Text = (count > 0)
                ? Localization.Tf("menu_ignore_keys_cnt", count)
                : Localization.T("menu_ignore_keys");

            ToolStripMenuItem toggleItem = new ToolStripMenuItem(Localization.T("menu_ignore_enable"));
            toggleItem.Checked = _settings.IgnoreKeysEnabled;
            toggleItem.Click += delegate
            {
                _settings.IgnoreKeysEnabled = !_settings.IgnoreKeysEnabled;
                ApplySettings();
                RefreshPrefsChecks();
            };
            menu.DropDownItems.Add(toggleItem);

            ToolStripMenuItem addItem = new ToolStripMenuItem(Localization.T("menu_ignore_add"));
            addItem.Click += delegate
            {
                PromptAddIgnoredKey();
            };
            menu.DropDownItems.Add(addItem);

            if (count > 0)
            {
                menu.DropDownItems.Add(new ToolStripSeparator());

                foreach (Keys k in _settings.IgnoredKeys)
                {
                    Keys cur = k;
                    ToolStripMenuItem remItem = new ToolStripMenuItem("✕ " + GlobalHotkeyHook.FormatHotkey(cur));
                    remItem.ToolTipText = Localization.T("menu_ignore_remove_tip");
                    remItem.Click += delegate
                    {
                        _settings.IgnoredKeys.Remove(cur);
                        ApplySettings();
                        RefreshPrefsChecks();
                    };
                    menu.DropDownItems.Add(remItem);
                }

                menu.DropDownItems.Add(new ToolStripSeparator());

                ToolStripMenuItem clearItem = new ToolStripMenuItem(Localization.T("menu_ignore_clear"));
                clearItem.Click += delegate
                {
                    _settings.IgnoredKeys.Clear();
                    ApplySettings();
                    RefreshPrefsChecks();
                };
                menu.DropDownItems.Add(clearItem);
            }
        }

        private void PromptAddIgnoredKey()
        {
            _hotkeyHook.Enabled = false;
            try
            {
                using (HotkeyPromptForm prompt = new HotkeyPromptForm(Localization.T("prompt_ignore_title"), Keys.None))
                {
                    if (prompt.ShowDialog(this) == DialogResult.OK && prompt.SelectedHotkey != Keys.None)
                    {
                        if (_settings.IgnoredKeys == null)
                        {
                            _settings.IgnoredKeys = new List<Keys>();
                        }
                        if (!_settings.IgnoredKeys.Contains(prompt.SelectedHotkey))
                        {
                            _settings.IgnoredKeys.Add(prompt.SelectedHotkey);
                        }
                        _settings.IgnoreKeysEnabled = true;
                        ApplySettings();
                        RefreshPrefsChecks();
                    }
                }
            }
            finally
            {
                _hotkeyHook.Enabled = true;
            }
        }

        private void ApplySettings()
        {
            Localization.CurrentLanguage = string.IsNullOrEmpty(_settings.Language) ? "PL" : _settings.Language;
            this.TopMost = _settings.AlwaysOnTop;
            _recorder.RecordHotkey = _settings.RecordHotkey;
            _recorder.PlayHotkey = _settings.PlayHotkey;
            _recorder.RecordMouseMoves = _settings.RecordMouseMoves;
            _recorder.RecordKeyboard = _settings.RecordKeyboard;
            _recorder.RecordMouse = _settings.RecordMouse;
            _recorder.IgnoreKeysEnabled = _settings.IgnoreKeysEnabled;
            _recorder.IgnoredKeys = (_settings.IgnoredKeys != null)
                ? new List<Keys>(_settings.IgnoredKeys)
                : new List<Keys>();
            _hotkeyHook.RecordHotkey = _settings.RecordHotkey;
            _hotkeyHook.PlayHotkey = _settings.PlayHotkey;

            _toolTip.SetToolTip(_btnRecord, Localization.Tf("tip_rec", GlobalHotkeyHook.FormatHotkey(_settings.RecordHotkey)));
            _toolTip.SetToolTip(_btnPlay, Localization.Tf("tip_play", GlobalHotkeyHook.FormatHotkey(_settings.PlayHotkey)));

            if (!_recorder.IsRecording)
            {
                _btnRecord.Text = "⏺\r\n" + Localization.T("btn_rec");
            }
            if (!_player.IsPlaying)
            {
                _btnPlay.Text = "▶\r\n" + Localization.T("btn_play");
            }
        }

        private void ToggleRecording()
        {
            if (_player.IsPlaying) return;

            if (!_recorder.IsRecording)
            {
                _hotkeyHook.Enabled = false;
                _recorder.Start();
                SetRecordingUI(true);
            }
            else
            {
                _currentMacro = _recorder.Stop();
                _hotkeyHook.Enabled = true;
                SetRecordingUI(false);

                if (_currentMacro != null)
                {
                    double sec = _currentMacro.TotalDurationMs / 1000.0;
                    _statusLabel.Text = Localization.Tf("status_rec_done", _currentMacro.Actions.Count, sec);
                }
                else
                {
                    _statusLabel.Text = Localization.T("status_rec_cancelled");
                }
            }
        }

        private bool HasActiveSequence()
        {
            if (_currentSequence == null || _currentSequence.Items == null) return false;
            foreach (MacroSequenceItem item in _currentSequence.Items)
            {
                if (item != null && item.Enabled) return true;
            }
            return false;
        }

        private void TogglePlayback()
        {
            if (_recorder.IsRecording) return;

            if (!_player.IsPlaying)
            {
                if (HasActiveSequence())
                {
                    SetPlayingUI(true);
                    _player.PlaySequence(_currentSequence, _settings.PlaybackSpeed, _settings.LoopDelayMs, _settings.ScaleToScreen);
                    return;
                }

                if (_currentMacro == null || _currentMacro.Actions.Count == 0)
                {
                    MessageBox.Show(this, Localization.T("msg_no_macro_play"), "OpenTasker", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                SetPlayingUI(true);
                _player.Play(_currentMacro, _settings.PlaybackSpeed, _settings.LoopCount, _settings.LoopDelayMs, _settings.ScaleToScreen);
            }
            else
            {
                _player.Stop();
                SetPlayingUI(false);
                _statusLabel.Text = Localization.T("status_play_stopped");
            }
        }

        private void SetRecordingUI(bool recording)
        {
            if (recording)
            {
                _btnRecord.Text = "⏹\r\n" + Localization.T("btn_stop");
                _btnRecord.BackColor = Color.FromArgb(231, 76, 60);
                _btnRecord.ForeColor = Color.White;
                _btnOpen.Enabled = false;
                _btnSave.Enabled = false;
                _btnPlay.Enabled = false;
                _btnPrefs.Enabled = false;
                _statusLabel.Text = Localization.T("status_rec_started");
                _statusLabel.ForeColor = Color.FromArgb(192, 57, 43);
            }
            else
            {
                _btnRecord.Text = "⏺\r\n" + Localization.T("btn_rec");
                _btnRecord.BackColor = Color.FromArgb(253, 237, 237);
                _btnRecord.ForeColor = Color.FromArgb(192, 57, 43);
                _btnOpen.Enabled = true;
                _btnSave.Enabled = true;
                _btnPlay.Enabled = true;
                _btnPrefs.Enabled = true;
                _statusLabel.ForeColor = Color.FromArgb(70, 80, 90);
            }
        }

        private void SetPlayingUI(bool playing)
        {
            if (playing)
            {
                _btnPlay.Text = "⏹\r\n" + Localization.T("btn_stop");
                _btnPlay.BackColor = Color.FromArgb(46, 204, 113);
                _btnPlay.ForeColor = Color.White;
                _btnOpen.Enabled = false;
                _btnSave.Enabled = false;
                _btnRecord.Enabled = false;
                _btnPrefs.Enabled = false;
                _statusLabel.ForeColor = Color.FromArgb(39, 174, 96);
            }
            else
            {
                _btnPlay.Text = "▶\r\n" + Localization.T("btn_play");
                _btnPlay.BackColor = Color.FromArgb(235, 248, 240);
                _btnPlay.ForeColor = Color.FromArgb(39, 174, 96);
                _btnOpen.Enabled = true;
                _btnSave.Enabled = true;
                _btnRecord.Enabled = true;
                _btnPrefs.Enabled = true;
                _statusLabel.ForeColor = Color.FromArgb(70, 80, 90);
            }
        }

        private void OpenFile()
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = Localization.T("dlg_open_title");
                ofd.Filter = Localization.T("dlg_open_filter");
                if (ofd.ShowDialog(this) == DialogResult.OK)
                {
                    LoadMacroFromFile(ofd.FileName);
                }
            }
        }

        private void LoadMacroFromFile(string filePath)
        {
            try
            {
                TaskMacro macro = Storage.LoadFromFile(filePath);
                if (macro != null && macro.Actions != null)
                {
                    _currentMacro = macro;
                    if (macro.Settings != null)
                    {
                        _settings.CopyFrom(macro.Settings);
                        ApplyLanguage();
                    }

                    string fileName = Path.GetFileName(filePath);
                    _statusLabel.Text = Localization.Tf("status_loaded", fileName, _currentMacro.Actions.Count);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, Localization.Tf("msg_load_err", ex.Message), Localization.T("msg_error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SaveFile()
        {
            if (_currentMacro == null || _currentMacro.Actions.Count == 0)
            {
                MessageBox.Show(this, Localization.T("msg_no_macro_save"), "OpenTasker", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Title = Localization.T("dlg_save_title");
                sfd.Filter = Localization.T("dlg_save_filter");
                sfd.DefaultExt = "task";
                sfd.FileName = "moje_zadanie.task";
                if (sfd.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        _currentMacro.Settings = _settings.Clone();
                        Storage.SaveToFile(sfd.FileName, _currentMacro);
                        string fileName = Path.GetFileName(sfd.FileName);
                        _statusLabel.Text = Localization.Tf("status_saved", fileName);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, Localization.Tf("msg_save_err", ex.Message), Localization.T("msg_error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }
    }
}
