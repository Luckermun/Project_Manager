// консольный интерфейс (ui-слой) обрабатывает ввод пользователя, маршрутизирует запросы к сервисам,
// отображает данные и логирует действия

using Project_Manager.Application;
using Project_Manager.Domain;
using System.Security.Cryptography;
using System.Text;
using System.Linq;

namespace Project_Manager.UI;

public class ConsoleMenu
{
    private readonly IAuthService _auth;
    private readonly ITaskService _tasks;
    private readonly IUserRepository _users;
    private readonly IActionLogger _logger;
    private User _currentUser;

    // инъекция зависимостей через конструктор — сервисы предоставляются из di-контейнера
    public ConsoleMenu(IAuthService auth, ITaskService tasks, IUserRepository users, IActionLogger logger) =>
        (_auth, _tasks, _users, _logger) = (auth, tasks, users, logger);

    // главный цикл аутентификации: ввод логина/пароля > валидация > переход в ролевое меню 
    public void Run()
    {
        Console.Write("Логин администратора: admin | Пароль по умолчанию - 123 \n");
        while (true)
        {
            Console.Write("Логин: "); var login = Console.ReadLine()?.Trim();
            Console.Write("Пароль: "); var pass = Console.ReadLine();
            if (string.IsNullOrEmpty(login)) continue;

            var user = _auth.Authenticate(login, pass);
            if (user == null)
            {
                Console.WriteLine("Неверные данные.");
                continue;
            }

            _currentUser = user;
            _logger.Log(_currentUser.Login, "вошел в систему");

            // маршрутизация по роли — разделение интерфейсов менеджера и сотрудника
            if (user.Role == UserRole.Manager) ManagerLoop(user);
            else EmployeeLoop(user);
        }
    }

    // меню менеджера: группировка пунктов по категориям (сотрудники/задачи/пароли)
    private void ManagerLoop(User manager)
    {
        while (true)
        {
            Console.WriteLine("\n=== Меню управляющего ===");
            Console.WriteLine("[Сотрудники]");
            Console.WriteLine("1. Зарегистрировать сотрудника");
            Console.WriteLine("2. Список сотрудников");
            Console.WriteLine("3. Удалить сотрудника");
            Console.WriteLine("---------------------------");
            Console.WriteLine("[Задачи]");
            Console.WriteLine("4. Создать и назначить задачу");
            Console.WriteLine("5. Сортировка задач");
            Console.WriteLine("6. Список всех задач");
            Console.WriteLine("7. Задачи сотрудника по ID");
            Console.WriteLine("8. Управление назначением задач");
            Console.WriteLine("9. Удалить задачу");
            Console.WriteLine("---------------------------");
            Console.WriteLine("[Пароли]");
            Console.WriteLine("10. Управление паролями");
            Console.WriteLine("---------------------------");
            Console.WriteLine("11. Выход");
            Console.Write("Выбор: ");

            // обработка ввода пользователя > вызов соответствующего метода
            switch (Console.ReadLine()?.Trim())
            {
                case "1": RegisterEmployee(); break;
                case "2": ListEmployees(); break;
                case "3": DeleteEmployee(); break;
                case "4": CreateTask(); break;
                case "5": SortTasks(); break;
                case "6": ListAllTasks(); break;
                case "7": ViewEmployeeTasks(); break;
                case "8": ManageTaskAssignment(); break;
                case "9": DeleteTaskMenu(); break;
                case "10": PasswordManagementLoop(); break;
                case "11": return;
                default: Console.WriteLine("Неверный ввод."); break;
            }
        }
    }

    // меню сортировки - линейная сортировка с выбором критерия
    private void SortTasks()
    {
        var tasks = _tasks.GetAllTasks().ToList();
        if (!tasks.Any()) { Console.WriteLine("Задач нет."); WaitForExit(); return; }

        while (true)
        {
            Console.WriteLine("\n=== Сортировка задач ===");
            Console.WriteLine("1. По названию (А-Я)");
            Console.WriteLine("2. По статусу");
            Console.WriteLine("3. По ID проекта");
            Console.WriteLine("4. По исполнителю");
            Console.WriteLine("5. Назад");
            Console.Write("Выбор: ");

            switch (Console.ReadLine()?.Trim())
            {
                case "1": PrintSorted(tasks.OrderBy(t => t.Title)); break;
                case "2": PrintSorted(tasks.OrderBy(t => t.Status)); break;
                case "3": PrintSorted(tasks.OrderBy(t => t.ProjectId)); break;
                case "4": PrintSorted(tasks.OrderBy(t => GetAssigneeName(t.AssignedToUserId))); break;
                case "5": return;
                default: Console.WriteLine("Неверный выбор."); break;
            }
        }
    }

