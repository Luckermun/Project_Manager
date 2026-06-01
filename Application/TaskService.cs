// сервис задач уровня application, проводит бизнес-операции с задачами,
// валидирует права доступа и работает через абстракцию репозитория (DI).

using Project_Manager.Domain;

namespace Project_Manager.Application;

public class TaskService : ITaskService
{
    private readonly ITaskRepository _taskRepository;

    // инъекция зависимости — замена репозитория не требует изменений в сервисе
    public TaskService(ITaskRepository taskRepository) => _taskRepository = taskRepository;

    public void CreateTask(string projectId, string title, string description, string assignedToUserId)
    {
        // создаём доменный объект с уникальным id и статусом todo
        var task = new ProjectTask
        {
            Id = Guid.NewGuid().ToString(),
            ProjectId = projectId,
            Title = title,
            Description = description,
            AssignedToUserId = assignedToUserId,
            Status = ProjectTaskStatus.ToDo
        };
        _taskRepository.Add(task);
    }

    // возвращает задачи конкретного сотрудника — для персонального меню сотрудника
    public IEnumerable<ProjectTask> GetTasksByUserId(string userId) =>
        _taskRepository.GetAllByUserId(userId);

    // возвращает все задачи — для админ-панели менеджера - сортировка, фильтрация
    public IEnumerable<ProjectTask> GetAllTasks() => _taskRepository.GetAll();

    public void ChangeStatus(string taskId, ProjectTaskStatus newStatus, string userId)
    {
        // проверяем существование задачи и право на изменение (только назначенный исполнитель)
        var task = _taskRepository.GetById(taskId) ?? throw new InvalidOperationException("Задача не найдена");
        if (task.AssignedToUserId != userId)
            throw new UnauthorizedAccessException("Задача назначена другому сотруднику");

        task.Status = newStatus;
        _taskRepository.Update(task);
    }

    public void UnassignTasks(string userId)
    {
        // .tolist() предотвращает ошибку при модификации коллекции во время обхода
        foreach (var t in _taskRepository.GetAllByUserId(userId).ToList())
        {
            t.AssignedToUserId = string.Empty;
            _taskRepository.Update(t);
        }
    }

    public void ReassignTask(string taskId, string newUserId)
    {
        // переназначает задачу на другого сотрудника с валидацией существования
        var t = _taskRepository.GetById(taskId) ?? throw new InvalidOperationException("Задача не найдена");
        t.AssignedToUserId = newUserId;
        _taskRepository.Update(t);
    }

    public void UnassignTask(string taskId)
    {
        // снимает исполнителя с задачи без её удаления — для гибкого перераспределения
        var t = _taskRepository.GetById(taskId) ?? throw new InvalidOperationException("Задача не найдена");
        t.AssignedToUserId = string.Empty;
        _taskRepository.Update(t);
    }

    // поиск по id для предварительной валидации в ui
    public ProjectTask? GetTaskById(string taskId) => _taskRepository.GetById(taskId);

    // делегирует удаление репозиторию — соблюдение srp и чистоты слоя application
    public void DeleteTask(string taskId) => _taskRepository.Delete(taskId);
}