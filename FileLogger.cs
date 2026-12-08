using System;
using System.IO;

namespace TeamsAwake;

internal sealed class FileLogger
{
    private readonly string _path;
    private readonly object _lock = new();

    public string LogPath => _path;

    /// <summary>
    /// Désactivé par défaut : aucun fichier ni dossier n'est créé tant que le log n'est pas activé.
    /// </summary>
    public bool Enabled { get; set; }

    public FileLogger()
    {
        string dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TeamsAwake");
        _path = Path.Combine(dir, "log.txt");
    }

    public void Write(string message)
    {
        if (!Enabled) return;
        string line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}";
        lock (_lock)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path)!);

                // Garde le fichier raisonnable : on tronque au-delà de ~1 Mo.
                if (File.Exists(_path) && new FileInfo(_path).Length > 1_000_000)
                    File.WriteAllText(_path, "");

                File.AppendAllText(_path, line + Environment.NewLine);
            }
            catch
            {
                // Ne jamais planter à cause du log.
            }
        }
    }
}
