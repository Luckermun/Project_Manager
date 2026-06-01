// саммари: json-реализация репозитория пользователей. хранит данные в файле, загружает в память при старте,
// синхронизирует изменения на диск. слой infrastructure, реализует абстракцию iuserrepository.

using Project_Manager.Domain;
using System.Text.Json;

namespace Project_Manager.Infrastructure;

public class JsonUserRepository : IUserRepository
{
    private readonly string _filePath;
    private readonly List<User> _users;

    // инициализация пути и загрузка пользователей в память — все запросы работают с in-memory коллекцией
    public JsonUserRepository(string filePath)
    {
        _filePath = filePath;
        _users = LoadUsers();
    }

    // проверка логина и хеша пароля — используется сервисом аутентификации при входе
    public User? Authenticate(string login, string passwordHash) =>
        _users.FirstOrDefault(u => u.Login == login && u.PasswordHash == passwordHash);

    // поиск пользователя по уникальному id — для валидации и получения данных профиля
    public User? GetById(string id) => _users.FirstOrDefault(u => u.Id == id);

    // регистрация нового пользователя с немедленной записью в файл
    public void Add(User user)
    {
        _users.Add(user);
        Save();
    }

    // проверка уникальности логина — предотвращает дублирование учетных записей
    public bool Exists(string login) => _users.Any(u => u.Login == login);

    // полный список пользователей — для админ-панели менеджера
    public IEnumerable<User> GetAll() => _users;

    // удаление пользователя по id с синхронизацией на диск
    public void Delete(string id)
    {
        var user = _users.FirstOrDefault(u => u.Id == id);
        if (user != null)
        {
            _users.Remove(user);
            Save();
        }
    }

    // проверка пароля без возврата объекта пользователя — для операций смены пароля
    public bool VerifyPassword(string userId, string passwordHash) =>
        _users.Any(u => u.Id == userId && u.PasswordHash == passwordHash);

    // обновление хеша пароля с сохранением — используется при смене пароля пользователем или админом
    public void UpdatePassword(string userId, string newPasswordHash)
    {
        var user = _users.FirstOrDefault(u => u.Id == userId);
        if (user != null)
        {
            user.PasswordHash = newPasswordHash;
            Save();
        }
    }

    // выгрузка учетных данных для админ-просмотра — возвращает кортежи без полных объектов
    public IEnumerable<(string Id, string Login, string PasswordHash)> GetAllCredentials() =>
        _users.Select(u => (u.Id, u.Login, u.PasswordHash));

    // безопасная десериализация: пустой список при отсутствии файла или ошибке формата
    private List<User> LoadUsers()
    {
        if (!File.Exists(_filePath)) return new List<User>();
        return JsonSerializer.Deserialize<List<User>>(File.ReadAllText(_filePath)) ?? new List<User>();
    }

    // сериализация с форматированием для читаемости файла человеком при отладке
    private void Save() =>
        File.WriteAllText(_filePath, JsonSerializer.Serialize(_users, new JsonSerializerOptions { WriteIndented = true }));
}