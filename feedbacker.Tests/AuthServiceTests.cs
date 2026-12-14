using FakeItEasy;
using feedbacker.Application;

namespace Tests;

public class AuthServiceTests
{
    [Test]
    public async Task RegisterAsync_StoresUser_WithVerifiableHash()
    {
        var repository = A.Fake<IUserRepository>();
        A.CallTo(() => repository.GetByUsernameAsync("roman", A<CancellationToken>._))
            .Returns((UserAccount?)null);

        var authService = new AuthService(repository);

        var user = await authService.RegisterAsync("  roman  ", "secret123");

        Assert.That(user.Username, Is.EqualTo("roman"));
        Assert.That(user.Id, Is.Not.EqualTo(UserId.Empty()));
        Assert.That(PasswordHasher.Verify("secret123", user.PasswordHash, user.Salt), Is.True);
        Assert.That(PasswordHasher.Verify("wrong-password", user.PasswordHash, user.Salt), Is.False);

        A.CallTo(() => repository.AddAsync(user, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public void RegisterAsync_DuplicateUsername_Throws()
    {
        var repository = A.Fake<IUserRepository>();
        var existing = new UserAccount(UserId.New(), "roman", "hash", "salt");
        A.CallTo(() => repository.GetByUsernameAsync("roman", A<CancellationToken>._))
            .Returns(existing);

        var authService = new AuthService(repository);

        Assert.ThrowsAsync<UsernameTakenException>(() =>
            authService.RegisterAsync("roman", "secret123"));
    }

    [Test]
    public void RegisterAsync_ShortUsername_Throws()
    {
        var repository = A.Fake<IUserRepository>();
        var authService = new AuthService(repository);

        Assert.ThrowsAsync<RequestValidationException>(() =>
            authService.RegisterAsync("ab", "secret123"));
    }

    [Test]
    public void RegisterAsync_ShortPassword_Throws()
    {
        var repository = A.Fake<IUserRepository>();
        var authService = new AuthService(repository);

        Assert.ThrowsAsync<RequestValidationException>(() =>
            authService.RegisterAsync("roman", "123"));
    }

    [Test]
    public async Task LoginAsync_CorrectPassword_ReturnsUser()
    {
        var (hash, salt) = PasswordHasher.Hash("secret123");
        var stored = new UserAccount(UserId.New(), "Roman", hash, salt);

        var repository = A.Fake<IUserRepository>();
        A.CallTo(() => repository.GetByUsernameAsync("roman", A<CancellationToken>._))
            .Returns(stored);

        var authService = new AuthService(repository);

        var user = await authService.LoginAsync("roman", "secret123");

        Assert.That(user, Is.EqualTo(stored));
    }

    [Test]
    public async Task LoginAsync_WrongPassword_ReturnsNull()
    {
        var (hash, salt) = PasswordHasher.Hash("secret123");
        var stored = new UserAccount(UserId.New(), "roman", hash, salt);

        var repository = A.Fake<IUserRepository>();
        A.CallTo(() => repository.GetByUsernameAsync("roman", A<CancellationToken>._))
            .Returns(stored);

        var authService = new AuthService(repository);

        var user = await authService.LoginAsync("roman", "wrong-password");

        Assert.That(user, Is.Null);
    }

    [Test]
    public async Task LoginAsync_UnknownUser_ReturnsNull()
    {
        var repository = A.Fake<IUserRepository>();
        A.CallTo(() => repository.GetByUsernameAsync("ghost", A<CancellationToken>._))
            .Returns((UserAccount?)null);

        var authService = new AuthService(repository);

        var user = await authService.LoginAsync("ghost", "secret123");

        Assert.That(user, Is.Null);
    }
}