    // удаление задачи: нумерованный список > выбор > подтверждение > логирование
    private void DeleteTaskMenu()
    {
        var tasks = _tasks.GetAllTasks().ToList();
        if (!tasks.Any()) { Console.WriteLine("Нет задач для удаления."); WaitForExit(); return; }

        while (true)
        {
            Console.WriteLine("\nВыберите задачу для удаления:");
            for (int i = 0; i < tasks.Count; i++)
                Console.WriteLine($"{i + 1}. [{GetStatusText(tasks[i].Status)}] {tasks[i].Title} | Проект: {tasks[i].ProjectId} | Исполнитель: {GetAssigneeName(tasks[i].AssignedToUserId)}");
            Console.WriteLine("0. Назад");
            Console.Write("Номер: ");

            var input = Console.ReadLine()?.Trim();
            if (input == "0") return;
            if (!int.TryParse(input, out int idx) || idx < 1 || idx > tasks.Count)
            { Console.WriteLine("Неверный выбор. Попробуйте снова."); continue; }

            var task = tasks[idx - 1];
            if (!Confirm($"Удалить задачу \"{task.Title}\" (Проект: {task.ProjectId})?"))
            { Console.WriteLine("Удаление отменено."); return; }

            _tasks.DeleteTask(task.Id);
            _logger.Log(_currentUser.Login, $"удалил задачу \"{task.Title}\"");
            Console.WriteLine("Задача удалена."); WaitForExit();
            return;
        }
    }

    // создание задачи: выбор исполнителя из списка > ввод данных > подтверждение > сохранение
    private void CreateTask()
    {
        var emps = _users.GetAll().Where(u => u.Role == UserRole.Employee).ToList();
        if (!emps.Any()) { Console.WriteLine("Нет зарегистрированных сотрудников."); WaitForExit(); return; }

        User? selected = null;
        while (selected == null)
        {
            Console.WriteLine("\nСписок сотрудников:");
            for (int i = 0; i < emps.Count; i++)
                Console.WriteLine($"{i + 1}. ID: {emps[i].Id} | Логин: {emps[i].Login}");
            Console.WriteLine("0. Отмена");
            Console.Write("Выберите номер: ");

            var input = Console.ReadLine()?.Trim();
            if (input == "0") return;
            if (int.TryParse(input, out int idx) && idx >= 1 && idx <= emps.Count)
                selected = emps[idx - 1];
            else
                Console.WriteLine("Неверный ввод. Попробуйте снова.");
        }

        Console.Write("ID проекта: "); var pId = Console.ReadLine()?.Trim();
        Console.Write("Название: "); var title = Console.ReadLine()?.Trim();
        Console.Write("Описание: "); var desc = Console.ReadLine();

        if (!Confirm($"Создать задачу \"{title}\" (Проект: {pId}) для {selected.Login}?")) return;

        _tasks.CreateTask(pId, title, desc ?? string.Empty, selected.Id);
        _logger.Log(_currentUser.Login, $"создал задачу \"{title}\" для {selected.Login}");
        Console.WriteLine("Задача создана."); WaitForExit();
    }

    // вывод всех задач с преобразованием полей в человекочитаемый вид
    private void ListAllTasks()
    {
        var all = _tasks.GetAllTasks().ToList();
        if (!all.Any()) { Console.WriteLine("Задач нет."); WaitForExit(); return; }
        foreach (var t in all)
            Console.WriteLine($"[{t.Id}] Проект: {t.ProjectId} | {t.Title} | Исполнитель: {GetAssigneeName(t.AssignedToUserId)} | Статус: {t.Status}");
        WaitForExit();
    }

    // поиск задач по id сотрудника — просмотр нагрузки конкретного пользователя
    private void ViewEmployeeTasks()
    {
        Console.Write("Введите ID сотрудника: ");
        var empId = Console.ReadLine()?.Trim();
        if (string.IsNullOrWhiteSpace(empId)) { Console.WriteLine("Неверный ввод."); return; }
        var employee = _users.GetById(empId);
        if (employee == null) { Console.WriteLine("Ошибка: сотрудник не найден."); return; }

        var tasks = _tasks.GetTasksByUserId(empId).ToList();
        if (!tasks.Any()) { Console.WriteLine("У сотрудника нет задач."); WaitForExit(); return; }

        foreach (var t in tasks)
            Console.WriteLine($"[{t.Id}] {t.Title} | Исполнитель: {GetAssigneeName(t.AssignedToUserId)} | Статус: {t.Status}");
        WaitForExit();
    }

