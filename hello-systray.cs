using System;
using System.Windows.Forms;
using System.Drawing;

class Program {
    [STAThread]
    static void Main() {
        NotifyIcon notifyIcon = new NotifyIcon();
        notifyIcon.Icon = SystemIcons.Application;
        notifyIcon.Text = "Hello Systray";

        ContextMenu contextMenu = new ContextMenu();
        contextMenu.MenuItems.Add("Print Hello World", (s, e) => {
            Console.WriteLine("Hello World!");
        });
        contextMenu.MenuItems.Add("Exit", (s, e) => {
            notifyIcon.Visible = false;
            Application.Exit();
        });

        notifyIcon.ContextMenu = contextMenu;
        notifyIcon.Visible = true;

        Console.WriteLine("Systray application started. Right-click the tray icon to interact.");
        Application.Run();
    }
}
