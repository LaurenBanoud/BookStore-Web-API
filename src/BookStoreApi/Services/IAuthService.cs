using BookStoreApi.Dtos.Auth;

namespace BookStoreApi.Services;

public interface IAuthService
{
    Task<AuthResponse> RegisterCustomerAsync(RegisterRequest request);
    Task<AuthResponse> RegisterAdminAsync(RegisterAdminRequest request);
    Task<AuthResponse> LoginAsync(LoginRequest request);
}
