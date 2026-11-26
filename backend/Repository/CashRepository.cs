using backend.Data;
using backend.DTOs.Pagination;
using backend.Helper;
using backend.Models;
using backend.Repo_Interface;
using Microsoft.EntityFrameworkCore;

namespace backend.Repository;

public class CashRepository(AppDbContext context) : ICashRepository
{
    public Task<Player?> GetPlayerByIdAsync(int playerId) => context.Players
        .FirstOrDefaultAsync(p => p.Id == playerId);

    public Task<DateOnly?> GetLatestCoverageEndAsync(int playerId) => context.CashIns
        .Where(c => c.PlayerId == playerId && c.CoverageEndDate != null)
        .MaxAsync(c => (DateOnly?)c.CoverageEndDate);

    public async Task<CashIn> CreateCashInAsync(CashIn cashIn)
    {
        await context.CashIns.AddAsync(cashIn);
        await context.SaveChangesAsync();
        return cashIn;
    }

    public async Task<CashOut> CreateCashOutAsync(CashOut cashOut)
    {
        await context.CashOuts.AddAsync(cashOut);
        await context.SaveChangesAsync();
        return cashOut;
    }

    public async Task<PagedResult<CashIn>> GetCashInsAsync(PaginationRequest request,
        DateTime start, DateTime end)
    {
        int pageNumber = Math.Max(1, request.PageNumber);
        int pageSize = Math.Clamp(request.PageSize, 1, 100);

        var query = context.CashIns
        .AsNoTracking()
        .Include(c => c.Player)
        .Where(c => c.PaymentDate >= start && c.PaymentDate < end);

        var search = request.SearchTerm?.Trim();
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(c => c.Player.Name.Contains(search));
        }

        var descending = request.SortOrder < 0;
        query = (request.SortField?.Trim().ToLowerInvariant()) switch
        {
            "playername" or "name" or "player" => descending ? query.OrderByDescending(c => c.Player.Name).ThenByDescending(c => c.PaymentDate) : query.OrderBy(c => c.Player.Name).ThenBy(c => c.PaymentDate),
            "amount" => descending ? query.OrderByDescending(c => c.Amount).ThenByDescending(c => c.PaymentDate) : query.OrderBy(c => c.Amount).ThenBy(c => c.PaymentDate),
            "paymentdate" or "date" => descending ? query.OrderByDescending(c => c.PaymentDate).ThenByDescending(c => c.Id) : query.OrderBy(c => c.PaymentDate).ThenBy(c => c.Id),
            "paymenttype" or "membershipid" => descending ? query.OrderByDescending(c => c.MembershipId).ThenByDescending(c => c.PaymentDate) : query.OrderBy(c => c.MembershipId).ThenBy(c => c.PaymentDate),
            _ => descending ? query.OrderByDescending(c => c.PaymentDate).ThenByDescending(c => c.Id) : query.OrderBy(c => c.PaymentDate).ThenBy(c => c.Id)
        };

        int totalCount = await query.CountAsync();

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<CashIn>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };

    }

    public async Task<PagedResult<CashOut>> GetCashOutsAsync(PaginationRequest request, 
        DateTime start, DateTime end)
    {
        int pageNumber = Math.Max(1, request.PageNumber);
        int pageSize = Math.Clamp(request.PageSize, 1, 100);

        var query = context.CashOuts
        .AsNoTracking()
        .Where(c => c.PaymentDate >= start && c.PaymentDate < end);

        var search = request.SearchTerm?.Trim();
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(c => c.Description.Contains(search));
        }

        var descending = request.SortOrder < 0;
        query = (request.SortField?.Trim().ToLowerInvariant()) switch
        {
            "amount" => descending ? query.OrderByDescending(c => c.Amount).ThenByDescending(c => c.PaymentDate) : query.OrderBy(c => c.Amount).ThenBy(c => c.PaymentDate),
            "description" => descending ? query.OrderByDescending(c => c.Description).ThenByDescending(c => c.PaymentDate) : query.OrderBy(c => c.Description).ThenBy(c => c.PaymentDate),
            "paymentdate" or "date" => descending ? query.OrderByDescending(c => c.PaymentDate).ThenByDescending(c => c.Id) : query.OrderBy(c => c.PaymentDate).ThenBy(c => c.Id),
            _ => descending ? query.OrderByDescending(c => c.PaymentDate).ThenByDescending(c => c.Id) : query.OrderBy(c => c.PaymentDate).ThenBy(c => c.Id)
        };

        int totalCount = await query.CountAsync();

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<CashOut>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

}
