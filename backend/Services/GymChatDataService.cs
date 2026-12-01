using backend.Data;
using backend.Helper;
using backend.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace backend.Services;

public class GymChatDataService : IGymChatDataService
{
    private readonly AppDbContext _db;
    private readonly CurrentUserService _currentUser;

    public GymChatDataService(AppDbContext db, CurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<string?> GetRelevantContextAsync(string question, CancellationToken cancellationToken = default)
    {
        var userId = _currentUser.UserId;
        if (userId is null) return null;
        var user = await _db.Users.AsNoTracking()
            .Where(u => u.Id == userId && u.IsActive && !u.IsDeleted && u.Role.IsActive && !u.Role.IsDeleted)
            .Select(u => new { u.Id, u.RoleId, RoleName = u.Role.Name, u.PlayerId })
            .FirstOrDefaultAsync(cancellationToken);
        if (user is null) return null;

        // Members can ask about their own account and player history without
        // being granted staff routes such as /cashin or /attendance. Always
        // scope this branch to the PlayerId linked to their authenticated user.
        if (string.Equals(user.RoleName, "Member", StringComparison.OrdinalIgnoreCase))
        {
            var memberContext = await GetMemberContextAsync(user.PlayerId, cancellationToken);
            return "Current date: " + DateOnly.FromDateTime(DateTime.Today) +
                   "\nAuthenticated account is a member. Only this member's own records are included.\n" +
                   JsonSerializer.Serialize(memberContext);
        }

        var q = question.ToLowerInvariant();
        var data = new Dictionary<string, object>();
        var denied = new List<string>();
        var today = DateOnly.FromDateTime(DateTime.Today);
        var now = DateTime.Today;

        if (Mentions(q, "player", "players"))
        {
            if (await HasAccess(user.Id, user.RoleId, ["/players"], cancellationToken))
            {
                var players = _db.Players.AsNoTracking().Where(p => !p.IsDeleted);
                var active = players.Where(p => p.IsActive && p.Status == "Active");
                data["players"] = new
                {
                    total = await players.CountAsync(cancellationToken),
                    active = await active.CountAsync(cancellationToken),
                    inactive = await players.CountAsync(cancellationToken) - await active.CountAsync(cancellationToken)
                };
            }
            else denied.Add("player records");
        }

        if (Mentions(q, "member", "members", "membership", "memberships", "subscription"))
        {
            if (await HasAccess(user.Id, user.RoleId, ["/membership"], cancellationToken))
            {
                var memberships = _db.PlayerMemberships.AsNoTracking().Where(m => m.IsActive && !m.IsDeleted);
                var active = memberships.Where(m => m.Status == "Active" && m.StartDate <= today && m.EndDate >= today);
                data["memberships"] = new
                {
                    active = await active.CountAsync(cancellationToken),
                    scheduled = await memberships.CountAsync(m => m.Status == "Scheduled" && m.StartDate > today, cancellationToken),
                    expired = await memberships.CountAsync(m => m.Status == "Expired" || (m.Status == "Active" && m.EndDate < today), cancellationToken),
                    cancelled = await memberships.CountAsync(m => m.Status == "Cancelled", cancellationToken),
                    expiringWithin7Days = await active.CountAsync(m => m.EndDate <= today.AddDays(7), cancellationToken),
                    expiringWithin30Days = await active.CountAsync(m => m.EndDate <= today.AddDays(30), cancellationToken),
                    totalMembershipAmount = await memberships.Where(m => m.Status != "Cancelled").SumAsync(m => (decimal?)m.FinalAmount, cancellationToken) ?? 0m
                };
            }
            else denied.Add("membership records");
        }

        if (Mentions(q, "cash", "cashin", "cash in", "payment", "income", "revenue", "cashout", "cash out", "expense", "expenses"))
        {
            var cashOutOnly = Mentions(q, "cashout", "cash out", "expense", "expenses", "money out");
            var asksIn = Mentions(q, "cashin", "cash in", "payment", "income", "revenue", "money in") ||
                         (Mentions(q, "cash", "cashflow", "cash flow") && !cashOutOnly);
            var asksOut = cashOutOnly || (Mentions(q, "cash", "cashflow", "cash flow") && !asksIn);
            var start = new DateTime(now.Year, now.Month, 1);
            var end = start.AddMonths(1);
            if (asksIn)
            {
                if (await HasAccess(user.Id, user.RoleId, ["/cashin", "/cash/in"], cancellationToken))
                {
                    var records = _db.CashIns.AsNoTracking().Where(c => c.PaymentDate >= start && c.PaymentDate < end);
                    data["cash-in for current month"] = new
                    {
                        count = await records.CountAsync(cancellationToken),
                        total = await records.SumAsync(c => (decimal?)c.Amount, cancellationToken) ?? 0m,
                        recent = await records.OrderByDescending(c => c.PaymentDate).Take(20)
                            .Select(c => new { c.PaymentDate, c.Amount, player = c.Player.Name, c.CoverageStartDate, c.CoverageEndDate })
                            .ToListAsync(cancellationToken)
                    };
                }
                else denied.Add("cash-in/payment records");
            }
            if (asksOut)
            {
                if (await HasAccess(user.Id, user.RoleId, ["/cashout", "/cash/out"], cancellationToken))
                {
                    var records = _db.CashOuts.AsNoTracking().Where(c => c.PaymentDate >= start && c.PaymentDate < end);
                    data["cash-out for current month"] = new
                    {
                        count = await records.CountAsync(cancellationToken),
                        total = await records.SumAsync(c => (decimal?)c.Amount, cancellationToken) ?? 0m,
                        recent = await records.OrderByDescending(c => c.PaymentDate).Take(20)
                            .Select(c => new { c.PaymentDate, c.Amount, c.Description }).ToListAsync(cancellationToken)
                    };
                }
                else denied.Add("cash-out/expense records");
            }
        }

        if (Mentions(q, "user", "users", "account", "accounts", "staff", "employee"))
        {
            if (await HasAccess(user.Id, user.RoleId, ["/users"], cancellationToken))
                data["user accounts"] = await _db.Users.AsNoTracking().Where(u => !u.IsDeleted)
                    .OrderBy(u => u.FullName).Take(100)
                    .Select(u => new { u.FullName, u.Email, role = u.Role.Name, u.IsActive, u.CreatedAt })
                    .ToListAsync(cancellationToken);
            else denied.Add("user account records");
        }

        if (Mentions(q, "attendance", "attended", "check-in", "check in"))
        {
            if (await HasAccess(user.Id, user.RoleId, ["/attendance", "/take-attendance"], cancellationToken))
            {
                var records = _db.Attendances.AsNoTracking().Where(a => a.AttendanceDate == today);
                data["today's attendance"] = new
                {
                    date = today,
                    count = await records.CountAsync(cancellationToken),
                    players = await records.OrderBy(a => a.Player.Name).Select(a => a.Player.Name).Take(100).ToListAsync(cancellationToken)
                };
            }
            else denied.Add("attendance records");
        }

        if (data.Count == 0 && denied.Count == 0) return null;
        var context = new Dictionary<string, object> { ["availableData"] = data };
        if (denied.Count > 0) context["notAuthorized"] = denied.Distinct().ToArray();
        return "Current date: " + today + "\n" + JsonSerializer.Serialize(context);
    }

    private async Task<object> GetMemberContextAsync(int? playerId, CancellationToken cancellationToken)
    {
        if (playerId is null)
        {
            return new
            {
                memberDataAvailable = false,
                message = "This member account is not linked to a player profile."
            };
        }

        var player = await _db.Players.AsNoTracking()
            .Where(p => p.Id == playerId.Value && !p.IsDeleted)
            .Select(p => new
            {
                p.Name,
                p.FName,
                p.Age,
                p.Gender,
                p.Contact,
                p.Fee,
                p.Status,
                p.History,
                enrolledAt = p.CreatedAt
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (player is null)
        {
            return new
            {
                memberDataAvailable = false,
                message = "No player profile is linked to this member account."
            };
        }

        var today = DateOnly.FromDateTime(DateTime.Today);
        var memberships = await _db.PlayerMemberships.AsNoTracking()
            .Where(m => m.PlayerId == playerId.Value && !m.IsDeleted)
            .OrderByDescending(m => m.StartDate)
            .Select(m => new
            {
                m.StartDate,
                m.EndDate,
                m.DurationMonths,
                m.MonthlyFee,
                m.OriginalAmount,
                m.DiscountAmount,
                m.FinalAmount,
                m.Status,
                isCurrent = m.Status != "Cancelled" && m.StartDate <= today && m.EndDate >= today
            })
            .ToListAsync(cancellationToken);

        var payments = await _db.CashIns.AsNoTracking()
            .Where(c => c.PlayerId == playerId.Value)
            .OrderByDescending(c => c.PaymentDate)
            .Select(c => new
            {
                c.PaymentDate,
                c.Amount,
                c.CoverageStartDate,
                c.CoverageEndDate
            })
            .Take(50)
            .ToListAsync(cancellationToken);

        var attendanceQuery = _db.Attendances.AsNoTracking()
            .Where(a => a.PlayerId == playerId.Value);
        var presentCount = await attendanceQuery.CountAsync(a => a.Status == "Present", cancellationToken);
        var absentCount = await attendanceQuery.CountAsync(a => a.Status == "Absent", cancellationToken);
        var attendance = await attendanceQuery
            .OrderByDescending(a => a.AttendanceDate)
            .Select(a => new { a.AttendanceDate, a.Status, a.Remarks })
            .Take(200)
            .ToListAsync(cancellationToken);

        return new
        {
            memberDataAvailable = true,
            player,
            hasMembership = memberships.Any(m => m.isCurrent),
            currentMembership = memberships.FirstOrDefault(m => m.isCurrent),
            membershipHistory = memberships,
            lastPayment = payments.FirstOrDefault(),
            recentPayments = payments,
            attendanceSummary = new
            {
                present = presentCount,
                absent = absentCount,
                total = presentCount + absentCount
            },
            recentAttendance = attendance
        };
    }

    private async Task<bool> HasAccess(int userId, int roleId, string[] routes, CancellationToken ct)
    {
        var ids = await _db.SidebarMenus.AsNoTracking()
            .Where(m => routes.Contains(m.Route) && m.IsActive && !m.IsDeleted)
            .Select(m => m.Id).ToListAsync(ct);
        if (ids.Count == 0) return false;
        return await _db.RoleSidebarMenus.AsNoTracking().AnyAsync(x =>
                   x.RoleId == roleId && x.Role.IsActive && !x.Role.IsDeleted && ids.Contains(x.SidebarMenuId), ct)
               || await _db.UserSidebarMenus.AsNoTracking().AnyAsync(x =>
                   x.UserId == userId && x.User.IsActive && !x.User.IsDeleted && ids.Contains(x.SidebarMenuId), ct);
    }

    private static bool Mentions(string question, params string[] terms) =>
        terms.Any(term => question.Contains(term, StringComparison.Ordinal));
}
