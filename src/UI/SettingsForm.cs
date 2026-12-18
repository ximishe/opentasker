using System;
using System.Drawing;
using System.Windows.Forms;
using OpenTasker.Core;
using OpenTasker.Model;

namespace OpenTasker.UI
{
    public class SettingsForm : Form
    {
        private ComboBox _cbSpeed;
        private NumericUpDown _numCustomSpeed;
        private Label _lblCustomSpeed;

        private ComboBox _cbRecordHotkey;
        private ComboBox _cbPlayHotkey;

        private NumericUpDown _numLoopCount;
        private CheckBox _chkContinuous;

        private CheckBox _chkRecordKeyboard;
        private CheckBox _chkRecordMouse;
        private CheckBox _chkRecordMouseMoves;
        private CheckBox _chkIgnoreKeysEnabled;
        private ListBox _lstIgnoredKeys;
        private CheckBox _chkScaleToScreen;
        private CheckBox _chkPlaySound;
        private CheckBox _chkMinimizeToTray;
        private CheckBox _chkAlwaysOnTop;

        private Button _btnSave;
        private Button _btnCancel;

        public AppSettings Settings { get; private set; }

        public SettingsForm(AppSettings currentSettings)
        {
            Settings = currentSettings.Clone();

            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = Localization.T("btn_prefs") + " - OpenTasker";
            this.Size = new Size(390, 600);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.StartPosition = FormStartPosition.CenterParent;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ShowIcon = false;
            this.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            this.BackColor = Color.FromArgb(246, 247, 250);

            int y = 14;

            // --- 1. PRĘDKOŚĆ ODTWARZANIA ---
            Label lblSpeedTitle = new Label();
            lblSpeedTitle.Text = Localization.T("menu_speed") + ":";
            lblSpeedTitle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            lblSpeedTitle.Location = new Point(18, y);
            lblSpeedTitle.Size = new Size(180, 20);
            this.Controls.Add(lblSpeedTitle);

            _cbSpeed = new ComboBox();
            _cbSpeed.DropDownStyle = ComboBoxStyle.DropDownList;
            _cbSpeed.Location = new Point(205, y - 2);
            _cbSpeed.Size = new Size(150, 24);
            _cbSpeed.Items.AddRange(new object[] {
                Localization.T("speed_05"),
                Localization.T("speed_10"),
                "2.0x",
                "5.0x",
                "10.0x",
                "20.0x",
                Localization.T("speed_max"),
                Localization.T("speed_custom")
            });
            this.Controls.Add(_cbSpeed);

            y += 30;
            _lblCustomSpeed = new Label();
            _lblCustomSpeed.Text = Localization.T("speed_custom");
            _lblCustomSpeed.Location = new Point(36, y);
            _lblCustomSpeed.Size = new Size(160, 20);
            this.Controls.Add(_lblCustomSpeed);

            _numCustomSpeed = new NumericUpDown();
            _numCustomSpeed.DecimalPlaces = 1;
            _numCustomSpeed.Increment = 0.5m;
            _numCustomSpeed.Minimum = 0.1m;
            _numCustomSpeed.Maximum = 100.0m;
            _numCustomSpeed.Location = new Point(205, y - 2);
            _numCustomSpeed.Size = new Size(80, 24);
            this.Controls.Add(_numCustomSpeed);

            // Ustawiamy bieżącą prędkość
            SelectCurrentSpeed();

            _cbSpeed.SelectedIndexChanged += delegate
            {
                bool isCustom = (_cbSpeed.SelectedIndex == 7);
                _numCustomSpeed.Enabled = isCustom;
                _lblCustomSpeed.Enabled = isCustom;
            };

            y += 34;

            // --- 2. SKRÓTY KLAWISZOWE ---
            Label lblRecKey = new Label();
            lblRecKey.Text = Localization.T("menu_rec_key") + ":";
            lblRecKey.Location = new Point(18, y);
            lblRecKey.Size = new Size(185, 20);
            this.Controls.Add(lblRecKey);

            _cbRecordHotkey = new ComboBox();
            _cbRecordHotkey.DropDownStyle = ComboBoxStyle.DropDownList;
            _cbRecordHotkey.Location = new Point(205, y - 2);
            _cbRecordHotkey.Size = new Size(96, 24);
            PopulateHotkeyCombo(_cbRecordHotkey, Settings.RecordHotkey);
            this.Controls.Add(_cbRecordHotkey);

            Button btnCustomRec = new Button();
            btnCustomRec.Text = Localization.T("hotkey_add_custom");
            btnCustomRec.Location = new Point(305, y - 2);
            btnCustomRec.Size = new Size(62, 24);
            btnCustomRec.FlatStyle = FlatStyle.Flat;
            btnCustomRec.Click += delegate { PromptHotkeyForCombo(_cbRecordHotkey, Localization.T("prompt_rec_key_title")); };
            this.Controls.Add(btnCustomRec);

            y += 32;
            Label lblPlayKey = new Label();
            lblPlayKey.Text = Localization.T("menu_play_key") + ":";
            lblPlayKey.Location = new Point(18, y);
            lblPlayKey.Size = new Size(185, 20);
            this.Controls.Add(lblPlayKey);

            _cbPlayHotkey = new ComboBox();
            _cbPlayHotkey.DropDownStyle = ComboBoxStyle.DropDownList;
            _cbPlayHotkey.Location = new Point(205, y - 2);
            _cbPlayHotkey.Size = new Size(96, 24);
            PopulateHotkeyCombo(_cbPlayHotkey, Settings.PlayHotkey);
            this.Controls.Add(_cbPlayHotkey);

            Button btnCustomPlay = new Button();
            btnCustomPlay.Text = Localization.T("hotkey_add_custom");
            btnCustomPlay.Location = new Point(305, y - 2);
            btnCustomPlay.Size = new Size(62, 24);
            btnCustomPlay.FlatStyle = FlatStyle.Flat;
            btnCustomPlay.Click += delegate { PromptHotkeyForCombo(_cbPlayHotkey, Localization.T("prompt_play_key_title")); };
            this.Controls.Add(btnCustomPlay);

            y += 36;

            // --- 3. PĘTLE ---
            Label lblLoops = new Label();
            lblLoops.Text = Localization.T("menu_loops") + ":";
            lblLoops.Location = new Point(18, y);
            lblLoops.Size = new Size(185, 20);
            this.Controls.Add(lblLoops);

            _numLoopCount = new NumericUpDown();
            _numLoopCount.Minimum = 1;
            _numLoopCount.Maximum = 999999;
            _numLoopCount.Value = Settings.LoopCount > 0 ? Settings.LoopCount : 1;
            _numLoopCount.Location = new Point(205, y - 2);
            _numLoopCount.Size = new Size(80, 24);
            this.Controls.Add(_numLoopCount);

            y += 28;
            _chkContinuous = new CheckBox();
            _chkContinuous.Text = Localization.T("menu_cont");
            _chkContinuous.Location = new Point(20, y);
            _chkContinuous.Size = new Size(335, 22);
            _chkContinuous.Checked = (Settings.LoopCount == 0);
            _numLoopCount.Enabled = !_chkContinuous.Checked;
            _chkContinuous.CheckedChanged += delegate
            {
                _numLoopCount.Enabled = !_chkContinuous.Checked;
            };
            this.Controls.Add(_chkContinuous);

            y += 30;

            // --- 4. OPCJE MYSZY, KLAWIATURY I OKNA ---
            _chkRecordKeyboard = new CheckBox();
            _chkRecordKeyboard.Text = Localization.T("menu_rec_kb");
            _chkRecordKeyboard.Location = new Point(20, y);
            _chkRecordKeyboard.Size = new Size(165, 22);
            _chkRecordKeyboard.Checked = Settings.RecordKeyboard;
            this.Controls.Add(_chkRecordKeyboard);

            _chkRecordMouse = new CheckBox();
            _chkRecordMouse.Text = Localization.T("menu_rec_mouse");
            _chkRecordMouse.Location = new Point(195, y);
            _chkRecordMouse.Size = new Size(165, 22);
            _chkRecordMouse.Checked = Settings.RecordMouse;
            this.Controls.Add(_chkRecordMouse);

            _chkRecordKeyboard.CheckedChanged += delegate
            {
                if (!_chkRecordKeyboard.Checked && !_chkRecordMouse.Checked)
                {
                    _chkRecordMouse.Checked = true;
                }
            };
            _chkRecordMouse.CheckedChanged += delegate
            {
                if (!_chkRecordMouse.Checked && !_chkRecordKeyboard.Checked)
                {
                    _chkRecordKeyboard.Checked = true;
                }
                _chkRecordMouseMoves.Enabled = _chkRecordMouse.Checked;
            };

            y += 26;
            _chkRecordMouseMoves = new CheckBox();
            _chkRecordMouseMoves.Text = Localization.T("menu_rec_moves");
            _chkRecordMouseMoves.Location = new Point(20, y);
            _chkRecordMouseMoves.Size = new Size(345, 22);
            _chkRecordMouseMoves.Checked = Settings.RecordMouseMoves;
            _chkRecordMouseMoves.Enabled = _chkRecordMouse.Checked;
            this.Controls.Add(_chkRecordMouseMoves);

            y += 26;
            _chkIgnoreKeysEnabled = new CheckBox();
            _chkIgnoreKeysEnabled.Text = Localization.T("menu_ignore_keys") + ":";
            _chkIgnoreKeysEnabled.Location = new Point(20, y);
            _chkIgnoreKeysEnabled.Size = new Size(345, 22);
            _chkIgnoreKeysEnabled.Checked = Settings.IgnoreKeysEnabled;
            this.Controls.Add(_chkIgnoreKeysEnabled);

            y += 24;
            _lstIgnoredKeys = new ListBox();
            _lstIgnoredKeys.Location = new Point(36, y);
            _lstIgnoredKeys.Size = new Size(210, 58);
            if (Settings.IgnoredKeys != null)
            {
                foreach (Keys k in Settings.IgnoredKeys)
                {
                    _lstIgnoredKeys.Items.Add(new HotkeyItem(k));
                }
            }
            this.Controls.Add(_lstIgnoredKeys);

            Button btnAddIgnored = new Button();
            btnAddIgnored.Text = Localization.T("menu_ignore_add");
            btnAddIgnored.Location = new Point(255, y);
            btnAddIgnored.Size = new Size(100, 26);
            btnAddIgnored.FlatStyle = FlatStyle.Flat;
            btnAddIgnored.Click += delegate
            {
                using (HotkeyPromptForm prompt = new HotkeyPromptForm(Localization.T("prompt_ignore_title"), Keys.None))
                {
                    if (prompt.ShowDialog(this) == DialogResult.OK && prompt.SelectedHotkey != Keys.None)
                    {
                        bool exists = false;
                        foreach (object obj in _lstIgnoredKeys.Items)
                        {
                            HotkeyItem hi = obj as HotkeyItem;
                            if (hi != null && hi.Value == prompt.SelectedHotkey) { exists = true; break; }
                        }
                        if (!exists)
                        {
                            _lstIgnoredKeys.Items.Add(new HotkeyItem(prompt.SelectedHotkey));
                        }
                        _chkIgnoreKeysEnabled.Checked = true;
                    }
                }
            };
            this.Controls.Add(btnAddIgnored);

            Button btnRemoveIgnored = new Button();
            btnRemoveIgnored.Text = Localization.T("seq_btn_remove");
            btnRemoveIgnored.Location = new Point(255, y + 30);
            btnRemoveIgnored.Size = new Size(100, 26);
            btnRemoveIgnored.FlatStyle = FlatStyle.Flat;
            btnRemoveIgnored.Click += delegate
            {
                if (_lstIgnoredKeys.SelectedIndex >= 0)
                {
                    _lstIgnoredKeys.Items.RemoveAt(_lstIgnoredKeys.SelectedIndex);
                }
            };
            this.Controls.Add(btnRemoveIgnored);

            y += 66;
            _chkScaleToScreen = new CheckBox();
            _chkScaleToScreen.Text = Localization.T("menu_scale_screen");
            _chkScaleToScreen.Location = new Point(20, y);
            _chkScaleToScreen.Size = new Size(345, 22);
            _chkScaleToScreen.Checked = Settings.ScaleToScreen;
            this.Controls.Add(_chkScaleToScreen);

            y += 24;
            _chkPlaySound = new CheckBox();
            _chkPlaySound.Text = Localization.T("menu_sound_finish");
            _chkPlaySound.Location = new Point(20, y);
            _chkPlaySound.Size = new Size(345, 22);
            _chkPlaySound.Checked = Settings.PlaySoundOnFinish;
            this.Controls.Add(_chkPlaySound);

            y += 24;
            _chkMinimizeToTray = new CheckBox();
            _chkMinimizeToTray.Text = Localization.T("menu_tray");
            _chkMinimizeToTray.Location = new Point(20, y);
            _chkMinimizeToTray.Size = new Size(345, 22);
            _chkMinimizeToTray.Checked = Settings.MinimizeToTray;
            this.Controls.Add(_chkMinimizeToTray);

            y += 24;
            _chkAlwaysOnTop = new CheckBox();
            _chkAlwaysOnTop.Text = Localization.T("menu_top");
            _chkAlwaysOnTop.Location = new Point(20, y);
            _chkAlwaysOnTop.Size = new Size(345, 22);
            _chkAlwaysOnTop.Checked = Settings.AlwaysOnTop;
            this.Controls.Add(_chkAlwaysOnTop);

            y += 36;

            // --- PRZYCISKI ---
            _btnSave = new Button();
            _btnSave.Text = Localization.T("btn_ok_save");
            _btnSave.Location = new Point(180, y);
            _btnSave.Size = new Size(85, 30);
            _btnSave.BackColor = Color.FromArgb(41, 128, 185);
            _btnSave.ForeColor = Color.White;
            _btnSave.FlatStyle = FlatStyle.Flat;
            _btnSave.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            _btnSave.Click += delegate
            {
                SaveSettings();
                this.DialogResult = DialogResult.OK;
                this.Close();
            };
            this.Controls.Add(_btnSave);

            _btnCancel = new Button();
            _btnCancel.Text = Localization.T("btn_cancel");
            _btnCancel.Location = new Point(275, y);
            _btnCancel.Size = new Size(80, 30);
            _btnCancel.FlatStyle = FlatStyle.Flat;
            _btnCancel.Click += delegate
            {
                this.DialogResult = DialogResult.Cancel;
                this.Close();
            };
            this.Controls.Add(_btnCancel);
        }

