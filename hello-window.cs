using System;
using System.Windows.Forms;
using System.Drawing;

class Program {
    [STAThread]
    static void Main() {
        Form form = new Form();
        form.Text = "Hello Window";
        form.Size = new Size(300, 200);
        form.StartPosition = FormStartPosition.CenterScreen;
        try {
            form.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        } catch {
            form.Icon = SystemIcons.Application;
        }

        Label label = new Label();
        label.Text = "Hello World!";
        label.Font = new Font("Segoe UI", 16);
        label.AutoSize = true;
        label.Location = new Point(50, 50);

        form.Controls.Add(label);
        Application.Run(form);
    }
}
