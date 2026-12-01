
namespace backend.DTOs.Chat;

public class PlayerMembershipChatDto
{
    public int TotalPlayers { get; set; }

    public int ActivePlayers { get; set; }

    public int InactivePlayers { get; set; }

    public int FreshMembers { get; set; }

    public int PlayersWithActiveMembership { get; set; }

    public int PlayersWithoutActiveMembership { get; set; }

    public int ActiveMemberships { get; set; }

    public int ScheduledMemberships { get; set; }

    public int ExpiredMemberships { get; set; }

    public int CancelledMemberships { get; set; }

    public int MembershipsExpiringWithin7Days { get; set; }

    public int MembershipsExpiringWithin30Days { get; set; }

    public int ThreeMonthMemberships { get; set; }

    public decimal TotalMembershipAmount { get; set; }

    public decimal TotalMembershipDiscount { get; set; }

}
