// Core
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32;

namespace Chepio.Monitor
{
    internal static class Startup
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string Preferences = @"Software\Chepio\Monitor";
        private const string ProductEntry = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\ChepioMonitor";
        private const string FolderName = "Chepio Monitor";
        private const string RunValue = "Chepio Monitor";
        private const string TaskPrefix = "Dashboard-";
        private static string Executable { get { return Assembly.GetExecutingAssembly().Location; } }
        private static string DirectoryPath { get { return Path.GetDirectoryName(Executable); } }
        private static string ProgramDirectory { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), FolderName); } }
        private static string Command { get { return "\"" + Executable + "\" --startup"; } }
        private static string Sid { get { using (var user = WindowsIdentity.GetCurrent()) return user.User.Value; } }
        private static bool Same(string a, string b) { return String.Equals(a, b, StringComparison.OrdinalIgnoreCase); }
        internal static bool Protected { get { return Same(Executable, Path.Combine(ProgramDirectory, "ChepioMonitor.exe")); } }
        internal static bool Installed
        {
            get
            {
                string hive = Protected ? "HKEY_LOCAL_MACHINE" : "HKEY_CURRENT_USER";
                return Same(DirectoryPath, Registry.GetValue(hive + "\\" + ProductEntry, "InstallLocation", null) as string);
            }
        }

        private static dynamic Service()
        {
            dynamic service = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service", true));
            service.Connect();
            return service;
        }

        private static bool Missing(COMException ex)
        {
            return ex.ErrorCode == unchecked((int)0x80070002) || ex.ErrorCode == unchecked((int)0x80070003);
        }

        private static dynamic TaskFolder(dynamic service, bool create)
        {
            try { return service.GetFolder("\\" + FolderName); }
            catch (COMException ex)
            {
                if (!Missing(ex)) throw;
                return create ? service.GetFolder("\\").CreateFolder(FolderName) : null;
            }
            catch (FileNotFoundException) { return create ? service.GetFolder("\\").CreateFolder(FolderName) : null; }
            catch (DirectoryNotFoundException) { return create ? service.GetFolder("\\").CreateFolder(FolderName) : null; }
        }

        private static bool OwnedTask(dynamic task)
        {
            dynamic actions = task.Definition.Actions;
            return ((string)task.Name).StartsWith(TaskPrefix, StringComparison.Ordinal) && actions.Count == 1 &&
                actions[1].Type == 0 && Same((string)actions[1].Path, Path.Combine(ProgramDirectory, "ChepioMonitor.exe"));
        }

        private static bool Registered()
        {
            if (!Protected) return Same(Registry.GetValue("HKEY_CURRENT_USER\\" + RunKey, RunValue, null) as string, Command);
            dynamic folder = TaskFolder(Service(), false);
            if (folder == null) return false;
            foreach (dynamic task in folder.GetTasks(0))
                if (Same((string)task.Name, TaskPrefix + Sid) && OwnedTask(task)) return task.Enabled;
            return false;
        }

        internal static bool Enabled
        {
            get
            {
                try { return Registered(); }
                catch (UnauthorizedAccessException) { return Remembered(false); }
            }
        }

        private static bool Remembered(bool fallback)
        {
            object saved = Registry.GetValue("HKEY_CURRENT_USER\\" + Preferences, "StartAtLogon", null);
            return saved == null ? fallback : Convert.ToInt32(saved) != 0;
        }

        private static void Schedule(bool enable, bool allUsers)
        {
            if (!Program.IsElevated() || !Protected || !Installed) throw new UnauthorizedAccessException("Требуется установка в Program Files с правами администратора.");
            // The high-integrity action and all loadable files come from the fixed installer-owned directory.
            if ((File.GetAttributes(ProgramDirectory) & FileAttributes.ReparsePoint) != 0) throw new IOException("Недопустимый путь установки.");
            foreach (string file in Directory.GetFiles(ProgramDirectory))
                if ((File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0) throw new IOException("Недопустимая ссылка в папке приложения.");
            dynamic service = Service();
            dynamic folder = TaskFolder(service, enable);
            if (folder == null) return;
            string taskName = TaskPrefix + Sid;
            if (enable)
            {
                dynamic definition = service.NewTask(0);
                definition.RegistrationInfo.Author = "Chepio.tech";
                definition.RegistrationInfo.Description = "Открывает панель Chepio Monitor при входе пользователя в Windows.";
                definition.Principal.UserId = Sid;
                definition.Principal.LogonType = 3; // Interactive token, no stored password.
                definition.Principal.RunLevel = 1;
                definition.Settings.DisallowStartIfOnBatteries = false;
                definition.Settings.StopIfGoingOnBatteries = false;
                definition.Settings.ExecutionTimeLimit = "PT0S";
                definition.Settings.MultipleInstances = 2;
                definition.Settings.StartWhenAvailable = true;
                dynamic trigger = definition.Triggers.Create(9); // TASK_TRIGGER_LOGON
                trigger.UserId = Sid;
                dynamic action = definition.Actions.Create(0);
                action.Path = Path.Combine(ProgramDirectory, "ChepioMonitor.exe");
                action.WorkingDirectory = ProgramDirectory;
                action.Arguments = "--startup";
                string permissions = "O:BAG:BAD:P(A;;FA;;;SY)(A;;FA;;;BA)(A;;GRGX;;;" + Sid + ")";
                folder.RegisterTaskDefinition(taskName, definition, 6, Sid, null, 3, permissions);
                return;
            }
            var names = new System.Collections.Generic.List<string>();
            foreach (dynamic task in folder.GetTasks(0))
                if ((allUsers || Same((string)task.Name, taskName)) && OwnedTask(task)) names.Add((string)task.Name);
            foreach (string name in names) folder.DeleteTask(name, 0);
            if (allUsers && folder.GetTasks(1).Count == 0 && folder.GetFolders(0).Count == 0)
                service.GetFolder("\\").DeleteFolder(FolderName, 0);
        }

        internal static void Configure(string operation)
        {
            if (!Installed) throw new InvalidOperationException("Сначала установите Chepio Monitor.");
            bool uninstall = operation == "--startup-uninstall";
            bool enable = operation == "--startup-enable" || (operation == "--startup-install" && Remembered(true));
            if (Protected) Schedule(enable, uninstall);
            else using (var key = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (enable) key.SetValue(RunValue, Command);
                else if (Same(key.GetValue(RunValue) as string, Command)) key.DeleteValue(RunValue, false);
            }
            if (!uninstall) Registry.SetValue("HKEY_CURRENT_USER\\" + Preferences, "StartAtLogon", enable ? 1 : 0, RegistryValueKind.DWord);
        }

        internal static void Toggle()
        {
            string operation = Enabled ? "--startup-disable" : "--startup-enable";
            if (!Protected || Program.IsElevated()) { Configure(operation); return; }
            try
            {
                using (var helper = Process.Start(new ProcessStartInfo(Executable, operation) { UseShellExecute = true, Verb = "runas" }))
                { helper.WaitForExit(); if (helper.ExitCode != 0) throw new IOException("Windows не удалось изменить автозапуск."); }
            }
            catch (Win32Exception ex) { if (ex.NativeErrorCode != 1223) throw; }
        }
    }
}