        private void SelectCurrentSpeed()
        {
            double sp = Settings.PlaybackSpeed;
            if (Math.Abs(sp - 0.5) < 0.01) _cbSpeed.SelectedIndex = 0;
            else if (Math.Abs(sp - 1.0) < 0.01) _cbSpeed.SelectedIndex = 1;
            else if (Math.Abs(sp - 2.0) < 0.01) _cbSpeed.SelectedIndex = 2;
            else if (Math.Abs(sp - 5.0) < 0.01) _cbSpeed.SelectedIndex = 3;
            else if (Math.Abs(sp - 10.0) < 0.01) _cbSpeed.SelectedIndex = 4;
            else if (Math.Abs(sp - 20.0) < 0.01) _cbSpeed.SelectedIndex = 5;
            else if (sp <= 0.001) _cbSpeed.SelectedIndex = 6;
            else
            {
                _cbSpeed.SelectedIndex = 7; // Custom
                _numCustomSpeed.Value = (decimal)sp;
            }

            bool isCustom = (_cbSpeed.SelectedIndex == 7);
            _numCustomSpeed.Enabled = isCustom;
            _lblCustomSpeed.Enabled = isCustom;
        }

        private void SaveSettings()
        {
            switch (_cbSpeed.SelectedIndex)
            {
                case 0: Settings.PlaybackSpeed = 0.5; break;
                case 1: Settings.PlaybackSpeed = 1.0; break;
                case 2: Settings.PlaybackSpeed = 2.0; break;
                case 3: Settings.PlaybackSpeed = 5.0; break;
                case 4: Settings.PlaybackSpeed = 10.0; break;
                case 5: Settings.PlaybackSpeed = 20.0; break;
                case 6: Settings.PlaybackSpeed = 0.0; break; // Max
                case 7: Settings.PlaybackSpeed = (double)_numCustomSpeed.Value; break;
            }

            Settings.RecordHotkey = ((HotkeyItem)_cbRecordHotkey.SelectedItem).Value;
            Settings.PlayHotkey = ((HotkeyItem)_cbPlayHotkey.SelectedItem).Value;

            if (_chkContinuous.Checked)
            {
                Settings.LoopCount = 0; // Ciągła
            }
            else
            {
                Settings.LoopCount = (int)_numLoopCount.Value;
            }

            Settings.RecordKeyboard = _chkRecordKeyboard.Checked;
            Settings.RecordMouse = _chkRecordMouse.Checked;
            Settings.RecordMouseMoves = _chkRecordMouseMoves.Checked;
            Settings.IgnoreKeysEnabled = _chkIgnoreKeysEnabled.Checked;
            Settings.IgnoredKeys.Clear();
            foreach (object obj in _lstIgnoredKeys.Items)
            {
                HotkeyItem hi = obj as HotkeyItem;
                if (hi != null)
                {
                    Settings.IgnoredKeys.Add(hi.Value);
                }
            }
            Settings.ScaleToScreen = _chkScaleToScreen.Checked;
            Settings.PlaySoundOnFinish = _chkPlaySound.Checked;
            Settings.MinimizeToTray = _chkMinimizeToTray.Checked;
            Settings.AlwaysOnTop = _chkAlwaysOnTop.Checked;
        }

