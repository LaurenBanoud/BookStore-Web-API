using BookStoreApi.Common.Exceptions;
using BookStoreApi.Data;
using BookStoreApi.Dtos.Auth;
using BookStoreApi.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace BookStoreApi.Services;

public class AdminRegistrationOptions
{
    public string Key { get; set; } = string.Empty;
}

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly AdminRegistrationOptions _adminOptions;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        IJwtTokenService jwtTokenService,
        IOptions<AdminRegistrationOptions> adminOptions,
        ILogger<AuthService> logger)
    {
        _userManager = userManager;
        _jwtTokenService = jwtTokenService;
        _adminOptions = adminOptions.Value;
        _logger = logger;
    }

    public async Task<AuthResponse> RegisterCustomerAsync(RegisterRequest request) =>
        await CreateUserAsync(request.FullName, request.Email, request.Password, RoleNames.Customer);

    public async Task<AuthResponse> RegisterAdminAsync(RegisterAdminRequest request)
    {
        if (string.IsNullOrEmpty(_adminOptions.Key) || request.AdminKey != _adminOptions.Key)
        {
            _logger.LogWarning("Rejected admin registration attempt for {Email} - invalid admin key.", request.Email);
            throw new ForbiddenAccessException("The admin registration key is missing or incorrect.");
        }

        return await CreateUserAsync(request.FullName, request.Email, request.Password, RoleNames.Admin);
    }

    private async Task<AuthResponse> CreateUserAsync(string fullName, string email, string password, string role)
    {
        var existing = await _userManager.FindByEmailAsync(email);
        if (existing is not null)
            throw new ConflictException($"An account with email '{email}' already exists.");

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = fullName,
        };

        var result = await _userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            var reasons = string.Join(" ", result.Errors.Select(e => e.Description));
            throw new BadRequestAppException($"Could not create account: {reasons}");
        }

        await _userManager.AddToRoleAsync(user, role);

        _logger.LogInformation("New {Role} account registered: {Email}", role, email);

        var (token, expires) = _jwtTokenService.GenerateToken(user, new[] { role });
        return new AuthResponse
        {
            Token = token,
            ExpiresAtUtc = expires,
            Email = user.Email!,
            FullName = user.FullName,
            Roles = new[] { role },
        };
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null || !await _userManager.CheckPasswordAsync(user, request.Password))
        {
            _logger.LogWarning("Failed login attempt for {Email}.", request.Email);
            throw new UnauthorizedAppException("Invalid email or password.");
        }

        var roles = await _userManager.GetRolesAsync(user);

        _logger.LogInformation("Successful login for {Email}.", request.Email);

        var (token, expires) = _jwtTokenService.GenerateToken(user, roles);
        return new AuthResponse
        {
            Token = token,
            ExpiresAtUtc = expires,
            Email = user.Email!,
            FullName = user.FullName,
            Roles = roles.ToList(),
        };
    }
}
