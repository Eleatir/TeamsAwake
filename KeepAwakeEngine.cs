using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace TeamsAwake;

/// <summary>
/// Moteur anti-veille / anti-absence.
/// - SetThreadExecutionState : empêche la veille système ET l'extinction de l'écran.
/// - Micro-déplacement de souris (1 px aller-retour) + touche neutre F15, envoyés au
///   niveau système. Le déplacement souris est le déclencheur le plus fiable pour
///   réinitialiser le minuteur d'inactivité que Teams utilise pour passer en "Absent".
/// </summary>
internal sealed class KeepAwakeEngine : IDisposable
{
    // ---- SetThreadExecutionState ----
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint SetThreadExecutionState(uint esFlags);

    [Flags]
    private enum ExecutionState : uint
    {
        ES_CONTINUOUS = 0x80000000,
        ES_SYSTEM_REQUIRED = 0x00000001,
        ES_DISPLAY_REQUIRED = 0x00000002,
    }

    // ---- SendInput (souris + clavier) ----
    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    private const uint INPUT_MOUSE = 0;
    private const uint INPUT_KEYBOARD = 1;

    private const uint MOUSEEVENTF_MOVE = 0x0001; // déplacement relatif
    private const ushort VK_F15 = 0x7E;           // touche fantôme : n'écrit rien
    private const uint KEYEVENTF_KEYUP = 0x0002;

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public InputUnion u;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)] public MOUSEINPUT mi;
        [FieldOffset(0)] public KEYBDINPUT ki;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    // Timer WinForms : le Tick s'exécute sur le thread de l'interface, le même que Stop().
    // SetThreadExecutionState(ES_CONTINUOUS) étant lié au thread appelant, c'est indispensable
    // pour que Stop() annule réellement l'état posé par Tick().
    private readonly System.Windows.Forms.Timer _timer;
    private readonly Action<string> _log;
    private bool _running;
    private const int IntervalMs = 25_000; // 25 s : sous le seuil d'inactivité Teams

    private bool _lastTickOk = true;

    public bool IsRunning => _running;

    /// <summary>Si false, seule la touche F15 est envoyée (pas de micro-déplacement de souris).</summary>
    public bool MouseEnabled { get; set; } = true;

    public KeepAwakeEngine(Action<string> log)
    {
        _log = log;
        _timer = new System.Windows.Forms.Timer { Interval = IntervalMs };
        _timer.Tick += (_, _) => Tick();
    }

    public void Start()
    {
        if (_running) return;
        _running = true;
        _log("Démarré : anti-veille + anti-absence actifs.");
        _timer.Start();
        Tick(); // premier tick immédiat
    }

    public void Stop()
    {
        if (!_running) return;
        _running = false;
        _timer.Stop();
        SetThreadExecutionState((uint)ExecutionState.ES_CONTINUOUS);
        _log("Arrêté : Windows reprend sa gestion d'énergie normale.");
    }

    private void Tick()
    {
        try
        {
            // 1) Empêche veille + extinction écran (réarmé à chaque tick).
            uint result = SetThreadExecutionState(
                (uint)(ExecutionState.ES_CONTINUOUS |
                       ExecutionState.ES_SYSTEM_REQUIRED |
                       ExecutionState.ES_DISPLAY_REQUIRED));

            bool ok = result != 0;
            if (!ok)
                _log("Avertissement : SetThreadExecutionState a échoué.");

            // 2) Activité réelle : micro-déplacement souris (1 px aller-retour, optionnel) + F15.
            ok &= SimulateActivity();

            // On ne logue que les changements d'état (évite ~3 400 lignes/jour).
            if (ok && !_lastTickOk)
                _log("Tick OK : retour à la normale.");
            _lastTickOk = ok;
        }
        catch (Exception ex)
        {
            _lastTickOk = false;
            _log($"Erreur dans Tick : {ex.Message}");
        }
    }

    private bool SimulateActivity()
    {
        // Déplacement relatif +1px puis -1px : le curseur revient à sa position,
        // mouvement imperceptible mais compté comme activité réelle par Windows/Teams.
        var inputs = new List<INPUT>();
        if (MouseEnabled)
        {
            inputs.Add(MouseMove(1, 0));
            inputs.Add(MouseMove(-1, 0));
        }
        inputs.Add(Key(VK_F15, false));
        inputs.Add(Key(VK_F15, true));

        uint sent = SendInput((uint)inputs.Count, inputs.ToArray(), Marshal.SizeOf<INPUT>());
        if (sent != inputs.Count)
        {
            // Typiquement : entrée bloquée (UIPI, fenêtre élevée, session verrouillée).
            if (_lastTickOk)
                _log($"Avertissement : SendInput a envoyé {sent}/{inputs.Count} événements " +
                     $"(erreur Win32 {Marshal.GetLastWin32Error()}).");
            return false;
        }
        return true;
    }

    private static INPUT MouseMove(int dx, int dy) => new()
    {
        type = INPUT_MOUSE,
        u = new InputUnion
        {
            mi = new MOUSEINPUT { dx = dx, dy = dy, dwFlags = MOUSEEVENTF_MOVE }
        }
    };

    private static INPUT Key(ushort vk, bool up) => new()
    {
        type = INPUT_KEYBOARD,
        u = new InputUnion
        {
            ki = new KEYBDINPUT { wVk = vk, dwFlags = up ? KEYEVENTF_KEYUP : 0 }
        }
    };

    public void Dispose()
    {
        Stop();
        _timer.Dispose();
    }
}
