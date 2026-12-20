using PulseDesk.Api.DTOs;

namespace PulseDesk.Api.Services;

public interface IAuthService
{
    Task<AuthResponse> LoginAsync(LoginRequest request);
    Task<AuthResponse> RegisterAsync(RegisterRequest request);
    Task<List<UserSummary>> GetEngineersAsync();
}