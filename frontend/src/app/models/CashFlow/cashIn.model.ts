
export interface CashInModel {
    playerId: number;
    amount: number;
    paymentDate: string;
}
export interface CashInListModel extends CashInModel {
    id: number;
    playerName: string;
    membershipId: number | null;
    coverageStartDate: string | null;
    coverageEndDate: string | null;
}
