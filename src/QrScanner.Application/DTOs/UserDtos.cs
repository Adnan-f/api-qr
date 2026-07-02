using QrScanner.Domain.Enums;

namespace QrScanner.Application.DTOs;

public record CreateUserRequest(string Username, string Password, UserRole Role);

public record UpdateUserRequest(string? Password, UserRole? Role);

public record UserDto(int Id, string Username, UserRole Role, DateTime CreatedAt, int QrCodeCount);
