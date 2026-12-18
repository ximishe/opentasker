using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using OpenTasker.Core;
using OpenTasker.Model;

namespace OpenTasker.UI
{
    public class MacroSequenceForm : Form
    {
        private MacroSequence _sequence;
        private MacroPlayer _player;
        private AppSettings _settings;

        private ListView _listView;
        private NumericUpDown _numItemRepeat;
        private Button _btnAdd;
        private Button _btnAddWait;
        private Button _btnUp;
        private Button _btnDown;
        private Button _btnRemove;
        private Button _btnClear;

        private NumericUpDown _numSeqLoops;
        private CheckBox _chkSeqContinuous;
        private CheckBox _chkSkipMissing;

        private Button _btnLoadSeq;
        private Button _btnSaveSeq;
        private Button _btnPlaySeq;
        private Label _lblStatus;

        private Label _lblStepRep;
        private Label _lblSeqLoop;
        private bool _updatingUI;

        public MacroSequenceForm(MacroSequence sequence, MacroPlayer player, AppSettings settings)
        {
            _sequence = sequence ?? new MacroSequence();
            _player = player;
            _settings = settings;

            InitializeComponent();
            RefreshList();
            SyncControlsFromSequence();
            AttachPlayerEvents();
            SetPlayingUI(_player.IsPlaying);
        }

