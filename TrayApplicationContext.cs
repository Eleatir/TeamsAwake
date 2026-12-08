using System;
using System.Drawing;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TeamsAwake;

internal sealed class TrayApplicationContext : ApplicationContext
{
    private readonly NotifyIcon _trayIcon;
    private readonly KeepAwakeEngine _engine;
    private readonly FileLogger _logger;

    private readonly ToolStripMenuItem _toggleItem;
    private readonly ToolStripMenuItem _statusItem;
    private readonly ToolStripMenuItem _mouseItem;
    private readonly ToolStripMenuItem _logItem;
    private readonly ContextMenuStrip _menu;

    private Icon? _iconOn;
    private Icon? _iconOff;

    public TrayApplicationContext()
    {
        _logger = new FileLogger();
        _engine = new KeepAwakeEngine(Log);

        _iconOn = BuildIcon(Color.LimeGreen);
        _iconOff = BuildIcon(Color.Gray);

        _statusItem = new ToolStripMenuItem("État : arrêté") { Enabled = false };
        _toggleItem = new ToolStripMenuItem("Démarrer", null, OnToggle);

        _mouseItem = new ToolStripMenuItem("Micro-déplacement souris", null, OnToggleMouse)
        {
            Checked = true,
            CheckOnClick = false,
        };

        _logItem = new ToolStripMenuItem("Activer le journal (log)", null, OnToggleLog)
        {
            Checked = false,
        };

        var menu = _menu = new ContextMenuStrip();
        menu.Items.Add(_statusItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(_toggleItem);
        menu.Items.Add(_mouseItem);
        menu.Items.Add(_logItem);
        menu.Items.Add(new ToolStripMenuItem("Ouvrir les logs", null, OnOpenLogs));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Quitter", null, OnQuit));

        _trayIcon = new NotifyIcon
        {
            Icon = _iconOff,
            Text = "TeamsAwake — arrêté",
            Visible = true,
            ContextMenuStrip = menu,
        };
        // Double-clic = démarrer/arrêter.
        _trayIcon.DoubleClick += OnToggle;

        UpdateUi();
    }

    private void OnToggle(object? sender, EventArgs e)
    {
        if (_engine.IsRunning)
            _engine.Stop();
        else
            _engine.Start();

        UpdateUi();
    }

    private void OnToggleLog(object? sender, EventArgs e)
    {
        _logger.Enabled = !_logger.Enabled;
        _logItem.Checked = _logger.Enabled;
        if (_logger.Enabled)
            Log("Journal activé.");
    }

    private void OnToggleMouse(object? sender, EventArgs e)
    {
        _engine.MouseEnabled = !_engine.MouseEnabled;
        _mouseItem.Checked = _engine.MouseEnabled;
        Log(_engine.MouseEnabled
            ? "Option : micro-déplacement souris activé (+ F15)."
            : "Option : micro-déplacement souris désactivé (F15 seul).");
    }

    private void UpdateUi()
    {
        bool on = _engine.IsRunning;
        _statusItem.Text = on ? "État : EN COURS ✓" : "État : arrêté";
        _toggleItem.Text = on ? "Arrêter" : "Démarrer";
        _trayIcon.Icon = on ? _iconOn : _iconOff;
        _trayIcon.Text = on ? "TeamsAwake — en cours" : "TeamsAwake — arrêté";
    }

    private void OnOpenLogs(object? sender, EventArgs e)
    {
        if (!File.Exists(_logger.LogPath))
        {
            MessageBox.Show("Aucun log : le journal est désactivé par défaut.\n" +
                "Active-le avec « Activer le journal (log) » dans le menu.",
                "TeamsAwake", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = _logger.LogPath,
                UseShellExecute = true,
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Impossible d'ouvrir le fichier de log :\n{_logger.LogPath}\n\n{ex.Message}",
                "TeamsAwake", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OnQuit(object? sender, EventArgs e)
    {
        _engine.Stop();
        _engine.Dispose();
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        _menu.Dispose();
        _iconOn?.Dispose();
        _iconOff?.Dispose();
        Log("Application fermée.");
        ExitThread();
    }

    private void Log(string message)
    {
        _logger.Write(message);
    }

    // Génère une icône ronde colorée (pas besoin de fichier .ico externe).
    private static Icon BuildIcon(Color color)
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using var brush = new SolidBrush(color);
            g.FillEllipse(brush, 3, 3, 26, 26);
            using var pen = new Pen(Color.White, 2);
            g.DrawEllipse(pen, 3, 3, 26, 26);
        }
        IntPtr hIcon = bmp.GetHicon();
        try
        {
            // Clone pour détacher du handle natif, puis on le libère.
            using var tmp = Icon.FromHandle(hIcon);
            return (Icon)tmp.Clone();
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);
}
