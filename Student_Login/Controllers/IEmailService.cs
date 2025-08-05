
namespace Student_Login.Controllers
{
    public interface IEmailService
    {
        Task SendEmailAsync(string email, string v, string body);
    }
}