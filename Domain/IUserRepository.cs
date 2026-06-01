namespace Project_Manager.Domain;

public interface IUserRepository
{
    User? Authenticate(string login, string passwordHash);
    User? GetById(string id);
    void Add(User user);
    bool Exists(string login);
    IEnumerable<User> GetAll();
    void Delete(string id);
    bool VerifyPassword(string userId, string passwordHash);
    void UpdatePassword(string userId, string newPasswordHash);
    IEnumerable<(string Id, string Login, string PasswordHash)> GetAllCredentials();
}