    // универсальный вывод отсортированного списка — используется для sorttasks
    private void PrintSorted(IEnumerable<ProjectTask> tasks)
    {
        foreach (var t in tasks)
            Console.WriteLine($"[{t.Id}] Проект: {t.ProjectId} | {t.Title} | Исполнитель: {GetAssigneeName(t.AssignedToUserId)} | Статус: {GetStatusText(t.Status)}");
        WaitForExit();
    }

    // переназначение задачи: выбор > действие (переназначить/снять) > валидация > логирование
    private void ManageTaskAssignment()
    {
        var tasks = _tasks.GetAllTasks().ToList();
        if (!tasks.Any()) { Console.WriteLine("Задач нет."); WaitForExit(); return; }

        Console.WriteLine("\nВыберите задачу:");
        for (int i = 0; i < tasks.Count; i++)
            Console.WriteLine($"{i + 1}. [{tasks[i].Status}] {tasks[i].Title} | Исполнитель: {GetAssigneeName(tasks[i].AssignedToUserId)}");

        Console.Write("Номер: ");
        if (!int.TryParse(Console.ReadLine()?.Trim(), out int idx) || idx < 1 || idx > tasks.Count) return;
        var task = tasks[idx - 1];

        Console.WriteLine($"\nЗадача: \"{task.Title}\"");
        Console.WriteLine("1. Переназначить");
        Console.WriteLine("2. Снять исполнителя");
        Console.WriteLine("3. Отмена");
        Console.Write("Выбор: ");

        switch (Console.ReadLine()?.Trim())
        {
            case "1":
                var emps = _users.GetAll().Where(u => u.Role == UserRole.Employee).ToList();
                if (!emps.Any()) { Console.WriteLine("Нет сотрудников."); return; }
                for (int i = 0; i < emps.Count; i++) Console.WriteLine($"{i + 1}. {emps[i].Login}");
                Console.Write("Новый исполнитель (номер): ");
                if (!int.TryParse(Console.ReadLine()?.Trim(), out int eIdx) || eIdx < 1 || eIdx > emps.Count) return;
                var newEmp = emps[eIdx - 1];
                if (!Confirm($"Переназначить на {newEmp.Login}?")) return;
                _tasks.ReassignTask(task.Id, newEmp.Id);
                _logger.Log(_currentUser.Login, $"переназначил задачу \"{task.Title}\" на {newEmp.Login}");
                break;
            case "2":
                if (!Confirm("Снять исполнителя?")) return;
                _tasks.UnassignTask(task.Id);
                _logger.Log(_currentUser.Login, $"снял исполнителя с задачи \"{task.Title}\"");
                break;
            case "3": return;
            default: Console.WriteLine("Неверный ввод."); break;
        }
        Console.WriteLine("Готово."); WaitForExit();
    }

    // список сотрудников — базовый просмотр для администрирования
    private void ListEmployees()
    {
        var employees = _users.GetAll().Where(u => u.Role == UserRole.Employee);
        if (!employees.Any()) { Console.WriteLine("Сотрудников нет."); return; }
        foreach (var emp in employees) Console.WriteLine($"ID: {emp.Id} | Логин: {emp.Login}");
        WaitForExit();
    }

