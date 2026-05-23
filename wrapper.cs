using System;
using System.IO;
using System.Diagnostics;
using System.Reflection;
using System.Windows.Forms;

class Program {
    static void Main() {
        try {
            string exePath = Assembly.GetExecutingAssembly().Location;
            string exeDir = Path.GetDirectoryName(exePath);
            string batPath = Path.Combine(exeDir, "serve.bat");

            if (!File.Exists(batPath)) {
                MessageBox.Show(
                    "Could not find serve.bat in " + exeDir,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
                return;
            }

            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = "cmd.exe";
            psi.Arguments = "/c \"" + batPath + "\"";
            psi.WorkingDirectory = exeDir;
            psi.UseShellExecute = false;
            Process.Start(psi);
        } catch (Exception ex) {
            MessageBox.Show(
                "Error launching server: " + ex.Message,
                "Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error
            );
        }
    }
}
