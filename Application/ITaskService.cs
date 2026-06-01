using Project_Manager.Domain;

namespace Project_Manager.Application;

public interface ITaskService
{
    IEnumerable<ProjectTask> GetTasksByUserId(string userId);
    IEnumerable<ProjectTask> GetAllTasks();

    ProjectTask? GetTaskById(string taskId);

    void CreateTask(string projectId, string title, string description, string assignedToUserId);
    void ChangeStatus(string taskId, ProjectTaskStatus newStatus, string userId);
    void UnassignTasks(string userId);
    void ReassignTask(string taskId, string newUserId);
    void UnassignTask(string taskId);
    void DeleteTask(string taskId);
}