        private void InitializeComponent()
        {
            this.Text = Localization.T("seq_title");
            this.Size = new Size(640, 440);
            this.MinimumSize = new Size(580, 400);
            this.StartPosition = FormStartPosition.CenterParent;
            this.Font = new Font("Segoe UI", 9F);
            this.BackColor = Color.FromArgb(246, 247, 250);
            this.TopMost = _settings.AlwaysOnTop;

            _listView = new ListView();
            _listView.Location = new Point(14, 14);
            _listView.Size = new Size(465, 250);
            _listView.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            _listView.View = View.Details;
            _listView.FullRowSelect = true;
            _listView.GridLines = true;
            _listView.CheckBoxes = true;
            _listView.HideSelection = false;
            _listView.Columns.Add(Localization.T("seq_col_on"), 36);
            _listView.Columns.Add("#", 30);
            _listView.Columns.Add(Localization.T("seq_col_file"), 195);
            _listView.Columns.Add(Localization.T("seq_col_rep"), 72);
            _listView.Columns.Add(Localization.T("seq_col_speed"), 65);
            _listView.Columns.Add(Localization.T("seq_col_status"), 60);
            _listView.ItemChecked += ListView_ItemChecked;
            _listView.SelectedIndexChanged += ListView_SelectedIndexChanged;
            this.Controls.Add(_listView);

            int rx = 490;
            int ry = 14;

            _btnAdd = CreateActionButton(Localization.T("seq_btn_add"), rx, ry, 122, 30);
            _btnAdd.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnAdd.Click += delegate { AddMacros(); };
            this.Controls.Add(_btnAdd);

            ry += 34;
            _btnAddWait = CreateActionButton(Localization.T("seq_btn_add_wait"), rx, ry, 122, 28);
            _btnAddWait.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnAddWait.Click += delegate { AddWaitStep(); };
            this.Controls.Add(_btnAddWait);

            ry += 34;
            _lblStepRep = new Label();
            _lblStepRep.Text = Localization.T("seq_lbl_step_rep");
            _lblStepRep.Location = new Point(rx, ry);
            _lblStepRep.Size = new Size(122, 18);
            _lblStepRep.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            this.Controls.Add(_lblStepRep);

            ry += 20;
            _numItemRepeat = new NumericUpDown();
            _numItemRepeat.Location = new Point(rx, ry);
            _numItemRepeat.Size = new Size(122, 24);
            _numItemRepeat.Minimum = 1;
            _numItemRepeat.Maximum = 999999;
            _numItemRepeat.Enabled = false;
            _numItemRepeat.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _numItemRepeat.ValueChanged += NumItemRepeat_ValueChanged;
            this.Controls.Add(_numItemRepeat);

            ry += 34;
            _btnUp = CreateActionButton(Localization.T("seq_btn_up"), rx, ry, 122, 28);
            _btnUp.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnUp.Click += delegate { MoveSelected(-1); };
            this.Controls.Add(_btnUp);

            ry += 34;
            _btnDown = CreateActionButton(Localization.T("seq_btn_down"), rx, ry, 122, 28);
            _btnDown.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnDown.Click += delegate { MoveSelected(1); };
            this.Controls.Add(_btnDown);

            ry += 34;
            _btnRemove = CreateActionButton(Localization.T("seq_btn_remove"), rx, ry, 122, 28);
            _btnRemove.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnRemove.Click += delegate { RemoveSelected(); };
            this.Controls.Add(_btnRemove);

            ry += 34;
            _btnClear = CreateActionButton(Localization.T("seq_btn_clear"), rx, ry, 122, 28);
            _btnClear.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnClear.Click += delegate
            {
                _sequence.Items.Clear();
                RefreshList();
                _lblStatus.Text = Localization.T("seq_status_cleared");
            };
            this.Controls.Add(_btnClear);

            // Sekcja opcji sekwencji
            int by = 276;
            _lblSeqLoop = new Label();
            _lblSeqLoop.Text = Localization.T("seq_lbl_loops");
            _lblSeqLoop.Location = new Point(14, by + 3);
            _lblSeqLoop.Size = new Size(135, 20);
            _lblSeqLoop.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            this.Controls.Add(_lblSeqLoop);

            _numSeqLoops = new NumericUpDown();
            _numSeqLoops.Location = new Point(152, by);
            _numSeqLoops.Size = new Size(72, 24);
            _numSeqLoops.Minimum = 1;
            _numSeqLoops.Maximum = 999999;
            _numSeqLoops.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            _numSeqLoops.ValueChanged += delegate
            {
                if (!_updatingUI && !_chkSeqContinuous.Checked)
                {
                    _sequence.SequenceLoopCount = (int)_numSeqLoops.Value;
                }
            };
            this.Controls.Add(_numSeqLoops);

            _chkSeqContinuous = new CheckBox();
            _chkSeqContinuous.Text = Localization.T("seq_chk_cont");
            _chkSeqContinuous.Location = new Point(236, by + 2);
            _chkSeqContinuous.Size = new Size(145, 22);
            _chkSeqContinuous.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            _chkSeqContinuous.CheckedChanged += delegate
            {
                _numSeqLoops.Enabled = !_chkSeqContinuous.Checked;
                if (!_updatingUI)
                {
                    _sequence.SequenceLoopCount = _chkSeqContinuous.Checked ? 0 : (int)_numSeqLoops.Value;
                }
            };
            this.Controls.Add(_chkSeqContinuous);

            _chkSkipMissing = new CheckBox();
            _chkSkipMissing.Text = Localization.T("seq_chk_skip");
            _chkSkipMissing.Location = new Point(390, by + 2);
            _chkSkipMissing.Size = new Size(190, 22);
            _chkSkipMissing.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            _chkSkipMissing.CheckedChanged += delegate
            {
                if (!_updatingUI)
                {
                    _sequence.SkipMissingFiles = _chkSkipMissing.Checked;
                }
            };
            this.Controls.Add(_chkSkipMissing);

            // Dolne przyciski: Zapis/Odczyt/Odtwórz
            by += 36;
            _btnLoadSeq = CreateActionButton(Localization.T("seq_btn_load"), 14, by, 145, 32);
            _btnLoadSeq.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            _btnLoadSeq.Click += delegate { LoadSequence(); };
            this.Controls.Add(_btnLoadSeq);

            _btnSaveSeq = CreateActionButton(Localization.T("seq_btn_save"), 166, by, 145, 32);
            _btnSaveSeq.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            _btnSaveSeq.Click += delegate { SaveSequence(); };
            this.Controls.Add(_btnSaveSeq);

            _btnPlaySeq = CreateActionButton(Localization.T("seq_btn_play"), 432, by, 180, 32);
            _btnPlaySeq.BackColor = Color.FromArgb(39, 174, 96);
            _btnPlaySeq.ForeColor = Color.White;
            _btnPlaySeq.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            _btnPlaySeq.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            _btnPlaySeq.Click += delegate { TogglePlaySequence(); };
            this.Controls.Add(_btnPlaySeq);

            by += 40;
            _lblStatus = new Label();
            _lblStatus.Text = Localization.T("seq_status_ready");
            _lblStatus.Location = new Point(14, by);
            _lblStatus.Size = new Size(598, 20);
            _lblStatus.ForeColor = Color.FromArgb(70, 80, 90);
            _lblStatus.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            this.Controls.Add(_lblStatus);
        }

