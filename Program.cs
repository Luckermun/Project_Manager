// точка входа и composition root. настраивает di-контейнер, регистрирует зависимости,
// создает дефолтную учетную запись администратора и запускает консольный интерфейс.

using Microsoft.Extensions.DependencyInjection;
using Project_Manager.Application;
using Project_Manager.Domain;
using Project_Manager.Infrastructure;
using Project_Manager.UI;
using System.Security.Cryptography;
using System.Text;

// настройка di-контейнера для управления временем жизни объектов
var services = new ServiceCollection();
// путь к выходной директории гарантирует поиск данных независимо от точки запуска
var basePath = AppContext.BaseDirectory;

// репозитории как синглтоны — загрузка в память один раз, общий кэш для всех операций
services.AddSingleton<IUserRepository>(sp => new JsonUserRepository(Path.Combine(basePath, "users.json")));
services.AddSingleton<ITaskRepository>(sp => new JsonTaskRepository(Path.Combine(basePath, "tasks.json")));

// сервисы как transient — легковесные, без состояния, создаются при каждом запросе
services.AddTransient<IAuthService, AuthService>();
services.AddTransient<ITaskService, TaskService>();

// логгер как синглтон — гарантирует безопасную запись в один файл из любых контекстов
services.AddSingleton<IActionLogger>(sp => new FileLogger(Path.Combine(basePath, "actions.log")));

// финальная сборка контейнера и ручное разрешение корневых зависимостей
var provider = services.BuildServiceProvider();

var logger = provider.GetRequiredService<IActionLogger>();
var authService = provider.GetRequiredService<IAuthService>();
var taskService = provider.GetRequiredService<ITaskService>();
var userRepo = provider.GetRequiredService<IUserRepository>();

// создание ui-слоя с инъекцией всех необходимых сервисов
var menu = new ConsoleMenu(authService, taskService, userRepo, logger);

// автоматическая инициализация администратора при первом запуске 
if (!userRepo.Exists("admin"))
    userRepo.Add(new User
    {
        Id = "1",
        Login = "admin",
        PasswordHash = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes("123"))),
        Role = UserRole.Manager
    });

// запуск главного цикла обработки команд
menu.Run();