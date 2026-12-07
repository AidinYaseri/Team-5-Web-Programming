namespace Animal.Contracts
{
    public record NotificationResponse(int Id, string Message, DateTime Date, bool IsRead);
}
