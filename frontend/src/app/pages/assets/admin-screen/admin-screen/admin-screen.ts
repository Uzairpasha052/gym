import { CommonModule } from '@angular/common';
import { ChangeDetectorRef, Component, CUSTOM_ELEMENTS_SCHEMA, OnInit } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { SidebarMenuItem } from '../../../../models/sidebar-menu.model';
import { SidebarService } from '../../../../services/sidebarService/sidebar.service';
import { Auth } from '../../../../services/authService/auth';
import { AdminService } from '../../../../services/adminService/admin-service';
import { Chatbot } from '../../chatbot/chatbot';
import { FormsModule } from '@angular/forms';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { ButtonModule } from 'primeng/button';
import { ToastModule } from 'primeng/toast';
import { MessageService } from 'primeng/api';

interface SidebarNode extends SidebarMenuItem {
  children: SidebarNode[];
  isGroup: boolean;
}

@Component({
  selector: 'app-admin-screen',
  standalone: true,
  imports: [CommonModule, RouterLink, RouterLinkActive, 
    RouterOutlet,
    Chatbot, FormsModule, DialogModule, InputTextModule, ButtonModule, ToastModule
  ],
  providers: [MessageService],
  schemas: [CUSTOM_ELEMENTS_SCHEMA],
  templateUrl: './admin-screen.html',
  styleUrl: './admin-screen.scss'
})
export class AdminScreen implements OnInit {
  menuItems: SidebarNode[] = [];
  expandedMenuIds = new Set<number>();
  loadingMenu = true;
  menuError = '';

  userName: string = '';
  userRole: string = '';
  displayPasswordDialog = false;
  currentPassword = '';
  newPassword = '';
  confirmPassword = '';
  showCurrentPassword = false;
  showNewPassword = false;
  showConfirmPassword = false;

  constructor(
    private sidebar: SidebarService,
    private auth: Auth,
    private router: Router,
    private cdr: ChangeDetectorRef,
    private adminService : AdminService,
    private messageService: MessageService
  ) {}
 
  ngOnInit(): void {

    const storedData = localStorage.getItem('user') || sessionStorage.getItem('user');
    const userData = storedData ? JSON.parse(storedData) : {}
    this.userName = userData.fullName || 'Guest'
    this.userRole = this.adminService.getRole() || 'noRole'

    this.sidebar.getMyMenu().subscribe({
      next: items => {
        this.menuItems = this.buildMenuTree(items);
        const currentUrl = this.normalizeRoute(this.router.url);
        for (const group of this.menuItems) {
          if (group.children.some(child => this.normalizeRoute(child.route) === currentUrl)) {
            this.expandedMenuIds.add(group.id);
          }
        }
        this.loadingMenu = false;
        this.cdr.detectChanges();
      },
      error: error => {
        this.menuError = error?.error?.message || 'Unable to load pages assigned to this account.';
        this.loadingMenu = false;
        this.cdr.detectChanges();
      }
    });
  }

  sidebarCollapsed = false; 

  toggleSidebar(): void {
    this.sidebarCollapsed = !this.sidebarCollapsed;
  }

  private buildMenuTree(items: SidebarMenuItem[]): SidebarNode[] {
    const nodes = new Map<number, SidebarNode>();
    for (const item of items) nodes.set(item.id, { ...item, children: [], isGroup: item.isGroup ?? false });

    const roots: SidebarNode[] = [];
    for (const node of nodes.values()) {
      const parent = node.parentId == null ? undefined : nodes.get(node.parentId);
      if (parent) parent.children.push(node);
      else roots.push(node);
    }

    const sort = (itemsToSort: SidebarNode[]) => {
      itemsToSort.sort((a, b) => a.displayOrder - b.displayOrder || a.id - b.id);
      itemsToSort.forEach(item => sort(item.children));
    };
    sort(roots);
    return roots.filter(item => item.children.length > 0 || !item.isGroup);
  }

  routeFor(item: SidebarMenuItem): string {
    const route = this.normalizeRoute(item.route);
    return route.startsWith('/admin/') ? route.slice('/admin'.length) : route;
  }

  normalizeRoute(route: string): string {
    const path = (route || '').split(/[?#]/, 1)[0].trim().replace(/^\/+|\/+$/g, '');
    const normalized = `/${path}`.toLowerCase();
    const withoutLegacyAdmin = normalized.startsWith('/admin/') ? normalized.slice('/admin'.length) : normalized;
    return withoutLegacyAdmin === '/homescreen' ? '/take-attendance' : withoutLegacyAdmin;
  }

  isFontIcon(icon: string): boolean {
    return icon.startsWith('fa-') || icon.startsWith('pi ');
  }

  toggleGroup(item: SidebarNode): void {
    if (this.expandedMenuIds.has(item.id)) this.expandedMenuIds.delete(item.id);
    else this.expandedMenuIds.add(item.id);
  }

  isExpanded(item: SidebarNode): boolean {
    return this.expandedMenuIds.has(item.id);
  }

  isGroupActive(item: SidebarNode): boolean {
    const currentUrl = this.normalizeRoute(this.router.url);
    return item.children.some(child => this.normalizeRoute(child.route) === currentUrl);
  }

  logout(): void {
    this.auth.logout();
  }

  openPasswordDialog(): void {
    this.currentPassword = '';
    this.newPassword = '';
    this.confirmPassword = '';
    this.showCurrentPassword = false;
    this.showNewPassword = false;
    this.showConfirmPassword = false;
    this.displayPasswordDialog = true;
  }

  changePassword(): void {
    if (this.newPassword.length < 8 || this.newPassword !== this.confirmPassword) return;
    this.auth.changePassword({ currentPassword: this.currentPassword, newPassword: this.newPassword }).subscribe({
      next: result => {
        this.messageService.add({ severity: 'success', summary: 'Password changed', detail: result.message });
        this.displayPasswordDialog = false;
      },
      error: error => this.messageService.add({ severity: 'error', summary: 'Unable to change password', detail: error?.error?.message || 'Please check your current password and try again.' })
    });
  }
}
