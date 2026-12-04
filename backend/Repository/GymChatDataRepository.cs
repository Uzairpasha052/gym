using backend.Data;
using backend.DTOs.Chat;
using backend.Repo_Interface;
using Microsoft.EntityFrameworkCore;

namespace backend.Repository;

public class GymChatDataRepository(AppDbContext context) : IGymChatDataRepository
{
    //private readonly AppDbContext _context;

    //public GymChatDataRepository(AppDbContext context)
    //{
    //    _context = context;
    //}

    public async Task<PlayerMembershipChatDto> GetPlayerMembershipSummaryAsync(
        DateOnly today,
        CancellationToken cancellationToken = default)
    {
        // Players
        var players = await context.Players
            .AsNoTracking()
            .Where(p => !p.IsDeleted)
            .ToListAsync(cancellationToken);

        var totalPlayers = players.Count;

        var activePlayers = players.Count(p =>
            p.IsActive && p.Status == "Active");

        var inactivePlayers = players.Count(p =>
            !p.IsActive || p.Status != "Active");

        var freshMembers = players.Count(p =>
            p.IsActive &&
            p.History == "Fresh Member");

        // Memberships
        var memberships = await context.PlayerMemberships
            .AsNoTracking()
            .Where(m => m.IsActive && !m.IsDeleted)
            .ToListAsync(cancellationToken);

        var activeMemberships = memberships
            .Where(m =>
                m.Status == "Active" &&
                m.StartDate <= today &&
                m.EndDate >= today)
            .ToList();

        var scheduledMemberships = memberships.Count(m =>
            m.Status == "Scheduled" &&
            m.StartDate > today);

        var expiredMemberships = memberships.Count(m =>
            m.Status == "Expired" ||
            (m.Status == "Active" && m.EndDate < today));

        var cancelledMemberships = memberships.Count(m =>
            m.Status == "Cancelled");

        // Players with and without active memberships
        var playersWithActiveMembership = activeMemberships
            .Select(m => m.PlayerId)
            .Distinct()
            .Count();

        var playersWithoutActiveMembership = Math.Max(
            0, totalPlayers - playersWithActiveMembership);

        // Membership expiry
        var expiringWithin7Days = activeMemberships.Count(m =>
            m.EndDate >= today &&
            m.EndDate <= today.AddDays(7));

        var expiringWithin30Days = activeMemberships.Count(m =>
            m.EndDate >= today &&
            m.EndDate <= today.AddDays(30));

        // Financial summary (excluding cancelled memberships)
        var nonCancelledMemberships = memberships
            .Where(m => m.Status != "Cancelled");

        var totalMembershipAmount = nonCancelledMemberships
            .Sum(m => m.FinalAmount);

        var totalMembershipDiscount = nonCancelledMemberships
            .Sum(m => m.DiscountAmount);

        return new PlayerMembershipChatDto
        {
            TotalPlayers = totalPlayers,
            ActivePlayers = activePlayers,
            InactivePlayers = inactivePlayers,
            FreshMembers = freshMembers,

            PlayersWithActiveMembership = playersWithActiveMembership,
            PlayersWithoutActiveMembership = playersWithoutActiveMembership,

            ActiveMemberships = activeMemberships.Count,
            ScheduledMemberships = scheduledMemberships,
            ExpiredMemberships = expiredMemberships,
            CancelledMemberships = cancelledMemberships,

            MembershipsExpiringWithin7Days = expiringWithin7Days,
            MembershipsExpiringWithin30Days = expiringWithin30Days,

            ThreeMonthMemberships = memberships.Count(m =>
                m.DurationMonths == 3),

            TotalMembershipAmount = totalMembershipAmount,
            TotalMembershipDiscount = totalMembershipDiscount
        };
    }

    //public async Task<PlayerMembershipChatDto> GetPlayerMembershipSummaryAsync(
    //   DateOnly today,
    //   CancellationToken cancellationToken = default)
    //{
    //    var players = _context.Players
    //        .AsNoTracking()
    //        .Where(p => !p.IsDeleted);

    //    var memberships = _context.PlayerMemberships
    //        .AsNoTracking()
    //        .Where(m => m.IsActive && !m.IsDeleted);

    //    var activePlayers = players
    //        .Where(p => p.IsActive &&
    //            p.Status == "Active");

    //    var activeMemberships = memberships
    //        .Where(m =>
    //            m.Status == "Active" &&
    //            m.StartDate <= today &&
    //            m.EndDate >= today);

    //    var activePlayerIds = activeMemberships
    //        .Select(m => m.PlayerId)
    //        .Distinct();

    //    var result = new PlayerMembershipChatDto
    //    {
    //        // Player information
    //        TotalPlayers = await players.CountAsync(cancellationToken),
    //        ActivePlayers = await activePlayers.CountAsync(cancellationToken),
    //        InactivePlayers = await players.CountAsync(cancellationToken) -
    //            await activePlayers.CountAsync(cancellationToken),
    //        FreshMembers = await activePlayers.CountAsync(p => p.History == "Fresh Member",
    //            cancellationToken),

    //        // Membership information
    //        ScheduledMemberships = await memberships.CountAsync(m => m.Status == "Scheduled" &&
    //                 m.StartDate > today, cancellationToken),
    //        ExpiredMemberships = await memberships.CountAsync(m => m.Status == "Expired" ||
    //                 (m.Status == "Active" && m.EndDate < today), cancellationToken),
    //        CancelledMemberships = await memberships.CountAsync(m => m.Status == "Cancelled",
    //            cancellationToken),
    //        MembershipsExpiringWithin7Days =await activeMemberships.CountAsync(
    //                m => m.EndDate >= today && m.EndDate <= today.AddDays(7),
    //                cancellationToken),
    //        MembershipsExpiringWithin30Days = await activeMemberships.CountAsync(
    //                m => m.EndDate >= today && m.EndDate <= today.AddDays(30),
    //                cancellationToken),
    //        ThreeMonthMemberships = await memberships.CountAsync(
    //            m => m.DurationMonths == 3, cancellationToken),
    //        PlayersWithActiveMembership = await activePlayers.CountAsync(
    //                p => activePlayerIds.Contains(p.Id), cancellationToken),
    //        TotalMembershipAmount = await memberships
    //            .Where(m => m.Status != "Cancelled")
    //            .SumAsync(m => (decimal?)m.FinalAmount, cancellationToken) ?? 0m,
    //        TotalMembershipDiscount = await memberships
    //            .Where(m => m.Status != "Cancelled")
    //            .SumAsync(m => (decimal?)m.DiscountAmount, cancellationToken) ?? 0m
    //    };

    //    result.PlayersWithoutActiveMembership = result.ActivePlayers - result.PlayersWithActiveMembership;

    //    return result;
    //}

}
