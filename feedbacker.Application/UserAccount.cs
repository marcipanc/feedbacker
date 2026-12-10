namespace feedbacker.Application;

public record UserAccount(UserId Id, string Username, string PasswordHash, string Salt);
