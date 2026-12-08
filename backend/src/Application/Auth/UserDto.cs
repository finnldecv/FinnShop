namespace Shop.Application.Auth;

public record UserDto(Guid Id, string Email, string FullName, IReadOnlyList<string> Roles);
