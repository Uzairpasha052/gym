import { ChangeDetectorRef, Component, CUSTOM_ELEMENTS_SCHEMA, OnInit } from '@angular/core';
import { CommonModule, DatePipe, NgClass } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { UserModel } from '../../../models/user.model';
import { UserService } from '../../../services/getUserService/user-service';
import { RegisterPopup } from '../register_pop-up/register-popup/register-popup';
import { TableLazyLoadEvent, TableModule } from 'primeng/table';
import { InputTextModule } from 'primeng/inputtext';
import { ButtonModule } from 'primeng/button';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { ConfirmationService, MessageService } from 'primeng/api';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { DialogModule } from 'primeng/dialog';
import { FloatLabelModule } from 'primeng/floatlabel';
import { SelectModule } from 'primeng/select';
import { ToastModule } from 'primeng/toast';
import { RoleModel } from '../../../models/role.model';
import { RoleService } from '../../../services/role-service/role.service';
import { PlayerService } from '../../../services/playerService/player';
import { PlayerOptionModel } from '../../../models/player/player.model';
import { Checkbox } from 'primeng/checkbox';
import { Auth } from '../../../services/authService/auth';
import { AdminService } from '../../../services/adminService/admin-service';

@Component({
  selector: 'app-users',
  standalone: true,
  imports: [DatePipe, FormsModule, RegisterPopup, TableModule,
    InputTextModule, ButtonModule, IconFieldModule, InputIconModule,
    ConfirmDialogModule, DialogModule, FloatLabelModule, SelectModule,
    ToastModule, Checkbox, CommonModule],
  providers: [ConfirmationService, MessageService],
  schemas: [CUSTOM_ELEMENTS_SCHEMA],
  templateUrl: './users.html',
  styleUrl: '../admin-screen/admin-screen/admin-screen.scss'
})
export class Users implements OnInit {

  users: UserModel[] = [];
  usersTotal = 0;
  usersPageSize = 5;
  searchTerm = '';
  sortField = '';
  sortOrder = 1;
  showRegister = false;
  displayEditDialog = false;
  displayPasswordDialog = false;
  passwordUser: UserModel | null = null;
  newPassword = '';
  showAdminPassword = false;
  readonly isAdmin: boolean;
  selectedUser: any = {};
  roles: RoleModel[] = [];
  players: PlayerOptionModel[] = [];

  constructor(
    private userService: UserService,
    private confirmationService: ConfirmationService,
    private messageService: MessageService,
    private cdr: ChangeDetectorRef,
    private roleService: RoleService,
    private playerService: PlayerService,
    private auth: Auth,
    adminService: AdminService
  ) { this.isAdmin = adminService.isAdmin(); }

  ngOnInit(): void {
    this.loadUsers();
    this.roleService.getUserOptions().subscribe({
      next: roles => { 
        this.roles = roles; 
        this.cdr.detectChanges(); 
      },
      error: error => this.showError(error, 'Unable to load roles.')
    });
    this.loadPlayers();
  }

  getRoleColor(role: string): string{
    const colors = [
      'blue',
      'purple',
      'green',
      'orange',
      'pink',
      'cyan',
      'red',
      'teal'
    ]

    if(!role) return 'blue'

    let hash = 0

    for( let i=0; i<role.length; i++){
      hash = role.charCodeAt(i) + ((hash << 5) - hash)
    }

    return colors[Math.abs(hash) % colors.length]
  }

  openRegister(): void { this.showRegister = true; }
  closeRegister(): void { this.showRegister = false; this.loadUsers(); }

  loadUsers(pageNumber = 1, pageSize = this.usersPageSize): void {
    this.usersPageSize = pageSize;
    this.userService.getUsers(pageNumber, pageSize, this.searchTerm, this.sortField, this.sortOrder).subscribe({
      next: result => { 
        this.users = result.items; 
        this.usersTotal = result.totalCount; 
        this.cdr.detectChanges(); 
      },
      error: error => this.showError(error, 'Unable to load users.')
    });
  }

  onPage(event: TableLazyLoadEvent): void {
    const size = event.rows ?? this.usersPageSize;
    if (event.globalFilter !== undefined) {
      const filter = event.globalFilter;
      this.searchTerm = (Array.isArray(filter) ? filter[0] : filter ?? '').trim();
    }
    if (event.sortField !== undefined) {
      this.sortField = (Array.isArray(event.sortField) ? event.sortField[0] : event.sortField) ?? '';
      this.sortOrder = event.sortOrder ?? 1;
    }
    this.loadUsers(Math.floor((event.first ?? 0) / size) + 1, size);
  }

  confirmDelete(user: UserModel): void {
    this.confirmationService.confirm({
      header: 'Delete User',
      message: `Are you sure you want to delete: ${user.fullName}?`,
      icon: 'pi pi-exclamation-triangle',
      accept: () => this.deleteUser(user.id)
    });
  }

  deleteUser(id: number): void {
    this.userService.deleteUser(id).subscribe(
      { next: () => this.loadUsers(),
        error: error => this.showError(error, 'Unable to delete user.') 
      });
  }

  editUser(user: UserModel): void 
  {
    this.selectedUser = { ...user, roleId: (user as any).roleId, playerId: user.playerId ?? null }; 
    this.displayEditDialog = true; 
  }

  get isEditingMember(): boolean 
  {
    return this.roles.find(role => role.id === this.selectedUser.roleId)?.name?.toLowerCase() === 'member'; 
  }

  private loadPlayers(): void {
    this.playerService.getPlayerOptions().subscribe(
      {
         next: result => {
           this.players = result;
           this.cdr.detectChanges(); 
          } 
      });
  }

  saveUser(): void {
    if (!this.isEditingMember) this.selectedUser.playerId = null;
    this.userService.updateUser(this.selectedUser.id, this.selectedUser).subscribe({
      next: () => { 
        this.loadUsers(); 
        this.displayEditDialog = false; 
      },
      error: error => this.showError(error, 'Unable to update user.')
    });
  }

  openPasswordDialog(user: UserModel): void {
    this.passwordUser = user;
    this.newPassword = '';
    this.showAdminPassword = false;
    this.displayPasswordDialog = true;
  }

  setPassword(): void {
    if (!this.passwordUser || this.newPassword.length < 8) return;
    this.auth.setUserPassword(this.passwordUser.id, this.newPassword).subscribe({
      next: result => {
        this.messageService.add({ severity: 'success', summary: 'Password updated', detail: result.message });
        this.displayPasswordDialog = false;
        this.newPassword = '';
      },
      error: error => this.showError(error, 'Unable to update password.')
    });
  }

  private showError(error: any, fallback: string): void {
    this.messageService.add(
      { 
        severity: 'error', summary: 'Error', detail: error?.error?.message || fallback 
      });
  }
}
