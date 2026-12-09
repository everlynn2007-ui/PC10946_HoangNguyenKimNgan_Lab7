using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using GameApi.Data;
using GameApi.DTOs;
using GameApi.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace GameApi.Services;

public class AuthService
{
    private const string CodeChars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    private readonly AppDbContext db;
    private readonly IConfiguration configuration;
    private readonly PasswordHasher<Account> hasher = new();

    public AuthService(AppDbContext db, IConfiguration configuration)
    {
        this.db = db;
        this.configuration = configuration;
    }

    public async Task<AccountResponse?> RegisterAsync(RegisterRequest request)
    {
        string username = request.Username.Trim();
        if (await db.Accounts.AnyAsync(account => account.Username == username))
        {
            return null;
        }

        Account account = new Account
        {
            Username = username,
            AccountCode = await GenerateAccountCodeAsync(),
            Balance = 0,
            RoleId = 2,
            CreatedAt = DateTime.UtcNow
        };
        account.PasswordHash = hasher.HashPassword(account, request.Password);

        db.Accounts.Add(account);
        await db.SaveChangesAsync();
        return new AccountResponse(account.Id, account.Username, account.AccountCode);
    }

    public async Task<LoginResponse?> LoginAsync(LoginRequest request)
    {
        string username = request.Username.Trim();
        Account? account = await db.Accounts
            .Include(item => item.Role)
            .FirstOrDefaultAsync(item => item.Username == username);

        if (account is null)
        {
            return null;
        }

        PasswordVerificationResult result = hasher.VerifyHashedPassword(
            account, account.PasswordHash, request.Password);
        if (result == PasswordVerificationResult.Failed)
        {
            return null;
        }

        string role = account.Role?.Name ?? "Player";
        return new LoginResponse(CreateToken(account, role), account.Username, role);
    }

    public async Task EnsureAdminAsync()
    {
        if (await db.Accounts.AnyAsync(account => account.RoleId == 1))
        {
            return;
        }

        string username = configuration["SeedAdmin:Username"] ?? "admin";
        string password = configuration["SeedAdmin:Password"] ?? "Admin@123";

        Account admin = new Account
        {
            Username = username,
            AccountCode = await GenerateAccountCodeAsync(),
            Balance = 0,
            RoleId = 1,
            CreatedAt = DateTime.UtcNow
        };
        admin.PasswordHash = hasher.HashPassword(admin, password);

        db.Accounts.Add(admin);
        await db.SaveChangesAsync();
    }

    private async Task<string> GenerateAccountCodeAsync()
    {
        while (true)
        {
            char[] chars = new char[6];
            for (int i = 0; i < chars.Length; i++)
            {
                chars[i] = CodeChars[RandomNumberGenerator.GetInt32(CodeChars.Length)];
            }

            string code = "GA" + new string(chars);
            if (!await db.Accounts.AnyAsync(account => account.AccountCode == code))
            {
                return code;
            }
        }
    }

    private string CreateToken(Account account, string role)
    {
        string key = configuration["Jwt:Key"]
            ?? throw new InvalidOperationException("Thiếu Jwt:Key trong appsettings.json");

        Claim[] claims =
        {
            new Claim(ClaimTypes.NameIdentifier, account.Id.ToString()),
            new Claim(ClaimTypes.Name, account.Username),
            new Claim(ClaimTypes.Role, role)
        };

        SymmetricSecurityKey signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        SigningCredentials credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        JwtSecurityToken token = new JwtSecurityToken(
            claims: claims,
            expires: DateTime.UtcNow.AddDays(1),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