    // регистрация: валидация уникальности id/логина > хеширование пароля > сохранение > лог
    private void RegisterEmployee()
    {
        Console.Write("ID сотрудника: ");
        var id = Console.ReadLine()?.Trim();
        if (string.IsNullOrEmpty(id)) { Console.WriteLine("ID не может быть пустым."); WaitForExit(); return; }
        if (_users.GetById(id) != null) { Console.WriteLine("Сотрудник с таким ID уже существует."); WaitForExit(); return; }

        Console.Write("Логин: ");
        var login = Console.ReadLine()?.Trim();
        if (string.IsNullOrEmpty(login) || _users.Exists(login)) { Console.WriteLine("Пустой или уже занятый логин."); WaitForExit(); return; }

        Console.Write("Пароль: ");
        var pass = Console.ReadLine();

        if (!Confirm($"Зарегистрировать сотрудника: {login} (ID: {id})?"))
        { Console.WriteLine("Регистрация отменена."); WaitForExit(); return; }

        _users.Add(new User
        {
            Id = id,
            Login = login,
            PasswordHash = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(pass))),
            Role = UserRole.Employee
        });
        _logger.Log(_currentUser.Login, $"зарегистрировал сотрудника {login}");
        Console.WriteLine("Сотрудник зарегистрирован.");
        WaitForExit();
    }

    // меню сотрудника: минималистичный интерфейс для работы с личными задачами и паролем
    private void EmployeeLoop(User employee)
    {
        while (true)
        {
            Console.WriteLine("\n=== Меню сотрудника ===");
            Console.WriteLine("1. Мои задачи (просмотр и изменение статуса)");
            Console.WriteLine("2. Изменить пароль");
            Console.WriteLine("3. Выход");
            Console.Write("Выбор: ");

            switch (Console.ReadLine()?.Trim())
            {
                case "1": ManageMyTasks(); break;
                case "2": ChangeMyPassword(); break;
                case "3": return;
                default: Console.WriteLine("Неверный ввод."); break;
            }
        }
    }

    // управление личными задачами: список > выбор > смена статуса > обновление списка
    private void ManageMyTasks()
    {
        var tasks = _tasks.GetTasksByUserId(_currentUser.Id).ToList();
        if (!tasks.Any())
        {
            Console.WriteLine("У вас нет задач.");
            WaitForExit();
            return;
        }

        while (true)
        {
            Console.WriteLine("\n=== Ваши задачи ===");
            for (int i = 0; i < tasks.Count; i++)
                Console.WriteLine($"{i + 1}. [{GetStatusText(tasks[i].Status)}] {tasks[i].Title} | Проект: {tasks[i].ProjectId}");
            Console.WriteLine("0. Назад в меню");
            Console.Write("Выберите задачу для изменения статуса: ");

            var input = Console.ReadLine()?.Trim();
            if (input == "0") return;
            if (!int.TryParse(input, out int idx) || idx < 1 || idx > tasks.Count)
            {
                Console.WriteLine("Неверный выбор. Попробуйте снова.");
                continue;
            }

            var task = tasks[idx - 1];
            Console.WriteLine($"\nЗадача: \"{task.Title}\" (Текущий: {GetStatusText(task.Status)})");
            Console.WriteLine("1. ToDo");
            Console.WriteLine("2. InProgress");
            Console.WriteLine("3. Done");
            Console.Write("Новый статус: ");

            if (!int.TryParse(Console.ReadLine()?.Trim(), out int statusIdx) || statusIdx < 1 || statusIdx > 3)
            {
                Console.WriteLine("Неверный статус. Возврат к списку задач.");
                continue;
            }

            var newStatus = (ProjectTaskStatus)statusIdx;
            if (!Confirm($"Изменить статус на {GetStatusText(newStatus)}?")) continue;

            _tasks.ChangeStatus(task.Id, newStatus, _currentUser.Id);
            _logger.Log(_currentUser.Login, $"изменил статус задачи \"{task.Title}\" на {GetStatusText(newStatus)}");
            Console.WriteLine("Статус успешно изменён.");

            // перезагрузка списка для отображения актуальных данных
            tasks = _tasks.GetTasksByUserId(_currentUser.Id).ToList();
        }
    }

    // пауза с ожиданием ввода "0" — синхронизация вывода перед возвратом в меню
    private void WaitForExit()
    {
        Console.Write("\nВведите 0 для возврата в главное меню: ");
        while (Console.ReadLine()?.Trim() != "0") { }
    }

    // удаление сотрудника: выбор > подтверждение > отвязка задач > удаление > лог
    private void DeleteEmployee()
    {
        var employees = _users.GetAll().Where(u => u.Role == UserRole.Employee).ToList();
        if (!employees.Any()) { Console.WriteLine("Нет сотрудников для удаления."); WaitForExit(); return; }

        User selected;
        while (true)
        {
            Console.WriteLine("\nСписок сотрудников:");
            for (int i = 0; i < employees.Count; i++)
                Console.WriteLine($"{i + 1}. ID: {employees[i].Id} | Логин: {employees[i].Login}");
            Console.WriteLine("0. Отмена");
            Console.Write("Выберите номер: ");

            var input = Console.ReadLine()?.Trim();
            if (input == "0") return;
            if (int.TryParse(input, out int idx) && idx >= 1 && idx <= employees.Count)
            { selected = employees[idx - 1]; break; }

            Console.WriteLine("Неверный ввод. Попробуйте снова.");
        }

        if (!Confirm($"Удалить сотрудника '{selected.Login}' и отвязать его задачи?")) return;

        _tasks.UnassignTasks(selected.Id);
        _users.Delete(selected.Id);
        _logger.Log(_currentUser.Login, $"удалил сотрудника {selected.Login}");
        Console.WriteLine($"Сотрудник '{selected.Login}' удалён. Задачи отвязаны.");
        WaitForExit();
    }

    // универсальное подтверждение: цикл до ввода "да/нет" — защита от случайных действий
    private bool Confirm(string message)
    {
        while (true)
        {
            Console.Write($"{message} (да/нет): ");
            var input = Console.ReadLine()?.Trim().ToLower();
            if (input == "да") return true;
            if (input == "нет") return false;
            Console.WriteLine("Неверный ввод. Пожалуйста, введите 'да' или 'нет'.");
        }
    }

    // подменю управления паролями: разделение на свой пароль | пароль сотрудника | просмотр
    private void PasswordManagementLoop()
    {
        while (true)
        {
            Console.WriteLine("\n=== Управление паролями ===");
            Console.WriteLine("1. Изменить свой пароль");
            Console.WriteLine("2. Изменить пароль сотрудника");
            Console.WriteLine("3. Просмотреть все пароли");
            Console.WriteLine("4. Назад");
            Console.Write("Выбор: ");

            switch (Console.ReadLine()?.Trim())
            {
                case "1": ChangeMyPassword(); break;
                case "2": ChangeUserPassword(); break;
                case "3": ViewAllPasswords(); break;
                case "4": return;
                default: Console.WriteLine("Неверный ввод."); break;
            }
        }
    }

    // смена своего пароля: проверка старого > ввод нового > обновление хеша > лог
    private void ChangeMyPassword()
    {
        Console.Write("Старый пароль: ");
        var oldHash = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(Console.ReadLine())));
        if (!_users.VerifyPassword(_currentUser.Id, oldHash)) { Console.WriteLine("Неверный пароль."); return; }

        Console.Write("Новый пароль: ");
        var newHash = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(Console.ReadLine())));
        if (!Confirm("Изменить пароль?")) return;

        _users.UpdatePassword(_currentUser.Id, newHash);
        _currentUser.PasswordHash = newHash;
        _logger.Log(_currentUser.Login, "изменил свой пароль");
        Console.WriteLine("Готово."); WaitForExit();
    }

    // смена пароля сотрудника: подтверждение прав админа > выбор цели > обновление > лог
    private void ChangeUserPassword()
    {
        Console.Write("Ваш пароль для подтверждения: ");
        if (!_users.VerifyPassword(_currentUser.Id, Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(Console.ReadLine())))))
        { Console.WriteLine("Неверно."); return; }

        var list = _users.GetAll().ToList();
        for (int i = 0; i < list.Count; i++) Console.WriteLine($"{i + 1}. {list[i].Login}");
        Console.Write("Номер: ");
        if (!int.TryParse(Console.ReadLine()?.Trim(), out int idx) || idx < 1 || idx > list.Count) return;

        Console.Write("Новый пароль: ");
        var h = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(Console.ReadLine())));
        if (!Confirm($"Сменить пароль для {list[idx - 1].Login}?")) return;

        _users.UpdatePassword(list[idx - 1].Id, h);
        _logger.Log(_currentUser.Login, $"сменил пароль {list[idx - 1].Login}");
        Console.WriteLine("Готово."); WaitForExit();
    }

    // просмотр всех хешей паролей: дополнительная проверка пароля админа перед выводом чувствительных данных
    private void ViewAllPasswords()
    {
        Console.Write("Ваш пароль: ");
        if (!_users.VerifyPassword(_currentUser.Id, Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(Console.ReadLine())))))
        { Console.WriteLine("Неверно."); return; }

        foreach (var u in _users.GetAllCredentials())
            Console.WriteLine($"Логин: {u.Login} | Хеш: {u.PasswordHash}");
        WaitForExit();
    }

    // хелпер: преобразование id исполнителя в читаемое имя с обработкой краевых случаев
    private string GetAssigneeName(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId)) return "Нет исполнителя";
        var user = _users.GetById(userId);
        return user?.Login ?? "Удалённый сотрудник";
    }

    // хелпер: преобразование enum статуса в человекочитаемую строку
    private string GetStatusText(ProjectTaskStatus status) => status switch
    {
        ProjectTaskStatus.ToDo => "ToDo",
        ProjectTaskStatus.InProgress => "InProgress",
        ProjectTaskStatus.Done => "Done",
        _ => status.ToString()
    };
}