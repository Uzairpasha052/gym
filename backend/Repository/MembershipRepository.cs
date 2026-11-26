
using backend.Data;
using backend.Models;
using backend.DTOs.Membership;
using backend.DTOs.Pagination;
using backend.Helper;
using backend.Repo_Interface;
using Microsoft.EntityFrameworkCore;

namespace backend.Repository;

public class MembershipRepository : IMembershipRepository
{
    private readonly AppDbContext _context;

    public MembershipRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<PlayerMembership?> GetByIdAsync(int id)
    {
        return _context.PlayerMemberships
            .FirstOrDefaultAsync(m => m.Id == id);
    }

    public Task<Player?> GetPlayerByIdAsync(int playerId)
    {
        return _context.Players
            .FirstOrDefaultAsync(p =>
                p.Id == playerId &&
                p.IsActive &&
                !p.IsDeleted);
    }

    public Task<PlayerMembership?> GetLatestMembershipAsync(int playerId)
    {
        return _context.PlayerMemberships
            .AsNoTracking()
            .Where(m =>
                m.PlayerId == playerId &&
                m.IsActive &&
                !m.IsDeleted &&
                m.Status != "Cancelled")
            .OrderByDescending(m => m.EndDate)
            .ThenByDescending(m => m.Id)
            .FirstOrDefaultAsync();
    }

    public async Task<PlayerMembership> CreatePurchaseAsync(
        PlayerMembership membership,
        CashIn cashIn)
    {
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        try
        {
            await _context.PlayerMemberships.AddAsync(membership);

            await _context.SaveChangesAsync();

            cashIn.PlayerId = membership.PlayerId;
            cashIn.MembershipId = membership.Id;
            cashIn.Amount = membership.FinalAmount;

            await _context.CashIns.AddAsync(cashIn);

            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            return membership;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<PagedResult<PlayerMembership>> GetByPlayerIdAsync(int playerId, PaginationRequest request)
    {
        var query = _context.PlayerMemberships
            .AsNoTracking()
            .Where(m => m.PlayerId == playerId && m.IsActive && !m.IsDeleted)
            .OrderByDescending(m => m.StartDate);
        var page = Math.Max(1, request.PageNumber);
        var size = Math.Clamp(request.PageSize, 1, 100);
        var count = await query.CountAsync();
        return new PagedResult<PlayerMembership>
        {
            Items = await query.Skip((page - 1) * size).Take(size).ToListAsync(),
            TotalCount = count,
            PageNumber = page,
            PageSize = size
        };
    }

    public async Task<PagedResult<ExpiringMemberDto>> GetExpiringMembersAsync(DateOnly from, DateOnly through, PaginationRequest request)
    {
        var query = _context.CashIns
            .AsNoTracking()
            .Where(c => c.CoverageEndDate != null &&
                !_context.CashIns.Any(next => next.PlayerId == c.PlayerId && next.CoverageEndDate > c.CoverageEndDate) &&
                c.CoverageEndDate >= from && c.CoverageEndDate <= through)
            .Select(c => new ExpiringMemberDto
            {
                PlayerId = c.PlayerId,
                PlayerName = c.Player.Name,
                Contact = c.Player.Contact,
                ExpiryDate = c.CoverageEndDate,
                CoverageType = c.MembershipId == null ? "30-day fee" : "Subscription"
            })
            .OrderBy(x => x.ExpiryDate);
        var page = Math.Max(1, request.PageNumber);
        var size = Math.Clamp(request.PageSize, 1, 100);
        var count = await query.CountAsync();
        return new PagedResult<ExpiringMemberDto>
        {
            Items = await query.Skip((page - 1) * size).Take(size).ToListAsync(),
            TotalCount = count,
            PageNumber = page,
            PageSize = size
        };
    }

    public async Task<bool> UpdateAsync(PlayerMembership member)
    {
        _context.PlayerMemberships.Update(member);
        return await _context.SaveChangesAsync() > 0;
    }


    public async Task<PagedResult<PlayerMembership>> GetAllAsync(PaginationRequest request)
    {
        int pageNumber = Math.Max(1, request.PageNumber);
        int pageSize = Math.Clamp(request.PageSize, 1, 100);

        IQueryable<PlayerMembership> query = _context
            .PlayerMemberships
            .AsNoTracking()
            .Include(p => p.Player);
        var search = request.SearchTerm?.Trim();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Player.Name.Contains(search) || p.Status.Contains(search));

        var descending = request.SortOrder < 0;
        query = (request.SortField?.Trim().ToLowerInvariant()) switch
        {
            "name" or "playername" => descending ? query.OrderByDescending(p => p.Player.Name) : query.OrderBy(p => p.Player.Name),
            "durationmonths" or "duration" => descending ? query.OrderByDescending(p => p.DurationMonths) : query.OrderBy(p => p.DurationMonths),
            "startdate" => descending ? query.OrderByDescending(p => p.StartDate) : query.OrderBy(p => p.StartDate),
            "enddate" => descending ? query.OrderByDescending(p => p.EndDate) : query.OrderBy(p => p.EndDate),
            "status" => descending ? query.OrderByDescending(p => p.Status) : query.OrderBy(p => p.Status),
            "monthlyfee" or "fees" => descending ? query.OrderByDescending(p => p.MonthlyFee) : query.OrderBy(p => p.MonthlyFee),
            "actualamount" or "originalamount" => descending ? query.OrderByDescending(p => p.OriginalAmount) : query.OrderBy(p => p.OriginalAmount),
            "discountamount" or "discount" => descending ? query.OrderByDescending(p => p.DiscountAmount) : query.OrderBy(p => p.DiscountAmount),
            "finalamount" or "paid" => descending ? query.OrderByDescending(p => p.FinalAmount) : query.OrderBy(p => p.FinalAmount),
            "createdat" => descending ? query.OrderByDescending(p => p.CreatedAt) : query.OrderBy(p => p.CreatedAt),
            _ => descending ? query.OrderByDescending(p => p.StartDate) : query.OrderBy(p => p.StartDate)
        };

        int totalCount = await query.CountAsync();

        var items = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<PlayerMembership>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

}
