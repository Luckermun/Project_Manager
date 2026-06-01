using Project_Manager.Domain;

namespace Project_Manager.Application
{
    public interface IAuthService
    {
        User? Authenticate(string login, string password);
    }
}
