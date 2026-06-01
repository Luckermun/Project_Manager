// логгирует события
using Project_Manager.Domain;
namespace Project_Manager.Infrastructure;

public class FileLogger : IActionLogger
{
    private readonly string _path;
    public FileLogger(string path) => _path = path;
    public void Log(string userLogin, string action) =>
        File.AppendAllText(_path, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {userLogin} | {action}\n");
}