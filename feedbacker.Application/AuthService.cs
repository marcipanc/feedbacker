namespace feedbacker.Application;

public class AuthService(IUserRepository users) : IAuthService
{
    private const int MinUsernameLength = 3;
    private const int MaxUsernameLength = 64;
    private const int MinPasswordLength = 6;
    private const int MaxPasswordLength = 128;

    public async Task<UserAccount> RegisterAsync(string username, string password, CancellationToken ct = default)
    {
        var normalized = NormalizeUsername(username);
        ValidatePassword(password);

        if (await users.GetByUsernameAsync(normalized, ct) is not null)
            throw new UsernameTakenException(normalized);

        var (hash, salt) = PasswordHasher.Hash(password);
        var user = new UserAccount(UserId.New(), normalized, hash, salt);

        await users.AddAsync(user, ct);

        return user;
    }

    public async Task<UserAccount?> LoginAsync(string username, string password, CancellationToken ct = default)
    {
        var normalized = NormalizeUsername(username);

        if (string.IsNullOrEmpty(password))
            return null;

        var user = await users.GetByUsernameAsync(normalized, ct);
        if (user is null)
            return null;

        return PasswordHasher.Verify(password, user.PasswordHash, user.Salt) ? user : null;
    }

    private static string NormalizeUsername(string? username)
    {
        var normalized = (username ?? string.Empty).Trim();

        if (normalized.Length < MinUsernameLength)
            throw new RequestValidationException($"Username must be at least {MinUsernameLength} characters.");
        if (normalized.Length > MaxUsernameLength)
            throw new RequestValidationException($"Username must be at most {MaxUsernameLength} characters.");

        return normalized;
    }

    private static void ValidatePassword(string? password)
    {
        if (string.IsNullOrEmpty(password))
            throw new RequestValidationException("Password is required.");
        if (password.Length < MinPasswordLength)
            throw new RequestValidationException($"Password must be at least {MinPasswordLength} characters.");
        if (password.Length > MaxPasswordLength)
            throw new RequestValidationException($"Password must be at most {MaxPasswordLength} characters.");
    }
}
