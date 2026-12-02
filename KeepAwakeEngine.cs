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

    public bool IsRunning => _running;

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

            if (result == 0)
                _log("Avertissement : SetThreadExecutionState a échoué.");

            // 2) Activité réelle : micro-déplacement souris (1 px aller-retour) + F15.
            SimulateActivity();

            _log("Tick OK (anti-veille réarmé + souris 1px + F15).");
        }
        catch (Exception ex)
        {
            _log($"Erreur dans Tick : {ex.Message}");
        }
    }

    private static void SimulateActivity()
    {
        // Déplacement relatif +1px puis -1px : le curseur revient à sa position,
        // mouvement imperceptible mais compté comme activité réelle par Windows/Teams.
        INPUT[] inputs =
        {
            MouseMove(1, 0),
            MouseMove(-1, 0),
            Key(VK_F15, false),
            Key(VK_F15, true),
        };
        SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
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
