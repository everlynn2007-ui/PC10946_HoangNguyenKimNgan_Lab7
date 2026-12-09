using GameApi.Data;
using GameApi.DTOs;
using GameApi.Models;
using Microsoft.EntityFrameworkCore;

namespace GameApi.Services;

public class TopupService
{
    private readonly AppDbContext db;

    public TopupService(AppDbContext db)
    {
        this.db = db;
    }

    public async Task<List<TopupPackageResponse>> GetPackagesAsync()
    {
        return await db.TopupPackages
            .Where(item => item.IsActive)
            .OrderBy(item => item.Price)
            .Select(item => new TopupPackageResponse(
                item.Id, item.Name, item.Price, item.Xu, item.BonusXu, item.Xu + item.BonusXu))
            .ToListAsync();
    }

    public async Task<List<TopupOrderResponse>> GetMineAsync(int accountId)
    {
        return await db.TopupOrders
            .Include(order => order.Package)
            .Where(order => order.AccountId == accountId)
            .OrderByDescending(order => order.CreatedAt)
            .Select(order => new TopupOrderResponse(
                order.Id, order.PackageId, order.Package!.Name, order.Amount, order.XuReceived,
                order.TransferContent, order.Status.ToString(), order.Note,
                DateTime.SpecifyKind(order.CreatedAt, DateTimeKind.Utc),
                order.ProcessedAt.HasValue
                    ? DateTime.SpecifyKind(order.ProcessedAt.Value, DateTimeKind.Utc)
                    : null))
            .ToListAsync();
    }

    public async Task<TopupOrderResponse?> CreateAsync(int accountId, CreateTopupRequest request)
    {
        TopupPackage? package = await db.TopupPackages.FindAsync(request.PackageId);
        if (package is null || !package.IsActive)
        {
            throw new InvalidOperationException("PACKAGE_INVALID");
        }

        if (await db.TopupOrders.AnyAsync(order => order.AccountId == accountId && order.Status == TopupStatus.Pending))
        {
            throw new InvalidOperationException("PENDING_EXISTS");
        }

        Account? account = await db.Accounts.FindAsync(accountId);
        if (account is null)
        {
            return null;
        }

        TopupOrder order = new TopupOrder
        {
            AccountId = accountId,
            PackageId = package.Id,
            Amount = package.Price,
            XuReceived = package.Xu + package.BonusXu,
            TransferContent = account.AccountCode,
            Status = TopupStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        db.TopupOrders.Add(order);
        await db.SaveChangesAsync();
        return new TopupOrderResponse(
            order.Id, order.PackageId, package.Name, order.Amount, order.XuReceived,
            order.TransferContent, order.Status.ToString(), order.Note,
            DateTime.SpecifyKind(order.CreatedAt, DateTimeKind.Utc), null);
    }

    public async Task<TopupOrderResponse?> CancelAsync(int accountId, int orderId)
    {
        TopupOrder? order = await db.TopupOrders
            .Include(item => item.Package)
            .FirstOrDefaultAsync(item => item.Id == orderId && item.AccountId == accountId);
        if (order is null)
        {
            return null;
        }
        if (order.Status != TopupStatus.Pending)
        {
            throw new InvalidOperationException("ORDER_PROCESSED");
        }

        order.Status = TopupStatus.Cancelled;
        order.ProcessedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return new TopupOrderResponse(
            order.Id, order.PackageId, order.Package?.Name ?? string.Empty, order.Amount, order.XuReceived,
            order.TransferContent, order.Status.ToString(), order.Note,
            DateTime.SpecifyKind(order.CreatedAt, DateTimeKind.Utc),
            order.ProcessedAt.HasValue ? DateTime.SpecifyKind(order.ProcessedAt.Value, DateTimeKind.Utc) : null);
    }
}
