using feedbacker.Application;
using LiteDB;

namespace feedbacker.Infrastructure.Repository;

internal class StoredUser
{
    public Guid Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Salt { get; set; } = string.Empty;
}

public class UserRepository(ILiteDbContext context) : IUserRepository
{
    private readonly ILiteCollection<StoredUser> users = CreateCollection(context);

    private static ILiteCollection<StoredUser> CreateCollection(ILiteDbContext context)
    {
        var users = context.Database.GetCollection<StoredUser>("users");
        users.EnsureIndex(x => x.Username, unique: true);

        return users;
    }

    public Task<UserAccount?> GetByUsernameAsync(string username, CancellationToken ct = default)
    {
        var stored = users.FindOne(u => u.Username == username);
        return Task.FromResult(stored is null ? null : ToAccount(stored));
    }

    public Task<bool> ExistsAsync(UserId userId, CancellationToken ct = default)
        => Task.FromResult(users.Exists(u => u.Id == userId.Value));

    public Task AddAsync(UserAccount user, CancellationToken ct = default)
    {
        users.Insert(new StoredUser
        {
            Id = user.Id.Value,
            Username = user.Username,
            PasswordHash = user.PasswordHash,
            Salt = user.Salt,
        });

        return Task.CompletedTask;
    }

    private static UserAccount ToAccount(StoredUser stored)
        => new(new UserId(stored.Id), stored.Username, stored.PasswordHash, stored.Salt);
}
