namespace Project_Manager.Domain
{
    public class ProjectTask
    {
        public string Id { get; set; } = string.Empty;
        public string ProjectId { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string AssignedToUserId { get; set; }
        public ProjectTaskStatus Status { get; set; }
    }
}
