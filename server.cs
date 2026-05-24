using System;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Drawing;
using System.Threading;
using System.Diagnostics;
using Microsoft.Win32;

class Program {
    private static HttpListener listener;
    private static NotifyIcon notifyIcon;
    private static Thread serverThread;
    private static int port = 8000;
    private static SplashForm activeSplash;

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

        // Initialize and start listener on main thread to catch port-in-use early
        listener = new HttpListener();
        try {
            listener.Prefixes.Add("http://*:" + port + "/");
            listener.Start();
        } catch (Exception ex) {
            HttpListenerException hle = ex as HttpListenerException;
            bool portInUse = false;
            if (hle != null) {
                int code = hle.ErrorCode;
                if (code == 183 || code == 32 || code == 10048 || hle.Message.IndexOf("already in use", StringComparison.OrdinalIgnoreCase) >= 0) {
                    portInUse = true;
                }
            }

            if (portInUse) {
                MessageBox.Show(
                    "Could not start the server because port " + port + " is already in use.\n\n" +
                    "This usually means another copy of this server is already running, or another application is using that port.",
                    "Port Already in Use",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
            } else {
                MessageBox.Show(
                    "Error starting listener: " + ex.Message + 
                    "\n\nNote: Binding to '*' requires Admin privileges.",
                    "Server Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
            return;
        }

        // Start HTTP server request loop on a background thread
        serverThread = new Thread(RunServerLoop);
        serverThread.IsBackground = true;
        serverThread.Start();

        // Create System Tray Icon
        notifyIcon = new NotifyIcon();
        notifyIcon.Text = "Local Web Server (Port " + port + ")";
        
        try {
            string icoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app.ico");
            if (File.Exists(icoPath)) {
                notifyIcon.Icon = new Icon(icoPath);
            } else {
                notifyIcon.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
        } catch {
            notifyIcon.Icon = SystemIcons.Application;
        }

        // Context Menu
        ContextMenu contextMenu = new ContextMenu();
        contextMenu.MenuItems.Add("Open Localhost", (s, e) => {
            try {
                Process.Start("http://localhost:" + port + "/");
            } catch (Exception ex) {
                MessageBox.Show("Error opening browser: " + ex.Message);
            }
        });

        MenuItem startupMenuItem = new MenuItem("Run at Startup");
        startupMenuItem.Checked = IsStartupEnabled();
        startupMenuItem.Click += (s, e) => {
            bool newState = !startupMenuItem.Checked;
            SetStartup(newState);
            startupMenuItem.Checked = IsStartupEnabled();
            if (activeSplash != null && !activeSplash.IsDisposed) {
                activeSplash.RefreshStartupCheck();
            }
        };
        contextMenu.MenuItems.Add(startupMenuItem);

        contextMenu.MenuItems.Add("-");
        contextMenu.MenuItems.Add("Exit", (s, e) => ExitApplication());

        // Keep the tray menu checkbox in sync with registry changes from SplashForm
        contextMenu.Popup += (s, e) => {
            startupMenuItem.Checked = IsStartupEnabled();
        };

        notifyIcon.ContextMenu = contextMenu;
        notifyIcon.Visible = true;

        notifyIcon.Click += (s, e) => {
            MouseEventArgs me = e as MouseEventArgs;
            if (me == null || me.Button == MouseButtons.Left) {
                ShowSplash();
            }
        };

        if (!silent) {
            ShowSplash();
        }

        Application.Run();
    }

    static void RunServerLoop() {
        Dictionary<string, string> mimeTypes = 
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
                { ".html", "text/html; charset=utf-8" },
                { ".css",  "text/css; charset=utf-8" },
                { ".js",   "application/javascript; charset=utf-8" },
                { ".json", "application/json; charset=utf-8" },
                { ".png",  "image/png" },
                { ".jpg",  "image/jpeg" },
                { ".jpeg", "image/jpeg" },
                { ".gif",  "image/gif" },
                { ".svg",  "image/svg+xml" }
            };

        string baseDir = AppDomain.CurrentDomain.BaseDirectory;

        try {
            while (listener.IsListening) {
                HttpListenerContext context = listener.GetContext();
                HttpListenerRequest request = context.Request;
                HttpListenerResponse response = context.Response;

                string hostName = request.Url.Host;
                string currentBaseDir = baseDir;

                Match match = Regex.Match(hostName, @"^([^.]+)\.localhost$");
                if (match.Success) {
                    string subdomain = match.Groups[1].Value;
                    if (subdomain != "www") {
                        currentBaseDir = Path.Combine(baseDir, subdomain);
                    }
                }

                string urlPath = request.Url.LocalPath.TrimStart('/');
                if (string.IsNullOrEmpty(urlPath)) {
                    urlPath = "index.html";
                }

                string filePath = Path.Combine(currentBaseDir, urlPath);

                if (File.Exists(filePath)) {
                    string ext = Path.GetExtension(filePath);
                    string contentType = "application/octet-stream";
                    if (mimeTypes.ContainsKey(ext)) {
                        contentType = mimeTypes[ext];
                    }
                    response.ContentType = contentType;

                    try {
                        byte[] bytes = File.ReadAllBytes(filePath);
                        response.ContentLength64 = bytes.Length;
                        response.OutputStream.Write(bytes, 0, bytes.Length);
                    } catch (Exception ex) {
                        response.StatusCode = 500;
                        byte[] bytes = Encoding.UTF8.GetBytes(
                            "500 Internal Error: " + ex.Message
                        );
                        response.ContentType = "text/plain; charset=utf-8";
                        response.ContentLength64 = bytes.Length;
                        response.OutputStream.Write(bytes, 0, bytes.Length);
                    }
                } else {
                    response.StatusCode = 404;
                    byte[] bytes = Encoding.UTF8.GetBytes("404 Not Found");
                    response.ContentType = "text/plain; charset=utf-8";
                    response.ContentLength64 = bytes.Length;
                    response.OutputStream.Write(bytes, 0, bytes.Length);
                }
                response.Close();
            }
        } catch {
            // Ignore exceptions on shutdown
        }
    }

    public static bool IsStartupEnabled() {
        try {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Run", false)) {
                if (key != null) {
                    object val = key.GetValue("LocalWebServer");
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
                        key.SetValue("LocalWebServer", "\"" + Application.ExecutablePath + "\" --silent");
                    } else {
                        key.DeleteValue("LocalWebServer", false);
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

    private static void ShowSplash() {
        if (activeSplash == null || activeSplash.IsDisposed) {
            activeSplash = new SplashForm(port);
            activeSplash.Show();
        } else {
            if (activeSplash.WindowState == FormWindowState.Minimized) {
                activeSplash.WindowState = FormWindowState.Normal;
            }
            activeSplash.Activate();
        }
    }

    public static void ExitApplication() {
        if (listener != null && listener.IsListening) {
            listener.Stop();
        }
        if (notifyIcon != null) {
            notifyIcon.Visible = false;
            notifyIcon.Dispose();
        }
        Application.Exit();
    }
}

class SplashForm : Form {
    private CheckBox chkStartup;
    private bool isUpdating = false;

    public SplashForm(int port) {
        this.Text = "Local Web Server";
        this.Size = new Size(440, 290);
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.StartPosition = FormStartPosition.CenterScreen;
        this.BackColor = Color.FromArgb(22, 22, 22);

        try {
            string icoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app.ico");
            if (File.Exists(icoPath)) {
                this.Icon = new Icon(icoPath);
            } else {
                this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
        } catch {
            this.Icon = SystemIcons.Application;
        }

        LinkLabel descLabel = new LinkLabel();
        descLabel.Text = "Your local web server is now running on http://localhost:" + port + "\n\n" +
                         "You can manage the server, open localhost, or exit anytime from the system tray icon (notification bar) in the bottom-right corner of your screen.";
        descLabel.Font = new Font("Segoe UI", 10);
        descLabel.ForeColor = Color.FromArgb(232, 228, 216);
        descLabel.LinkColor = Color.FromArgb(0, 112, 243);
        descLabel.ActiveLinkColor = Color.FromArgb(0, 81, 162);
        descLabel.VisitedLinkColor = Color.FromArgb(0, 112, 243);
        descLabel.Location = new Point(25, 25);
        descLabel.Size = new Size(370, 120);

        string url = "http://localhost:" + port + "/";
        int linkStart = descLabel.Text.IndexOf("http://");
        int linkLength = ("http://localhost:" + port).Length;
        if (linkStart >= 0) {
            descLabel.Links.Add(linkStart, linkLength, url);
        }
        descLabel.LinkClicked += (s, e) => {
            try {
                Process.Start(e.Link.LinkData.ToString());
            } catch (Exception ex) {
                MessageBox.Show("Error opening browser: " + ex.Message);
            }
        };

        chkStartup = new CheckBox();
        chkStartup.Text = "Run at Startup";
        chkStartup.Font = new Font("Segoe UI", 10);
        chkStartup.ForeColor = Color.FromArgb(232, 228, 216);
        chkStartup.Location = new Point(25, 155);
        chkStartup.Size = new Size(200, 25);
        chkStartup.Checked = Program.IsStartupEnabled();
        chkStartup.CheckedChanged += (s, e) => {
            if (!isUpdating) {
                Program.SetStartup(chkStartup.Checked);
            }
        };

        Button btnShutdown = new Button();
        btnShutdown.Text = "Shutdown";
        btnShutdown.Font = new Font("Segoe UI", 10, FontStyle.Bold);
        btnShutdown.BackColor = Color.FromArgb(120, 40, 40);
        btnShutdown.ForeColor = Color.White;
        btnShutdown.FlatStyle = FlatStyle.Flat;
        btnShutdown.FlatAppearance.BorderSize = 0;
        btnShutdown.Location = new Point(25, 195);
        btnShutdown.Size = new Size(100, 35);
        btnShutdown.Cursor = Cursors.Hand;
        btnShutdown.Click += (s, e) => {
            Program.ExitApplication();
        };

        Button btnClose = new Button();
        btnClose.Text = "Got it!";
        btnClose.Font = new Font("Segoe UI", 10, FontStyle.Bold);
        btnClose.BackColor = Color.FromArgb(232, 228, 216);
        btnClose.ForeColor = Color.FromArgb(22, 22, 22);
        btnClose.FlatStyle = FlatStyle.Flat;
        btnClose.FlatAppearance.BorderSize = 0;
        btnClose.Location = new Point(295, 195);
        btnClose.Size = new Size(100, 35);
        btnClose.Cursor = Cursors.Hand;
        btnClose.Click += (s, e) => this.Close();

        this.Controls.Add(descLabel);
        this.Controls.Add(chkStartup);
        this.Controls.Add(btnShutdown);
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
