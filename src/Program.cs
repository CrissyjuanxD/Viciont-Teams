using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

[assembly: AssemblyTitle("Viciont Tems")]
[assembly: AssemblyProduct("Viciont Tems")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace ViciontTems
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            bool first;
            using (var instance = new Mutex(false, @"Local\ViciontTems_81dd5f19", out first))
            {
                if (!first)
                {
                    MessageBox.Show("Viciont Tems ya está abierto. Busca su icono en la bandeja del sistema.",
                        "Viciont Tems", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                using (var hook = new KeyboardHook())
                using (var form = new MainForm(hook))
                    Application.Run(form);
            }
        }
    }

    internal sealed class MainForm : Form
    {
        readonly string path = Path.Combine(Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData), "Viciont Tems", "ajustes.ini");
        readonly KeyboardHook hook;
        readonly Settings settings;
        readonly ListView list = new ListView();
        readonly Button toggle = new Button(), all = new Button();
        readonly Label state = new Label(), info = new Label();
        readonly NotifyIcon tray = new NotifyIcon();
        readonly ContextMenuStrip menu = new ContextMenuStrip();
        readonly ToolStripMenuItem trayToggle = new ToolStripMenuItem();
        const string Hint = "Minimizar envía la aplicación a la bandeja. Cerrar detiene la protección.";
        bool updating, failed, closed;
        Task<bool> pending = Task.FromResult(true);
        FormWindowState previous = FormWindowState.Normal;

        public MainForm(KeyboardHook hook)
        {
            this.hook = hook;
            try { settings = Settings.Read(path); }
            catch (Exception ex) when (Settings.FileError(ex))
            {
                settings = new Settings();
                info.Text = "No se pudieron leer los ajustes. Se usan los valores iniciales.";
            }
            Text = "Viciont Tems";
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.5f);
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(620, 500);
            MinimumSize = new Size(594, 355);
            var layout = new TableLayoutPanel {
                Dock = DockStyle.Fill, Padding = new Padding(13, 12, 13, 10),
                ColumnCount = 2, RowCount = 5
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            state.AutoSize = true;
            state.Anchor = AnchorStyles.Left;
            state.Font = new Font(Font, FontStyle.Bold);
            layout.Controls.Add(state, 0, 0);
            toggle.AutoSize = all.AutoSize = true;
            toggle.MinimumSize = all.MinimumSize = new Size(166, 33);
            toggle.Click += (s, e) => Toggle();
            layout.Controls.Add(toggle, 1, 0);
            var note = new Label {
                Text = "Los atajos marcados se bloquean en todo Windows, incluidos los juegos.",
                AutoSize = true, Margin = new Padding(3, 8, 3, 9)
            };
            layout.Controls.Add(note, 0, 1);
            layout.SetColumnSpan(note, 2);

            list.View = View.Details;
            list.CheckBoxes = list.FullRowSelect = true;
            list.MultiSelect = false;
            list.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            list.Dock = DockStyle.Fill;
            list.Columns.Add("Atajo", 211);
            list.Columns.Add("Función en Teams", 341);
            for (int i = 0; i < Shortcut.All.Length; i++)
            {
                Shortcut item = Shortcut.All[i];
                var row = new ListViewItem(new[] { item.Combination, item.Action });
                row.Checked = settings.Selected[i];
                list.Items.Add(row);
            }
            layout.Controls.Add(list, 0, 2);
            layout.SetColumnSpan(list, 2);
            all.Click += (s, e) => SelectAll(!Array.TrueForAll(settings.Selected, b => b));
            all.Anchor = AnchorStyles.Left;
            layout.Controls.Add(all, 0, 3);
            var hide = new Button { AutoSize = true, MinimumSize = new Size(166, 33), Text = "Minimizar a la bandeja" };
            hide.Click += (s, e) => WindowState = FormWindowState.Minimized;
            layout.Controls.Add(hide, 1, 3);
            info.AutoSize = true;
            info.Margin = new Padding(3, 6, 3, 2);
            if (info.Text.Length == 0) info.Text = Hint;
            layout.Controls.Add(info, 0, 4);
            layout.SetColumnSpan(info, 2);
            Controls.Add(layout);

            menu.Items.Add("Abrir Viciont Tems", null, (s, e) => RestoreWindow());
            trayToggle.Click += (s, e) => Toggle();
            menu.Items.Add(trayToggle);
            menu.Items.Add("Salir", null, (s, e) => Close());
            tray.Icon = SystemIcons.Application;
            tray.ContextMenuStrip = menu;
            tray.DoubleClick += (s, e) => RestoreWindow();
            Shown += (s, e) => {
                list.ItemChecked += Checked;
                Apply(false);
                tray.Visible = true;
                FitColumns();
            };
            list.SizeChanged += (s, e) => FitColumns();
            Resize += (s, e) => {
                if (WindowState == FormWindowState.Minimized && tray.Visible) Hide();
                else if (WindowState != FormWindowState.Minimized) previous = WindowState;
            };
        }

        void FitColumns()
        {
            if (!list.IsHandleCreated || list.ClientSize.Width <= 0) return;
            int left = TextRenderer.MeasureText("Ctrl + Shift + Espacio", list.Font).Width +
                       3 * SystemInformation.SmallIconSize.Width;
            list.Columns[0].Width = left;
            list.Columns[1].Width = Math.Max(300, list.ClientSize.Width - left - 2);
        }

        void RestoreWindow()
        {
            Show();
            WindowState = previous;
            Activate();
        }

        void Checked(object sender, ItemCheckedEventArgs e)
        {
            if (updating || e.Item.Index < 0) return;
            settings.Selected[e.Item.Index] = e.Item.Checked;
            Apply(true);
        }

        void SelectAll(bool value)
        {
            updating = true;
            list.BeginUpdate();
            try
            {
                for (int i = 0; i < settings.Selected.Length; i++)
                    list.Items[i].Checked = settings.Selected[i] = value;
            }
            finally { list.EndUpdate(); updating = false; }
            Apply(true);
        }

        void Toggle()
        {
            if (!Array.Exists(settings.Selected, b => b))
            {
                settings.Enabled = true;
                SelectAll(true);
                return;
            }
            settings.Enabled = failed || !settings.Enabled;
            Apply(true);
        }

        void Apply(bool save)
        {
            int count = Array.FindAll(settings.Selected, b => b).Length;
            bool enabled = settings.Enabled && count > 0;
            string status = count == 0 ? "Sin atajos marcados" :
                (enabled ? "Protección activa" : "Protección en pausa") + " · " + count + " de " + Shortcut.All.Length;
            string action = count == 0 ? "Bloquear todos" :
                enabled ? "Pausar protección" : "Activar protección";
            failed = false;
            try { hook.Apply(enabled, settings.Selected); }
            catch (Win32Exception ex)
            {
                failed = true;
                status = "Sin protección · Error de Windows " + ex.NativeErrorCode;
                action = "Reintentar";
            }
            state.Text = status;
            state.ForeColor = failed ? Color.Firebrick : SystemColors.ControlText;
            toggle.Text = trayToggle.Text = action;
            all.Text = count == Shortcut.All.Length ? "Desmarcar todos" : "Marcar todos";
            tray.Text = "Viciont Tems · " + status;
            if (save) Save();
        }

        // Serializar las escrituras fuera del hilo del hook y conservar el orden.
        async void Save()
        {
            string content = settings.Serialize();
            Task<bool> current = pending.ContinueWith(previousSave => {
                try { Settings.Write(path, content); return true; }
                catch (Exception ex) when (Settings.FileError(ex)) { return false; }
            }, TaskScheduler.Default);
            pending = current;
            bool saved = await current;
            if (!closed && current == pending)
                info.Text = saved ? Hint : "No se pudieron guardar los ajustes en la carpeta de usuario.";
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            closed = true;
            hook.Dispose();
            tray.Visible = false;
            tray.Dispose();
            menu.Dispose();
            pending.GetAwaiter().GetResult();
            base.OnFormClosed(e);
        }
    }
}