        public void ApplyLanguage()
        {
            this.Text = Localization.T("seq_title");
            _listView.Columns[0].Text = Localization.T("seq_col_on");
            _listView.Columns[2].Text = Localization.T("seq_col_file");
            _listView.Columns[3].Text = Localization.T("seq_col_rep");
            _listView.Columns[4].Text = Localization.T("seq_col_speed");
            _listView.Columns[5].Text = Localization.T("seq_col_status");

            _btnAdd.Text = Localization.T("seq_btn_add");
            _btnAddWait.Text = Localization.T("seq_btn_add_wait");
            _lblStepRep.Text = Localization.T("seq_lbl_step_rep");
            _btnUp.Text = Localization.T("seq_btn_up");
            _btnDown.Text = Localization.T("seq_btn_down");
            _btnRemove.Text = Localization.T("seq_btn_remove");
            _btnClear.Text = Localization.T("seq_btn_clear");
            _lblSeqLoop.Text = Localization.T("seq_lbl_loops");
            _chkSeqContinuous.Text = Localization.T("seq_chk_cont");
            _chkSkipMissing.Text = Localization.T("seq_chk_skip");
            _btnLoadSeq.Text = Localization.T("seq_btn_load");
            _btnSaveSeq.Text = Localization.T("seq_btn_save");
            _btnPlaySeq.Text = _player.IsPlaying ? Localization.T("seq_btn_stop") : Localization.T("seq_btn_play");
            if (!_player.IsPlaying)
            {
                _lblStatus.Text = Localization.T("seq_status_ready");
            }
            RefreshList();
        }

        private Button CreateActionButton(string text, int x, int y, int w, int h)
        {
            Button btn = new Button();
            btn.Text = text;
            btn.Location = new Point(x, y);
            btn.Size = new Size(w, h);
            btn.BackColor = Color.FromArgb(248, 249, 252);
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderColor = Color.FromArgb(200, 206, 216);
            btn.Cursor = Cursors.Hand;
            return btn;
        }

        private void AttachPlayerEvents()
        {
            Action onStarted = delegate
            {
                if (this.IsDisposed || !this.IsHandleCreated) return;
                this.BeginInvoke(new Action(delegate
                {
                    SetPlayingUI(true);
                }));
            };

            Action<string> onSeqStatus = delegate(string status)
            {
                if (this.IsDisposed || !this.IsHandleCreated) return;
                this.BeginInvoke(new Action(delegate
                {
                    _lblStatus.Text = status;
                }));
            };

            Action<bool> onFinished = delegate(bool cancelled)
            {
                if (this.IsDisposed || !this.IsHandleCreated) return;
                this.BeginInvoke(new Action(delegate
                {
                    SetPlayingUI(false);
                    _lblStatus.Text = cancelled ? Localization.T("seq_status_stopped") : Localization.T("seq_status_done");
                }));
            };

            _player.PlaybackStarted += onStarted;
            _player.SequenceStatusChanged += onSeqStatus;
            _player.PlaybackFinished += onFinished;

            this.FormClosing += delegate
            {
                _player.PlaybackStarted -= onStarted;
                _player.SequenceStatusChanged -= onSeqStatus;
                _player.PlaybackFinished -= onFinished;
            };
        }

