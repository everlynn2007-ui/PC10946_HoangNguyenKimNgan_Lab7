using GameApi.Data;
using GameApi.DTOs;
using GameApi.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GameApi.Services;

public class AccountService
{
    private readonly AppDbContext db;
    private readonly PasswordHasher<Account> hasher = new();

    public AccountService(AppDbContext db)
    {
        this.db = db;
    }

    public async Task<AccountMeResponse?> GetMeAsync(int accountId)
    {
        Account? account = await db.Accounts
            .Include(item => item.Role)
            .FirstOrDefaultAsync(item => item.Id == accountId);
        if (account is null)
        {
            return null;
        }

        return new AccountMeResponse(
            account.Id,
            account.Username,
            account.Role?.Name ?? "Player",
            account.AccountCode,
            account.Balance,
            DateTime.SpecifyKind(account.CreatedAt, DateTimeKind.Utc));
    }

    public async Task<bool> ChangePasswordAsync(int accountId, ChangePasswordRequest request)
    {
        Account? account = await db.Accounts.FindAsync(accountId);
        if (account is null)
        {
            return false;
        }

        PasswordVerificationResult result = hasher.VerifyHashedPassword(
            account, account.PasswordHash, request.CurrentPassword);
        if (result == PasswordVerificationResult.Failed)
        {
            throw new InvalidOperationException("WRONG_PASSWORD");
        }

        account.PasswordHash = hasher.HashPassword(account, request.NewPassword);
        await db.SaveChangesAsync();
        return true;
    }
}
