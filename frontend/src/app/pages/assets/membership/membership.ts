import { ChangeDetectorRef, Component, OnInit } from '@angular/core';
import { CommonModule, DatePipe, DecimalPipe } from '@angular/common';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ConfirmationService, MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { InputNumberModule } from 'primeng/inputnumber';
import { SelectModule } from 'primeng/select';
import { TableLazyLoadEvent, TableModule } from 'primeng/table';
import { ToastModule } from 'primeng/toast';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { PlayerOptionModel } from '../../../models/player/player.model';
import { MembershipRecord } from '../../../models/membership/membership.model';
import { PlayerService } from '../../../services/playerService/player';
import { MembershipService } from '../../../services/membershipService/membership.service';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { InputTextModule } from 'primeng/inputtext';

@Component({
  selector: 'app-membership',
  standalone: true,
  imports: [CommonModule, DatePipe, DecimalPipe, 
    ReactiveFormsModule, ButtonModule, InputNumberModule,
    SelectModule, TableModule, ToastModule, 
    ConfirmDialogModule, IconFieldModule, InputIconModule, InputTextModule],
  providers: [ConfirmationService, MessageService],
  templateUrl: './membership.html',
  styleUrl: './membership.scss'
})
export class Membership implements OnInit {
  players: PlayerOptionModel[] = [];
  memberships: MembershipRecord[] = [];
  totalMemberships = 0;
  membershipPageSize = 10;
  loadingPlayers = false;
  loadingMemberships = false;
  purchasing = false;
  selectedPlayerId: number | null = null;

  allMemberships: MembershipRecord[] = [];
  totalAllMemberships = 0;
  allMembershipPageSize = 10;
  loadingAllMemberships = false;
  searchTerm = '';
  sortField = '';
  sortOrder = 1;

  form: FormGroup;

  constructor(
    private formBuilder: FormBuilder,
    private playerService: PlayerService,
    private membershipService: MembershipService,
    private messages: MessageService,
    private cdr: ChangeDetectorRef,
    private confirmationService: ConfirmationService,

  ) {
    this.form = this.formBuilder.group({
      playerId: [null as number | null, Validators.required],
      durationMonths: [3, [Validators.required, Validators.min(3), Validators.max(120)]]
    });
  }

  ngOnInit(): void {
    this.loadPlayers();
    this.loadAllMemberships();
  }

  loadPlayers(): void {
    this.loadingPlayers = true;
    this.playerService.getPlayerOptions().subscribe({
      next: result => {
        this.players = result;
        this.loadingPlayers = false;
        this.cdr.detectChanges();
      },
      error: error => {
        this.loadingPlayers = false;
        this.showError(error, 'Unable to load active players.');
        this.cdr.detectChanges();
      }
    });
  }

  onPlayerChange(playerId: number | null): void {
    this.selectedPlayerId = playerId;
    this.memberships = [];
    this.totalMemberships = 0;
    if (playerId == null) {
      this.cdr.detectChanges();
      return;
    }

    this.loadMemberships(playerId, 1, this.membershipPageSize);
  }

  loadMemberships(playerId: number, page = 1, pageSize = this.membershipPageSize): void {
    this.membershipPageSize = pageSize;
    this.loadingMemberships = true;
    this.membershipService.getPlayerMemberships(playerId, page, pageSize).subscribe({
      next: result => {
        this.memberships = result.items;
        this.totalMemberships = result.totalCount;
        this.loadingMemberships = false;
        this.cdr.detectChanges();
      }, 
      error: error => {
        this.loadingMemberships = false;
        this.showError(error, "Unable to load this player's membership history.");
        this.cdr.detectChanges();
      }
    });
  }

  loadAllMemberships(pageNumber = 1, pageSize = this.allMembershipPageSize): void {
    this.allMembershipPageSize = pageSize;
    this.loadingAllMemberships = true;
    this.membershipService.getAllMemberships(pageNumber, pageSize, 
      this.searchTerm, this.sortField, this.sortOrder).subscribe({
      next: result => {
        this.allMemberships = result.items;
        this.totalAllMemberships = result.totalCount;
        this.loadingAllMemberships = false;
        this.cdr.detectChanges();
      }, 
      error: error => {
        this.loadingAllMemberships = false;
        this.showError(error, "Unable to load membership history.");
        this.cdr.detectChanges();
      }
    });
  }

  onAllMembershipsPage(event: TableLazyLoadEvent): void {
    const size = event.rows ?? this.allMembershipPageSize;
    if (event.globalFilter !== undefined) {
      const filter = event.globalFilter;
      this.searchTerm = (Array.isArray(filter) ? filter[0] : filter ?? '').trim();
    }
    if (event.sortField !== undefined) {
      this.sortField = (Array.isArray(event.sortField) ? event.sortField[0] : event.sortField) ?? '';
      this.sortOrder = event.sortOrder ?? 1;
    }
    const pageNumber = Math.floor((event.first ?? 0) / size) + 1;
    this.loadAllMemberships(pageNumber, size);
  }

  onMembershipPage(event: TableLazyLoadEvent): void {
    if (this.selectedPlayerId === null) return;
    const size = event.rows ?? this.membershipPageSize;
    this.loadMemberships(this.selectedPlayerId, Math.floor((event.first ?? 0) / size) + 1, size);
  }

  purchase(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const values = this.form.getRawValue();
    const playerId = values['playerId'] as number | null;
    const durationMonths = values['durationMonths'] as number | null;
    if (playerId == null || durationMonths == null) return;

    this.purchasing = true;
    this.membershipService.purchase({ playerId, durationMonths }).subscribe({
      next: response => {
        this.purchasing = false;
        this.messages.add({ severity: 'success', summary: 'Membership purchased', detail: response.message });
        this.form.controls['durationMonths'].setValue(3);
        this.onPlayerChange(playerId);
        this.loadAllMemberships(1, this.allMembershipPageSize);
        this.cdr.detectChanges();
      },
      error: error => {
        this.purchasing = false;
        this.showError(error, 'Unable to purchase membership.');
        this.cdr.detectChanges();
      }
    });
  }


  confirmDelete(membership: MembershipRecord): void {
    if (membership.status.toLowerCase() === 'cancelled') return;

    this.confirmationService.confirm({
      header: 'Cancel Membership',
      message: `Cancel this ${membership.durationMonths}-month membership? Its payment record will be kept for history.`,
      icon: 'pi pi-exclamation-triangle',
      accept: () => {
        this.deleteMembership(membership.id);
      }
    });
  }

  deleteMembership(id: number): void {
    this.membershipService.deleteMembership(id).subscribe({
      next: () => {
        this.messages.add({ severity: 'success', summary: 'Membership cancelled', detail: 'The membership was cancelled.' });
        if (this.selectedPlayerId !== null) {
          this.loadMemberships(this.selectedPlayerId, 1, this.membershipPageSize);
        }
        this.loadAllMemberships(1, this.allMembershipPageSize);
        this.cdr.detectChanges();
      },
      error: error => {
        this.showError(error, 'Unable to cancel this membership.');
        this.cdr.detectChanges();
      }
    });
  }

  private showError(error: any, fallback: string): void {
    this.messages.add({ severity: 'error', summary: 'Error', detail: error?.error?.message || fallback });
  }
}