        private void SyncControlsFromSequence()
        {
            _updatingUI = true;
            try
            {
                _chkSeqContinuous.Checked = (_sequence.SequenceLoopCount <= 0);
                _numSeqLoops.Value = (_sequence.SequenceLoopCount > 0) ? _sequence.SequenceLoopCount : 1;
                _numSeqLoops.Enabled = !_chkSeqContinuous.Checked;
                _chkSkipMissing.Checked = _sequence.SkipMissingFiles;
            }
            finally
            {
                _updatingUI = false;
            }
        }

        private void RefreshList()
        {
            _updatingUI = true;
            try
            {
                int prevSelected = (_listView.SelectedIndices.Count > 0) ? _listView.SelectedIndices[0] : -1;
                _listView.Items.Clear();

                for (int i = 0; i < _sequence.Items.Count; i++)
                {
                    MacroSequenceItem item = _sequence.Items[i];
                    if (item.WaitSeconds > 0)
                    {
                        ListViewItem waitLvi = new ListViewItem("");
                        waitLvi.Checked = item.Enabled;
                        waitLvi.SubItems.Add((i + 1).ToString());
                        waitLvi.SubItems.Add(Localization.Tf("seq_wait_item", item.WaitSeconds));
                        waitLvi.SubItems.Add("-");
                        waitLvi.SubItems.Add("-");
                        waitLvi.SubItems.Add(Localization.T("seq_status_ok"));
                        waitLvi.Tag = item;
                        _listView.Items.Add(waitLvi);
                        continue;
                    }

                    bool exists = !string.IsNullOrEmpty(item.FilePath) && File.Exists(item.FilePath);
                    string fileName = string.IsNullOrEmpty(item.FilePath) ? "(brak)" : Path.GetFileName(item.FilePath);
                    string speedText = "?";
                    string statusText = exists ? Localization.T("seq_status_ok") : Localization.T("seq_status_missing");

                    if (exists)
                    {
                        try
                        {
                            TaskMacro macro = Storage.LoadFromFile(item.FilePath);
                            if (macro != null && macro.Settings != null)
                            {
                                speedText = (macro.Settings.PlaybackSpeed <= 0.001)
                                    ? "Max"
                                    : string.Format("{0:0.##}x", macro.Settings.PlaybackSpeed);
                            }
                            else
                            {
                                speedText = Localization.T("seq_speed_default");
                            }
                        }
                        catch
                        {
                            statusText = Localization.T("seq_status_err");
                        }
                    }

                    ListViewItem lvi = new ListViewItem("");
                    lvi.Checked = item.Enabled;
                    lvi.SubItems.Add((i + 1).ToString());
                    lvi.SubItems.Add(fileName);
                    lvi.SubItems.Add(item.RepeatCount + "x");
                    lvi.SubItems.Add(speedText);
                    lvi.SubItems.Add(statusText);
                    lvi.ToolTipText = item.FilePath ?? "";
                    lvi.Tag = item;
                    if (!exists)
                    {
                        lvi.ForeColor = Color.FromArgb(192, 57, 43);
                    }
                    _listView.Items.Add(lvi);
                }

                if (prevSelected >= 0 && prevSelected < _listView.Items.Count)
                {
                    _listView.Items[prevSelected].Selected = true;
                }
            }
            finally
            {
                _updatingUI = false;
            }
            UpdateSelectedControls();
        }

        private void ListView_ItemChecked(object sender, ItemCheckedEventArgs e)
        {
            if (_updatingUI) return;
            MacroSequenceItem item = e.Item.Tag as MacroSequenceItem;
            if (item != null)
            {
                item.Enabled = e.Item.Checked;
            }
        }

        private void ListView_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdateSelectedControls();
        }

