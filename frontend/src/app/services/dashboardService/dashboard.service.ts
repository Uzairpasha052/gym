import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

export interface DashboardAttendance {
  date: string;
  status: string;
  remarks: string | null;
}

export interface DashboardPayment {
  date: string;
  amount: number;
}

export interface DashboardSummary {
  role: string;
  playerName: string | null;
  monthlyFee: number | null;
  attendancePresent: number | null;
  attendanceAbsent: number | null;
  attendanceTotal: number | null;
  attendanceRate: number | null;
  membershipStartDate: string | null;
  membershipEndDate: string | null;
  membershipStatus: string | null;
  membershipAmount: number | null;
  daysUntilExpiry: number | null;
  activePlayers: number | null;
  activeUsers: number | null;
  presentToday: number | null;
  absentToday: number | null;
  unmarkedToday: number | null;
  cashInToday: number | null;
  cashOutToday: number | null;
  cashInThisMonth: number | null;
  cashOutThisMonth: number | null;
  activeMemberships: number | null;
  membershipsExpiringSoon: number | null;
  recentAttendance: DashboardAttendance[];
  recentPayments: DashboardPayment[];
}

@Injectable({ providedIn: 'root' })
export class DashboardService {
  private readonly apiUrl = `${environment.apiUrl}/dashboard`;

  constructor(private http: HttpClient) {}

  getAdmin(): Observable<DashboardSummary> {
    return this.http.get<DashboardSummary>(`${this.apiUrl}/admin`);
  }

  getReceptionist(): Observable<DashboardSummary> {
    return this.http.get<DashboardSummary>(`${this.apiUrl}/receptionist`);
  }

  getMember(): Observable<DashboardSummary> {
    return this.http.get<DashboardSummary>(`${this.apiUrl}/member`);
  }
}
