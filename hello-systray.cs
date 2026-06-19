using System;
using System.Windows.Forms;
using System.Drawing;
using Microsoft.Win32;

class Program {
    private static NotifyIcon notifyIcon;
    private static HelloForm activeForm;

    [STAThread]
    static void Main(string[] args) {
        bool silent = false;
        if (args != null) {
            foreach (string arg in args) {
                if (arg.Equals("--silent", StringComparison.OrdinalIgnoreCase)) {
                    silent = true;
                    break;
                }
            }
        }

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        notifyIcon = new NotifyIcon();
        try {
            notifyIcon.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        } catch {
            notifyIcon.Icon = SystemIcons.Application;
        }
        notifyIcon.Text = "Hello Systray";

        ContextMenu contextMenu = new ContextMenu();
        contextMenu.MenuItems.Add("Show Hello Window", (s, e) => ShowWindow());

        MenuItem startupMenuItem = new MenuItem("Run at Startup");
        startupMenuItem.Checked = IsStartupEnabled();
        startupMenuItem.Click += (s, e) => {
            bool newState = !startupMenuItem.Checked;
            SetStartup(newState);
            startupMenuItem.Checked = IsStartupEnabled();
            if (activeForm != null && !activeForm.IsDisposed) {
                activeForm.RefreshStartupCheck();
            }
        };
        contextMenu.MenuItems.Add(startupMenuItem);

        contextMenu.MenuItems.Add("-");
        contextMenu.MenuItems.Add("Exit", (s, e) => ExitApplication());

        contextMenu.Popup += (s, e) => {
            startupMenuItem.Checked = IsStartupEnabled();
        };

        notifyIcon.ContextMenu = contextMenu;
        notifyIcon.Visible = true;

        notifyIcon.Click += (s, e) => {
            MouseEventArgs me = e as MouseEventArgs;
            if (me == null || me.Button == MouseButtons.Left) {
                ShowWindow();
            }
        };

        if (!silent) {
            ShowWindow();
        }

        Application.Run();
    }

    private static void ShowWindow() {
        if (activeForm == null || activeForm.IsDisposed) {
            activeForm = new HelloForm();
            activeForm.Show();
        } else {
            if (activeForm.WindowState == FormWindowState.Minimized) {
                activeForm.WindowState = FormWindowState.Normal;
            }
            activeForm.Activate();
        }
    }

    public static bool IsStartupEnabled() {
        try {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Run", false)) {
                if (key != null) {
                    object val = key.GetValue("HelloSystray");
                    if (val != null) {
                        string valStr = val.ToString();
                        return valStr.IndexOf(Application.ExecutablePath, StringComparison.OrdinalIgnoreCase) >= 0 &&
                               valStr.IndexOf("--silent", StringComparison.OrdinalIgnoreCase) >= 0;
                    }
                }
            }
        } catch { }
        return false;
    }

    public static void SetStartup(bool enable) {
        try {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Run", true)) {
                if (key != null) {
                    if (enable) {
                        key.SetValue("HelloSystray", "\"" + Application.ExecutablePath + "\" --silent");
                    } else {
                        key.DeleteValue("HelloSystray", false);
                    }
                }
            }
        } catch (Exception ex) {
            MessageBox.Show(
                "Error setting startup option: " + ex.Message,
                "Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error
            );
        }
    }

    public static void ExitApplication() {
        if (notifyIcon != null) {
            notifyIcon.Visible = false;
            notifyIcon.Dispose();
        }
        Application.Exit();
    }
}

class HelloForm : Form {
    private CheckBox chkStartup;
    private bool isUpdating = false;

    public HelloForm() {
        this.Text = "Hello World";
        this.Size = new Size(320, 200);
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.StartPosition = FormStartPosition.CenterScreen;
        this.BackColor = Color.FromArgb(22, 22, 22);

        try {
            this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        } catch {
            this.Icon = SystemIcons.Application;
        }

        Label label = new Label();
        label.Text = "Hello World!";
        label.Font = new Font("Segoe UI", 20, FontStyle.Bold);
        label.ForeColor = Color.FromArgb(232, 228, 216);
        label.AutoSize = true;
        label.Location = new Point(25, 25);

        chkStartup = new CheckBox();
        chkStartup.Text = "Run at Startup";
        chkStartup.Font = new Font("Segoe UI", 10);
        chkStartup.ForeColor = Color.FromArgb(232, 228, 216);
        chkStartup.Location = new Point(25, 80);
        chkStartup.Size = new Size(200, 25);
        chkStartup.Checked = Program.IsStartupEnabled();
        chkStartup.CheckedChanged += (s, e) => {
            if (!isUpdating) {
                Program.SetStartup(chkStartup.Checked);
            }
        };

        Button btnClose = new Button();
        btnClose.Text = "Ok";
        btnClose.Font = new Font("Segoe UI", 10, FontStyle.Bold);
        btnClose.BackColor = Color.FromArgb(232, 228, 216);
        btnClose.ForeColor = Color.FromArgb(22, 22, 22);
        btnClose.FlatStyle = FlatStyle.Flat;
        btnClose.FlatAppearance.BorderSize = 0;
        btnClose.Location = new Point(195, 115);
        btnClose.Size = new Size(100, 35);
        btnClose.Cursor = Cursors.Hand;
        btnClose.Click += (s, e) => this.Close();

        this.Controls.Add(label);
        this.Controls.Add(chkStartup);
        this.Controls.Add(btnClose);

        this.AcceptButton = btnClose;
    }

    public void RefreshStartupCheck() {
        if (chkStartup != null) {
            isUpdating = true;
            chkStartup.Checked = Program.IsStartupEnabled();
            isUpdating = false;
        }
    }

    protected override void OnActivated(EventArgs e) {
        base.OnActivated(e);
        RefreshStartupCheck();
    }
}
