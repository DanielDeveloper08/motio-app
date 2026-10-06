namespace VehicleCare.Domain.Entities;

// Credentials and external login providers belong to Identity in Infrastructure.
public sealed class User
{
    public Guid Id { get; private set; }
    public string TimeZone { get; private set; } = "UTC";
    public string Currency { get; private set; } = "USD";
    public DateTimeOffset CreatedAt { get; private set; }

    private User() { }
    public User(Guid id, string timeZone, DateTimeOffset now)
    {
        Id = id;
        TimeZone = timeZone;
        CreatedAt = now;
    }
}
