using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using OpenTasker.Core;
using OpenTasker.Model;

namespace OpenTasker.UI
{
    public class ScheduleForm : Form
    {
        public ScheduleConfig Config { get; private set; }

        private CheckBox _chkEnabled;
        private RadioButton _rbTimes;
        private RadioButton _rbInterval;

        private DateTimePicker _dtpTime;
        private Button _btnAddTime;
        private Button _btnRemoveTime;
        private ListBox _lstTimes;

        private NumericUpDown _numInterval;
        private Button _btn15m;
        private Button _btn30m;
        private Button _btn60m;

        private RadioButton _rbContinuous;
        private RadioButton _rbOnce;

        public ScheduleForm(ScheduleConfig currentConfig, bool alwaysOnTop)
        {
            Config = (currentConfig != null) ? currentConfig.Clone() : new ScheduleConfig();
            InitializeComponent(alwaysOnTop);
        }

        private void InitializeComponent(bool alwaysOnTop)
        {
            this.Text = Localization.T("sched_title");
            this.Size = new Size(420, 405);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.StartPosition = FormStartPosition.CenterParent;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ShowIcon = false;
            this.Font = new Font("Segoe UI", 9F);
            this.BackColor = Color.FromArgb(246, 247, 250);
            this.TopMost = alwaysOnTop;

            int y = 14;
            _chkEnabled = new CheckBox();
            _chkEnabled.Text = Localization.T("sched_enable");
            _chkEnabled.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            _chkEnabled.Location = new Point(16, y);
            _chkEnabled.Size = new Size(380, 24);
            _chkEnabled.Checked = Config.Enabled;
            this.Controls.Add(_chkEnabled);

            y += 32;
            _rbTimes = new RadioButton();
            _rbTimes.Text = Localization.T("sched_mode_times");
            _rbTimes.Location = new Point(16, y);
            _rbTimes.Size = new Size(375, 22);
            _rbTimes.Checked = (Config.Mode == ScheduleMode.SpecificTimes);
            _rbTimes.CheckedChanged += delegate { UpdateModeControls(); };
            this.Controls.Add(_rbTimes);

            y += 26;
            _dtpTime = new DateTimePicker();
            _dtpTime.Format = DateTimePickerFormat.Custom;
            _dtpTime.CustomFormat = "HH:mm";
            _dtpTime.ShowUpDown = true;
            _dtpTime.Location = new Point(36, y);
            _dtpTime.Size = new Size(76, 24);
            this.Controls.Add(_dtpTime);

            _btnAddTime = new Button();
            _btnAddTime.Text = Localization.T("sched_add_time");
            _btnAddTime.Location = new Point(120, y - 1);
            _btnAddTime.Size = new Size(80, 25);
            _btnAddTime.FlatStyle = FlatStyle.Flat;
            _btnAddTime.Click += delegate
            {
                string t = _dtpTime.Value.ToString("HH:mm");
                if (!_lstTimes.Items.Contains(t))
                {
                    _lstTimes.Items.Add(t);
                    SortTimesList();
                }
                _rbTimes.Checked = true;
            };
            this.Controls.Add(_btnAddTime);

            _btnRemoveTime = new Button();
            _btnRemoveTime.Text = Localization.T("sched_remove_time");
            _btnRemoveTime.Location = new Point(206, y - 1);
            _btnRemoveTime.Size = new Size(80, 25);
            _btnRemoveTime.FlatStyle = FlatStyle.Flat;
            _btnRemoveTime.Click += delegate
            {
                if (_lstTimes.SelectedIndex >= 0)
                {
                    _lstTimes.Items.RemoveAt(_lstTimes.SelectedIndex);
                }
            };
            this.Controls.Add(_btnRemoveTime);

            y += 30;
            _lstTimes = new ListBox();
            _lstTimes.Location = new Point(36, y);
            _lstTimes.Size = new Size(250, 72);
            if (Config.SpecificTimes != null)
            {
                foreach (string t in Config.SpecificTimes)
                {
                    if (!string.IsNullOrEmpty(t) && !_lstTimes.Items.Contains(t))
                    {
                        _lstTimes.Items.Add(t);
                    }
                }
                SortTimesList();
            }
            this.Controls.Add(_lstTimes);

            y += 82;
            _rbInterval = new RadioButton();
            _rbInterval.Text = Localization.T("sched_mode_interval");
            _rbInterval.Location = new Point(16, y);
            _rbInterval.Size = new Size(375, 22);
            _rbInterval.Checked = (Config.Mode == ScheduleMode.Interval);
            _rbInterval.CheckedChanged += delegate { UpdateModeControls(); };
            this.Controls.Add(_rbInterval);

            y += 26;
            _numInterval = new NumericUpDown();
            _numInterval.Location = new Point(36, y);
            _numInterval.Size = new Size(76, 24);
            _numInterval.Minimum = 1;
            _numInterval.Maximum = 1440;
            _numInterval.Value = (Config.IntervalMinutes >= 1 && Config.IntervalMinutes <= 1440) ? Config.IntervalMinutes : 15;
            this.Controls.Add(_numInterval);

            Label lblMin = new Label();
            lblMin.Text = Localization.T("sched_min");
            lblMin.Location = new Point(116, y + 3);
            lblMin.Size = new Size(36, 20);
            this.Controls.Add(lblMin);

            _btn15m = CreatePresetBtn("15m", 156, y - 1, 46, 25);
            _btn15m.Click += delegate { _numInterval.Value = 15; _rbInterval.Checked = true; };
            this.Controls.Add(_btn15m);

            _btn30m = CreatePresetBtn("30m", 206, y - 1, 46, 25);
            _btn30m.Click += delegate { _numInterval.Value = 30; _rbInterval.Checked = true; };
            this.Controls.Add(_btn30m);

            _btn60m = CreatePresetBtn("1h", 256, y - 1, 46, 25);
            _btn60m.Click += delegate { _numInterval.Value = 60; _rbInterval.Checked = true; };
            this.Controls.Add(_btn60m);

            y += 36;
            Panel repeatPanel = new Panel();
            repeatPanel.Location = new Point(16, y);
            repeatPanel.Size = new Size(375, 26);

            _rbContinuous = new RadioButton();
            _rbContinuous.Text = Localization.T("sched_repeat_cont");
            _rbContinuous.Location = new Point(0, 2);
            _rbContinuous.Size = new Size(185, 22);
            _rbContinuous.Checked = !Config.RunOnce;

            _rbOnce = new RadioButton();
            _rbOnce.Text = Localization.T("sched_repeat_once");
            _rbOnce.Location = new Point(195, 2);
            _rbOnce.Size = new Size(170, 22);
            _rbOnce.Checked = Config.RunOnce;

            repeatPanel.Controls.Add(_rbContinuous);
            repeatPanel.Controls.Add(_rbOnce);
            this.Controls.Add(repeatPanel);

            y += 32;
            Label lblInfo = new Label();
            lblInfo.Text = Localization.T("sched_info");
            lblInfo.Location = new Point(16, y);
            lblInfo.Size = new Size(375, 34);
            lblInfo.ForeColor = Color.FromArgb(80, 90, 100);
            lblInfo.Font = new Font("Segoe UI", 8F);
            this.Controls.Add(lblInfo);

            y += 42;
            Button btnSave = new Button();
            btnSave.Text = Localization.T("btn_ok_save");
            btnSave.Location = new Point(215, y);
            btnSave.Size = new Size(85, 30);
            btnSave.BackColor = Color.FromArgb(41, 128, 185);
            btnSave.ForeColor = Color.White;
            btnSave.FlatStyle = FlatStyle.Flat;
            btnSave.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btnSave.Click += delegate
            {
                SaveToConfig();
                this.DialogResult = DialogResult.OK;
                this.Close();
            };
            this.Controls.Add(btnSave);

            Button btnCancel = new Button();
            btnCancel.Text = Localization.T("btn_cancel");
            btnCancel.Location = new Point(308, y);
            btnCancel.Size = new Size(82, 30);
            btnCancel.FlatStyle = FlatStyle.Flat;
            btnCancel.Click += delegate
            {
                this.DialogResult = DialogResult.Cancel;
                this.Close();
            };
            this.Controls.Add(btnCancel);

            UpdateModeControls();
        }

