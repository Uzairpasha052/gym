import { CommonModule } from '@angular/common';
import { ChangeDetectorRef, Component, OnInit } from '@angular/core';
import { AdminService } from '../../../services/adminService/admin-service';
import { DashboardService, DashboardSummary } from '../../../services/dashboardService/dashboard.service';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.scss'
})
export class Dashboard implements OnInit {
  role = '';
  summary: DashboardSummary | null = null;
  loading = true;
  error = '';
  today = new Date();

  constructor(
    private admin: AdminService,
    private dashboard: DashboardService,
    private changeDetector: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    this.role = (this.admin.getRole() || '').toLowerCase();
    const request = this.role === 'admin' ? this.dashboard.getAdmin()
      : this.role === 'receptionist' ? this.dashboard.getReceptionist()
      : this.role === 'member' ? this.dashboard.getMember()
      : null;

    if (!request) {
      this.loading = false;
      this.error = 'Your account role does not have a dashboard view.';
      return;
    }

    request.subscribe({
      next: summary => {
        this.summary = summary;
        this.loading = false;
        this.changeDetector.markForCheck();
      },
      error: response => {
        this.error = response?.error?.message || response?.error?.title
          || (response?.status === 403
            ? 'Your account is not authorized to load this dashboard.'
            : 'Unable to load dashboard data. Please try again.');
        this.loading = false;
        this.changeDetector.markForCheck();
      }
    });
  }

  get attendanceRate(): number {
    return Math.max(0, Math.min(100, this.summary?.attendanceRate ?? 0));
  }

  get membershipDaysMessage(): string {
    const days = this.summary?.daysUntilExpiry;
    if (days == null) return 'No membership expiry date';
    if (days < 0) return `Expired ${Math.abs(days)} day${Math.abs(days) === 1 ? '' : 's'} ago`;
    if (days === 0) return 'Expires today';
    return `${days} day${days === 1 ? '' : 's'} remaining`;
  }
}
