using GameApi.Data;
using GameApi.DTOs;
using GameApi.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace GameApi.Services;

public class AdminService
{
    private readonly AppDbContext db;

    public AdminService(AppDbContext db)
    {
        this.db = db;
    }

    public async Task<List<AdminTopupResponse>> GetTopupsAsync(TopupStatus? status = null)
    {
        IQueryable<TopupOrder> query = db.TopupOrders
            .Include(order => order.Account)
            .Include(order => order.Package);

        if (status.HasValue)
        {
            query = query.Where(order => order.Status == status.Value);
        }

        query = status == TopupStatus.Pending
            ? query.OrderBy(order => order.CreatedAt)
            : query.OrderByDescending(order => order.CreatedAt);

        return await query.Select(order => new AdminTopupResponse(
            order.Id, order.AccountId, order.Account!.Username, order.Account.AccountCode,
            order.PackageId, order.Package!.Name, order.Amount, order.XuReceived,
            order.TransferContent, order.Status.ToString(), order.Note,
            DateTime.SpecifyKind(order.CreatedAt, DateTimeKind.Utc),
            order.ProcessedAt.HasValue ? DateTime.SpecifyKind(order.ProcessedAt.Value, DateTimeKind.Utc) : null))
            .ToListAsync();
    }

    public async Task<AdminTopupResponse?> ApproveAsync(int orderId, int adminId)
    {
        await using IDbContextTransaction transaction = await db.Database.BeginTransactionAsync();

        TopupOrder? order = await db.TopupOrders.AsNoTracking()
            .Include(item => item.Account)
            .Include(item => item.Package)
            .FirstOrDefaultAsync(item => item.Id == orderId);
        if (order is null)
        {
            return null;
        }

        DateTime now = DateTime.UtcNow;
        int changed = await db.TopupOrders
            .Where(item => item.Id == orderId && item.Status == TopupStatus.Pending)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(item => item.Status, TopupStatus.Approved)
                .SetProperty(item => item.ProcessedAt, now)
                .SetProperty(item => item.ProcessedById, adminId));
        if (changed == 0)
        {
            return null;
        }

        await db.Accounts
            .Where(item => item.Id == order.AccountId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(item => item.Balance, item => item.Balance + order.XuReceived));

        await transaction.CommitAsync();

        TopupOrder updated = await db.TopupOrders.AsNoTracking()
            .Include(item => item.Account)
            .Include(item => item.Package)
            .FirstAsync(item => item.Id == orderId);
        return new AdminTopupResponse(
            updated.Id, updated.AccountId, updated.Account!.Username, updated.Account.AccountCode,
            updated.PackageId, updated.Package!.Name, updated.Amount, updated.XuReceived,
            updated.TransferContent, updated.Status.ToString(), updated.Note,
            DateTime.SpecifyKind(updated.CreatedAt, DateTimeKind.Utc),
            updated.ProcessedAt.HasValue ? DateTime.SpecifyKind(updated.ProcessedAt.Value, DateTimeKind.Utc) : null);
    }

    public async Task<AdminTopupResponse?> RejectAsync(int orderId, int adminId, string note)
    {
        TopupOrder? order = await db.TopupOrders.AsNoTracking()
            .Include(item => item.Account)
            .Include(item => item.Package)
            .FirstOrDefaultAsync(item => item.Id == orderId);
        if (order is null)
        {
            return null;
        }

        DateTime now = DateTime.UtcNow;
        int changed = await db.TopupOrders
            .Where(item => item.Id == orderId && item.Status == TopupStatus.Pending)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(item => item.Status, TopupStatus.Rejected)
                .SetProperty(item => item.Note, note)
                .SetProperty(item => item.ProcessedAt, now)
                .SetProperty(item => item.ProcessedById, adminId));
        if (changed == 0)
        {
            return null;
        }

        TopupOrder updated = await db.TopupOrders.AsNoTracking()
            .Include(item => item.Account)
            .Include(item => item.Package)
            .FirstAsync(item => item.Id == orderId);
        return new AdminTopupResponse(
            updated.Id, updated.AccountId, updated.Account!.Username, updated.Account.AccountCode,
            updated.PackageId, updated.Package!.Name, updated.Amount, updated.XuReceived,
            updated.TransferContent, updated.Status.ToString(), updated.Note,
            DateTime.SpecifyKind(updated.CreatedAt, DateTimeKind.Utc),
            updated.ProcessedAt.HasValue ? DateTime.SpecifyKind(updated.ProcessedAt.Value, DateTimeKind.Utc) : null);
    }

    public async Task<List<AdminAccountResponse>> GetAccountsAsync()
    {
        return await db.Accounts
            .Include(account => account.Role)
            .OrderBy(account => account.Id)
            .Select(account => new AdminAccountResponse(
                account.Id, account.Username, account.Role!.Name, account.AccountCode, account.Balance,
                account.Characters.Count,
                DateTime.SpecifyKind(account.CreatedAt, DateTimeKind.Utc)))
            .ToListAsync();
    }

    public async Task<List<AdminCharacterResponse>> GetCharactersAsync()
    {
        return await db.Characters
            .Include(character => character.Class)
            .Include(character => character.Account)
            .OrderBy(character => character.Id)
            .Select(character => new AdminCharacterResponse(
                character.Id, character.Name, character.ClassId, character.Class!.Name,
                character.Level, character.Hp, character.Attack, character.Defense,
                character.AccountId, character.Account!.Username))
            .ToListAsync();
    }

    public async Task<bool> DeleteCharacterAsync(int characterId)
    {
        Character? character = await db.Characters.FindAsync(characterId);
        if (character is null)
        {
            return false;
        }

        db.Characters.Remove(character);
        await db.SaveChangesAsync();
        return true;
    }
}