        private Button CreatePresetBtn(string text, int x, int y, int w, int h)
        {
            Button btn = new Button();
            btn.Text = text;
            btn.Location = new Point(x, y);
            btn.Size = new Size(w, h);
            btn.FlatStyle = FlatStyle.Flat;
            btn.BackColor = Color.FromArgb(248, 249, 252);
            return btn;
        }

        private void UpdateModeControls()
        {
            bool isTimes = _rbTimes.Checked;
            _dtpTime.Enabled = isTimes;
            _btnAddTime.Enabled = isTimes;
            _btnRemoveTime.Enabled = isTimes;
            _lstTimes.Enabled = isTimes;

            _numInterval.Enabled = !isTimes;
        }

        private void SortTimesList()
        {
            List<string> items = new List<string>();
            foreach (object obj in _lstTimes.Items)
            {
                items.Add(obj.ToString());
            }
            items.Sort(StringComparer.Ordinal);
            _lstTimes.Items.Clear();
            foreach (string s in items)
            {
                _lstTimes.Items.Add(s);
            }
        }

        private void SaveToConfig()
        {
            Config.Enabled = _chkEnabled.Checked;
            Config.Mode = _rbTimes.Checked ? ScheduleMode.SpecificTimes : ScheduleMode.Interval;
            Config.SpecificTimes.Clear();
            foreach (object obj in _lstTimes.Items)
            {
                Config.SpecificTimes.Add(obj.ToString());
            }
            Config.IntervalMinutes = (int)_numInterval.Value;
            Config.RunOnce = _rbOnce.Checked;
        }
    }
}
