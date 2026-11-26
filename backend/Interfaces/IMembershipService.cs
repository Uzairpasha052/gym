
using backend.DTOs.Membership;
using backend.DTOs.Pagination;
using backend.DTOs.Player;
using backend.Helper;

namespace backend.Interfaces;

public interface IMembershipService
{
    Task<MembershipResponseDto> PurchaseMembershipAsync(
        CreateMembershipDto dto);

    Task<PagedResult<MembershipListDto>> GetPlayerMembershipsAsync(int playerId, PaginationRequest request);
    Task<PagedResult<ExpiringMemberDto>> GetExpiringMembersAsync(int days, PaginationRequest request);

    Task<bool> DeleteMembershipAsync(int id);

    Task<PagedResult<MembershipListDto>> GetAllMemberShipAsync(PaginationRequest request);

}
