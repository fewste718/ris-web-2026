namespace backend.Auth;

public interface IAuthService
{
    Task<LoginResponse> Login(LoginRequest request, CancellationToken cancellationToken);
    Task<AuthenticatedUser> Me(int userId, CancellationToken cancellationToken);
}
