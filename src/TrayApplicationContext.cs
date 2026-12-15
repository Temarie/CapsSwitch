using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace CapsSwitch
{
    internal sealed class TrayApplicationContext : ApplicationContext
    {
        private readonly NotifyIcon _trayIcon;
        private readonly KeyboardHook _hook;
        private readonly AppSettings _settings;
        private readonly Icon _icon;
        private readonly ToolStripMenuItem _enabledItem;
        private readonly ToolStripMenuItem _winSpaceItem;
        private readonly ToolStripMenuItem _directItem;
        private readonly ToolStripMenuItem _autostartItem;

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        public TrayApplicationContext()
        {
            _settings = AppSettings.Load();

            _hook = new KeyboardHook();
            _hook.CapsLockPressed += OnCapsLockPressed;
            _hook.SuppressCapsLock = _settings.Enabled;

            _icon = CreateTrayIcon();

            ContextMenuStrip menu = new ContextMenuStrip();

            _enabledItem = new ToolStripMenuItem("Caps Lock переключает раскладку");
            _enabledItem.CheckOnClick = true;
            _enabledItem.Click += OnEnabledChanged;
            menu.Items.Add(_enabledItem);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem methodItem = new ToolStripMenuItem("Способ переключения");
            _winSpaceItem = new ToolStripMenuItem("Как Win+Space (рекомендуется)");
            _directItem = new ToolStripMenuItem("Напрямую, без всплывающего индикатора");
            _winSpaceItem.Click += OnWinSpaceSelected;
            _directItem.Click += OnDirectSelected;
            methodItem.DropDownItems.Add(_winSpaceItem);
            methodItem.DropDownItems.Add(_directItem);
            menu.Items.Add(methodItem);

            _autostartItem = new ToolStripMenuItem("Запускать при входе в Windows");
            _autostartItem.CheckOnClick = true;
            _autostartItem.Click += OnAutostartChanged;
            menu.Items.Add(_autostartItem);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem exitItem = new ToolStripMenuItem("Выход");
            exitItem.Click += OnExit;
            menu.Items.Add(exitItem);

            _trayIcon = new NotifyIcon();
            _trayIcon.Icon = _icon;
            _trayIcon.Text = "Caps Switch";
            _trayIcon.ContextMenuStrip = menu;
            _trayIcon.DoubleClick += OnTrayDoubleClick;
            _trayIcon.Visible = true;

            UpdateChecks();
            UpdateTooltip();

            if (_settings.IsFirstRun)
            {
                _trayIcon.ShowBalloonTip(
                    5000,
                    "Caps Switch запущен",
                    "Caps Lock теперь переключает раскладку. Настройки — в меню значка в трее.",
                    ToolTipIcon.Info);
                _settings.Save();
            }
            else if (AppSettings.IsAutostartEnabled())
            {
                // Если exe перенесли или переименовали, обновляем путь автозапуска.
                AppSettings.SetAutostart(true);
            }
        }

        private void OnCapsLockPressed(object sender, EventArgs e)
        {
            LayoutSwitcher.Switch(_settings.Method);
        }

        private void OnEnabledChanged(object sender, EventArgs e)
        {
            _settings.Enabled = _enabledItem.Checked;
            _hook.SuppressCapsLock = _settings.Enabled;
            _settings.Save();
            UpdateTooltip();
        }

        private void OnTrayDoubleClick(object sender, EventArgs e)
        {
            _enabledItem.Checked = !_enabledItem.Checked;
            _settings.Enabled = _enabledItem.Checked;
            _hook.SuppressCapsLock = _settings.Enabled;
            _settings.Save();
            UpdateTooltip();
        }

        private void OnWinSpaceSelected(object sender, EventArgs e)
        {
            _settings.Method = SwitchMethod.WinSpace;
            _settings.Save();
            UpdateChecks();
        }

        private void OnDirectSelected(object sender, EventArgs e)
        {
            _settings.Method = SwitchMethod.Direct;
            _settings.Save();
            UpdateChecks();
        }

        private void OnAutostartChanged(object sender, EventArgs e)
        {
            bool enable = _autostartItem.Checked;
            try
            {
                AppSettings.SetAutostart(enable);
            }
            catch (Exception ex)
            {
                _autostartItem.Checked = !enable;
                MessageBox.Show(
                    "Не удалось изменить автозапуск:\n\n" + ex.Message,
                    "Caps Switch",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void OnExit(object sender, EventArgs e)
        {
            _trayIcon.Visible = false;
            _hook.Dispose();
            _trayIcon.Dispose();
            _icon.Dispose();
            ExitThread();
        }

        private void UpdateChecks()
        {
            _enabledItem.Checked = _settings.Enabled;
            _winSpaceItem.Checked = _settings.Method == SwitchMethod.WinSpace;
            _directItem.Checked = _settings.Method == SwitchMethod.Direct;
            _autostartItem.Checked = AppSettings.IsAutostartEnabled();
        }

        private void UpdateTooltip()
        {
            _trayIcon.Text = _settings.Enabled
                ? "Caps Switch: включён"
                : "Caps Switch: выключен";
        }

        /// <summary>
        /// Рисует простой значок для трея: синий круг с двумя стрелками навстречу друг другу.
        /// </summary>
        private static Icon CreateTrayIcon()
        {
            using (Bitmap bitmap = new Bitmap(32, 32))
            {
                using (Graphics graphics = Graphics.FromImage(bitmap))
                {
                    graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    graphics.Clear(Color.Transparent);

                    using (SolidBrush background = new SolidBrush(Color.FromArgb(45, 95, 170)))
                    {
                        graphics.FillEllipse(background, 1, 1, 30, 30);
                    }

                    using (Pen pen = new Pen(Color.White, 2.6f))
                    {
                        pen.StartCap = LineCap.Round;
                        pen.EndCap = LineCap.Round;
                        pen.LineJoin = LineJoin.Round;

                        // Верхняя стрелка: вправо.
                        graphics.DrawLine(pen, 8, 10, 24, 10);
                        graphics.DrawLines(
                            pen,
                            new Point[]
                            {
                                new Point(19, 5),
                                new Point(24, 10),
                                new Point(19, 15)
                            });

                        // Нижняя стрелка: влево.
                        graphics.DrawLine(pen, 8, 22, 24, 22);
                        graphics.DrawLines(
                            pen,
                            new Point[]
                            {
                                new Point(13, 17),
                                new Point(8, 22),
                                new Point(13, 27)
                            });
                    }
                }

                IntPtr handle = bitmap.GetHicon();
                try
                {
                    using (Icon temp = Icon.FromHandle(handle))
                    {
                        return (Icon)temp.Clone();
                    }
                }
                finally
                {
                    DestroyIcon(handle);
                }
            }
        }
    }
}
