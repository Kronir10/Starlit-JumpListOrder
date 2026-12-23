// Starlit Jump List Order - finding the apps that have jump lists.
// Gathers application IDs from every place Windows writes them down, then Core.Scan() asks Windows
// which of them have pinned items.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace StarlitJump
{
    public static class Finder
    {
        public static void FindAll()
        {
            Core.ClearCandidates();

            // File Explorer first, under its plain name
            Core.AddCandidate("File Explorer", "Microsoft.Windows.Explorer", @"shell:AppsFolder\Microsoft.Windows.Explorer");

            // apps added by hand with "Add app" on an earlier run
            Core.AddSavedCandidates();

            AddAppsFolder();
            AddShortcuts();
            AddRunningPrograms();

            try
            {
                int extra = Core.AddRegistryCandidates();
                Core.Log("registry: " + extra + " more app(s) with a jump list");
            }
            catch (Exception ex) { Core.Log("ERROR in registry: " + ex.Message); }
        }

        // every app Windows lists in its Apps folder, with its application ID
        private static void AddAppsFolder()
        {
            try
            {
                Type type = Type.GetTypeFromProgID("Shell.Application");
                if (type == null) return;
                dynamic shell = Activator.CreateInstance(type);
                dynamic folder = shell.NameSpace("shell:AppsFolder");
                if (folder == null) return;
                foreach (dynamic item in folder.Items())
                {
                    try
                    {
                        string id = Convert.ToString(item.Path);
                        string name = Convert.ToString(item.Name);
                        if (!string.IsNullOrEmpty(id)) Core.AddCandidate(name, id, @"shell:AppsFolder\" + id);
                    }
                    catch { }
                }
            }
            catch (Exception ex) { Core.Log("ERROR in Apps folder: " + ex.Message); }
        }

        // programs reached through shortcuts: taskbar pins, Start menu, desktop
        private static void AddShortcuts()
        {
            try
            {
                string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                string common = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
                string[] places = new string[]
                {
                    Path.Combine(roaming, @"Microsoft\Internet Explorer\Quick Launch\User Pinned"),
                    Path.Combine(roaming, @"Microsoft\Windows\Start Menu\Programs"),
                    Path.Combine(common, @"Microsoft\Windows\Start Menu\Programs"),
                    Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory)
                };
                for (int i = 0; i < places.Length; i++)
                {
                    List<string> links = new List<string>();
                    CollectShortcuts(places[i], links, 0);
                    for (int n = 0; n < links.Count; n++)
                        Core.AddShortcutCandidate(Path.GetFileNameWithoutExtension(links[n]), links[n]);
                }
            }
            catch (Exception ex) { Core.Log("ERROR in shortcuts: " + ex.Message); }
        }

        // every .lnk under a folder; a subfolder that can't be read is skipped, not fatal
        private static void CollectShortcuts(string folder, List<string> found, int depth)
        {
            if (string.IsNullOrEmpty(folder) || depth > 8) return;
            try
            {
                if (!Directory.Exists(folder)) return;
                found.AddRange(Directory.GetFiles(folder, "*.lnk"));
                string[] inner = Directory.GetDirectories(folder);
                for (int i = 0; i < inner.Length; i++) CollectShortcuts(inner[i], found, depth + 1);
            }
            catch { }
        }

        // programs that are running now and have a window
        private static void AddRunningPrograms()
        {
            try
            {
                Process[] processes = Process.GetProcesses();
                for (int i = 0; i < processes.Length; i++)
                {
                    try
                    {
                        if (processes[i].MainWindowHandle == IntPtr.Zero) continue;
                        string path = processes[i].MainModule.FileName;
                        if (string.IsNullOrEmpty(path)) continue;
                        string name = processes[i].ProcessName;
                        try
                        {
                            string described = processes[i].MainModule.FileVersionInfo.FileDescription;
                            if (!string.IsNullOrEmpty(described) && described.Trim().Length > 0) name = described.Trim();
                        }
                        catch { }
                        Core.AddExeCandidate(name, path);
                    }
                    catch { }
                }
            }
            catch (Exception ex) { Core.Log("ERROR in processes: " + ex.Message); }
        }
    }
}
