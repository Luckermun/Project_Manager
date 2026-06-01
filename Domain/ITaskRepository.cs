namespace Project_Manager.Domain
{
    public interface ITaskRepository
    {
        IEnumerable<ProjectTask> GetAll();
        IEnumerable<ProjectTask> GetAllByUserId(string userId);
        ProjectTask? GetById(string id);
        void Update(ProjectTask task);
        void Add(ProjectTask task);
        void Delete(string id);
    }
}
