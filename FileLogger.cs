namespace TeamsAwake;

internal sealed class FileLogger
{
    private readonly string _path;
    private readonly object _lock = new();

    public string LogPath => _path;

    public FileLogger()
    {
        string dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TeamsAwake");
        Directory.CreateDirectory(dir);
        _path = Path.Combine(dir, "log.txt");
    }

    public void Write(string message)
    {
        string line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}";
        lock (_lock)
        {
            try
            {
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