        private void UpdateSelectedControls()
        {
            _updatingUI = true;
            try
            {
                if (_listView.SelectedIndices.Count > 0)
                {
                    int idx = _listView.SelectedIndices[0];
                    MacroSequenceItem item = _sequence.Items[idx];
                    bool isWait = (item.WaitSeconds > 0);
                    _numItemRepeat.Enabled = !isWait;
                    _numItemRepeat.Value = (!isWait && item.RepeatCount > 0) ? item.RepeatCount : 1;
                    _btnUp.Enabled = (idx > 0);
                    _btnDown.Enabled = (idx < _sequence.Items.Count - 1);
                    _btnRemove.Enabled = true;
                }
                else
                {
                    _numItemRepeat.Enabled = false;
                    _btnUp.Enabled = false;
                    _btnDown.Enabled = false;
                    _btnRemove.Enabled = false;
                }
            }
            finally
            {
                _updatingUI = false;
            }
        }

        private void NumItemRepeat_ValueChanged(object sender, EventArgs e)
        {
            if (_updatingUI || _listView.SelectedIndices.Count == 0) return;
            int idx = _listView.SelectedIndices[0];
            _sequence.Items[idx].RepeatCount = (int)_numItemRepeat.Value;
            _listView.Items[idx].SubItems[3].Text = _sequence.Items[idx].RepeatCount + "x";
        }

        private void AddWaitStep()
        {
            using (Form prompt = new Form())
            {
                prompt.Text = Localization.T("seq_wait_title");
                prompt.Size = new Size(270, 140);
                prompt.StartPosition = FormStartPosition.CenterParent;
                prompt.FormBorderStyle = FormBorderStyle.FixedDialog;
                prompt.MaximizeBox = false;
                prompt.MinimizeBox = false;
                prompt.Font = new Font("Segoe UI", 9F);

                Label lbl = new Label();
                lbl.Text = Localization.T("seq_wait_label");
                lbl.Location = new Point(20, 14);
                lbl.Size = new Size(220, 18);

                NumericUpDown num = new NumericUpDown();
                num.DecimalPlaces = 1;
                num.Increment = 0.5m;
                num.Minimum = 0.1m;
                num.Maximum = 86400.0m;
                num.Value = 2.0m;
                num.Location = new Point(20, 36);
                num.Size = new Size(210, 24);

                Button btnOk = new Button();
                btnOk.Text = Localization.T("btn_ok_save");
                btnOk.DialogResult = DialogResult.OK;
                btnOk.Location = new Point(85, 68);
                btnOk.Size = new Size(85, 28);

                prompt.Controls.Add(lbl);
                prompt.Controls.Add(num);
                prompt.Controls.Add(btnOk);
                prompt.AcceptButton = btnOk;

                if (prompt.ShowDialog(this) == DialogResult.OK)
                {
                    _sequence.Items.Add(new MacroSequenceItem
                    {
                        WaitSeconds = (double)num.Value,
                        RepeatCount = 1,
                        Enabled = true
                    });
                    RefreshList();
                }
            }
        }

