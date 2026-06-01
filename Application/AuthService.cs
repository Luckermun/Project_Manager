// сервис аутентификации. хеширует пароль (SHA256) и делегирует проверку репозиторию.
// слой application, зависит от абстракции IUserRepository (DI), изолирован от хранения.

using Project_Manager.Domain;

namespace Project_Manager.Application
{
    public class AuthService : IAuthService
    {
        private readonly IUserRepository _userRepository;

        // инъекция репозитория через конструктор — замена реализации не требует изменений в сервисе
        public AuthService(IUserRepository userRepository) => _userRepository = userRepository;

        public User? Authenticate(string login, string password)
        {
            // хешируем пароль перед сравнением; для продакшена рекомендуется BCrypt/Argon2
            string hash = Convert.ToBase64String(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(password)));
            // делегируем проверку учетных данных репозиторию — сервис не знает про JSON/БД
            return _userRepository.Authenticate(login, hash);
        }
    }
}