        private void PopulateHotkeyCombo(ComboBox combo, Keys current)
        {
            combo.Items.Clear();
            int selectedIndex = -1;
            foreach (Keys k in GlobalHotkeyHook.PredefinedHotkeys)
            {
                int idx = combo.Items.Add(new HotkeyItem(k));
                if (k == current) selectedIndex = idx;
            }

            if (selectedIndex < 0 && current != Keys.None)
            {
                selectedIndex = combo.Items.Add(new HotkeyItem(current));
            }

            combo.SelectedIndex = (selectedIndex >= 0) ? selectedIndex : 0;
        }

        private void PromptHotkeyForCombo(ComboBox combo, string title)
        {
            HotkeyItem currentItem = combo.SelectedItem as HotkeyItem;
            Keys current = (currentItem != null) ? currentItem.Value : Keys.None;

            using (HotkeyPromptForm prompt = new HotkeyPromptForm(title, current))
            {
                if (prompt.ShowDialog(this) == DialogResult.OK)
                {
                    PopulateHotkeyCombo(combo, prompt.SelectedHotkey);
                }
            }
        }

        private class HotkeyItem
        {
            public Keys Value { get; private set; }

            public HotkeyItem(Keys value)
            {
                Value = value;
            }

            public override string ToString()
            {
                return GlobalHotkeyHook.FormatHotkey(Value);
            }
        }
    }
}
