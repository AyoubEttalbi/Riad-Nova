namespace RiadNova.Application.Interfaces;

public interface IEmailQueue
{
    bool Enqueue(string to, string subject, string htmlBody);
}