        private void AddMacros()
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = Localization.T("seq_dlg_add");
                ofd.Filter = Localization.T("dlg_open_filter");
                ofd.Multiselect = true;
                if (ofd.ShowDialog(this) == DialogResult.OK)
                {
                    foreach (string file in ofd.FileNames)
                    {
                        int defaultRepeat = 1;
                        try
                        {
                            TaskMacro macro = Storage.LoadFromFile(file);
                            if (macro != null && macro.Settings != null && macro.Settings.LoopCount > 0)
                            {
                                defaultRepeat = macro.Settings.LoopCount;
                            }
                        }
                        catch
                        {
                        }

                        _sequence.Items.Add(new MacroSequenceItem
                        {
                            FilePath = file,
                            RepeatCount = defaultRepeat,
                            Enabled = true
                        });
                    }
                    RefreshList();
                }
            }
        }

        private void MoveSelected(int delta)
        {
            if (_listView.SelectedIndices.Count == 0) return;
            int idx = _listView.SelectedIndices[0];
            int target = idx + delta;
            if (target < 0 || target >= _sequence.Items.Count) return;

            MacroSequenceItem item = _sequence.Items[idx];
            _sequence.Items.RemoveAt(idx);
            _sequence.Items.Insert(target, item);

            RefreshList();
            _listView.Items[target].Selected = true;
        }

        private void RemoveSelected()
        {
            if (_listView.SelectedIndices.Count == 0) return;
            int idx = _listView.SelectedIndices[0];
            _sequence.Items.RemoveAt(idx);
            RefreshList();
        }

        private void SaveSequence()
        {
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Title = Localization.T("seq_dlg_save");
                sfd.Filter = Localization.T("seq_dlg_filter_save");
                sfd.DefaultExt = "otmacro";
                sfd.FileName = "moje_makra.otmacro";
                if (sfd.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        Storage.SaveSequenceToFile(sfd.FileName, _sequence);
                        _lblStatus.Text = Localization.Tf("seq_status_saved", Path.GetFileName(sfd.FileName));
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, Localization.Tf("msg_save_err", ex.Message), Localization.T("msg_error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void LoadSequence()
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = Localization.T("seq_dlg_load");
                ofd.Filter = Localization.T("seq_dlg_filter_load");
                if (ofd.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        MacroSequence loaded = Storage.LoadSequenceFromFile(ofd.FileName);
                        if (loaded != null && loaded.Items != null)
                        {
                            _sequence.Items.Clear();
                            _sequence.Items.AddRange(loaded.Items);
                            _sequence.SequenceLoopCount = loaded.SequenceLoopCount;
                            _sequence.LoopDelayMs = loaded.LoopDelayMs;
                            _sequence.SkipMissingFiles = loaded.SkipMissingFiles;
                            if (loaded.Schedule != null)
                            {
                                if (_sequence.Schedule == null) _sequence.Schedule = new ScheduleConfig();
                                _sequence.Schedule.CopyFrom(loaded.Schedule);
                            }
                            SyncControlsFromSequence();
                            RefreshList();
                            _lblStatus.Text = Localization.Tf("seq_status_loaded", Path.GetFileName(ofd.FileName));
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, Localization.Tf("msg_load_err", ex.Message), Localization.T("msg_error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void TogglePlaySequence()
        {
            if (!_player.IsPlaying)
            {
                if (_sequence.Items.Count == 0)
                {
                    MessageBox.Show(this, Localization.T("seq_msg_empty"), Localization.T("btn_macros"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                SetPlayingUI(true);
                _player.PlaySequence(_sequence, _settings.PlaybackSpeed, _settings.LoopDelayMs, _settings.ScaleToScreen);
            }
            else
            {
                _player.Stop();
                SetPlayingUI(false);
                _lblStatus.Text = Localization.T("seq_status_stopped");
            }
        }

        private void SetPlayingUI(bool playing)
        {
            _btnPlaySeq.Text = playing ? Localization.T("seq_btn_stop") : Localization.T("seq_btn_play");
            _btnPlaySeq.BackColor = playing ? Color.FromArgb(231, 76, 60) : Color.FromArgb(39, 174, 96);
            _btnAdd.Enabled = !playing;
            _btnAddWait.Enabled = !playing;
            _btnLoadSeq.Enabled = !playing;
            _btnSaveSeq.Enabled = !playing;
            _btnClear.Enabled = !playing && _sequence.Items.Count > 0;
            _btnRemove.Enabled = !playing && _listView.SelectedIndices.Count > 0;
            _btnUp.Enabled = !playing && _listView.SelectedIndices.Count > 0 && _listView.SelectedIndices[0] > 0;
            _btnDown.Enabled = !playing && _listView.SelectedIndices.Count > 0 && _listView.SelectedIndices[0] < _sequence.Items.Count - 1;
        }
    }
}
