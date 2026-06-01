// json-реализация репозитория задач. хранит данные в файле, загружает в память при старте,
// сохраняет при каждом изменении

using Project_Manager.Domain;
using System.Text.Json;

namespace Project_Manager.Infrastructure
{
    public class JsonTaskRepository : ITaskRepository
    {
        private readonly string _filePath;
        private readonly List<ProjectTask> _tasks;

        // инициализация пути и загрузка данных в память 
        public JsonTaskRepository(string filePath)
        {
            _filePath = filePath;
            _tasks = LoadTasks();
        }

        // добавление задачи с немедленной синхронизацией на диск
        public void Add(ProjectTask task) { _tasks.Add(task); Save(); }

        // фильтрация задач по id исполнителя — используется для персонального меню сотрудника
        public IEnumerable<ProjectTask> GetAllByUserId(string userId) => _tasks.Where(t => t.AssignedToUserId == userId);

        // поиск по уникальному guid задачи — для валидации перед операциями изменения
        public ProjectTask? GetById(string id) => _tasks.FirstOrDefault(t => t.Id == id);

        // полный список задач — для админ-панели менеджера
        public IEnumerable<ProjectTask> GetAll() => _tasks;

        public void Update(ProjectTask task)
        {
            // поиск по id и замена объекта — обновление в памяти + синхронизация с файлом
            var index = _tasks.FindIndex(t => t.Id == task.Id);
            if (index != -1) _tasks[index] = task;
            Save();
        }

        // безопасная десериализация: возвращает пустой список, если файла нет или данные невалидны
        private List<ProjectTask> LoadTasks()
        {
            if (!File.Exists(_filePath)) return new List<ProjectTask>();
            return JsonSerializer.Deserialize<List<ProjectTask>>(File.ReadAllText(_filePath)) ?? new List<ProjectTask>();
        }

        // удаление задачи по id с синхронизацией на диск
        public void Delete(string id)
        {
            var t = _tasks.FirstOrDefault(x => x.Id == id);
            if (t != null) { _tasks.Remove(t); Save(); }
        }

        // сериализация с форматированием для читаемости файла человеком
        private void Save() => File.WriteAllText(_filePath, JsonSerializer.Serialize(_tasks, new JsonSerializerOptions { WriteIndented = true }));
    }
}