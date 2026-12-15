using System;
using System.IO;
using System.Security;
using Microsoft.Win32;
using System.Windows.Forms;

namespace CapsSwitch
{
    internal sealed class AppSettings
    {
        private const string AppKeyPath = @"Software\CapsSwitch";
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValueName = "CapsSwitch";

        public bool Enabled { get; set; }

        public SwitchMethod Method { get; set; }

        public bool IsFirstRun { get; private set; }

        public AppSettings()
        {
            Enabled = true;
            Method = SwitchMethod.WinSpace;
        }

        public static AppSettings Load()
        {
            AppSettings settings = new AppSettings();

            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(AppKeyPath))
            {
                if (key == null)
                {
                    settings.IsFirstRun = true;
                    return settings;
                }

                object enabled = key.GetValue("Enabled");
                if (enabled is int)
                {
                    settings.Enabled = (int)enabled != 0;
                }

                string method = key.GetValue("Method") as string;
                if (string.Equals(method, "Direct", StringComparison.OrdinalIgnoreCase))
                {
                    settings.Method = SwitchMethod.Direct;
                }
                else if (string.Equals(method, "WinSpace", StringComparison.OrdinalIgnoreCase))
                {
                    settings.Method = SwitchMethod.WinSpace;
                }
            }

            return settings;
        }

        public void Save()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(AppKeyPath))
                {
                    if (key == null)
                    {
                        return;
                    }

                    key.SetValue("Enabled", Enabled ? 1 : 0, RegistryValueKind.DWord);
                    key.SetValue(
                        "Method",
                        Method == SwitchMethod.Direct ? "Direct" : "WinSpace",
                        RegistryValueKind.String);
                }
            }
            catch (UnauthorizedAccessException)
            {
                // Запись в реестр может быть запрещена политикой. Программа при этом
                // должна продолжать работать, просто настройки не сохранятся.
            }
            catch (SecurityException)
            {
            }
            catch (IOException)
            {
            }
        }

        public static bool IsAutostartEnabled()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath))
            {
                if (key == null)
                {
                    return false;
                }

                string value = key.GetValue(RunValueName) as string;
                return !string.IsNullOrEmpty(value);
            }
        }

        public static void SetAutostart(bool enabled)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath))
            {
                if (key == null)
                {
                    return;
                }

                if (enabled)
                {
                    key.SetValue(
                        RunValueName,
                        "\"" + Application.ExecutablePath + "\"",
                        RegistryValueKind.String);
                }
                else
                {
                    key.DeleteValue(RunValueName, false);
                }
            }
        }
    }
}
