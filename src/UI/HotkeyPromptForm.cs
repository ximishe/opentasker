using System;
using System.Drawing;
using System.Windows.Forms;
using OpenTasker.Core;

namespace OpenTasker.UI
{
    public class HotkeyPromptForm : Form
    {
        public Keys SelectedHotkey { get; private set; }

        public HotkeyPromptForm(string title, Keys currentHotkey)
        {
            SelectedHotkey = currentHotkey;

            this.Text = title;
            this.Size = new Size(320, 145);
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ShowIcon = false;
            this.KeyPreview = true;
            this.Font = new Font("Segoe UI", 9F);
            this.BackColor = Color.FromArgb(246, 247, 250);

            Label lbl = new Label();
            lbl.Text = Localization.Tf("prompt_hotkey_msg", GlobalHotkeyHook.FormatHotkey(currentHotkey));
            lbl.Location = new Point(16, 14);
            lbl.Size = new Size(276, 62);
            lbl.TextAlign = ContentAlignment.MiddleCenter;
            this.Controls.Add(lbl);

            Button btnCancel = new Button();
            btnCancel.Text = Localization.T("btn_cancel");
            btnCancel.DialogResult = DialogResult.Cancel;
            btnCancel.Location = new Point(115, 80);
            btnCancel.Size = new Size(80, 26);
            btnCancel.FlatStyle = FlatStyle.Flat;
            btnCancel.TabStop = false;
            this.Controls.Add(btnCancel);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            e.SuppressKeyPress = true;
            e.Handled = true;

            if (e.KeyCode == Keys.Escape && e.Modifiers == Keys.None)
            {
                this.DialogResult = DialogResult.Cancel;
                this.Close();
                return;
            }

            if (!GlobalHotkeyHook.IsModifierKey(e.KeyCode))
            {
                SelectedHotkey = e.KeyData;
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
        }
    }
}
