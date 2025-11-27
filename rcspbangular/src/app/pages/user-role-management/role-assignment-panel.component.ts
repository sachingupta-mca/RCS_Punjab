import {
  ChangeDetectionStrategy,
  Component,
  EventEmitter,
  Input,
  Output,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { ManagedUserSummary } from '../../core/models/user.models';
import { SystemRole } from '../../core/models/role.models';

@Component({
  selector: 'app-role-assignment-panel',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './role-assignment-panel.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RoleAssignmentPanelComponent {
  @Input() selectedUser: ManagedUserSummary | null = null;
  @Input() selectedRole: SystemRole | null = null;
  @Input() userRoles: SystemRole[] = [];
  @Input() userRolesLoading = false;
  @Input() userRolesError = '';
  @Input() assignmentInProgress = false;
  @Input() removalInProgress: number | null = null;
  @Input() statusMessage = '';
  @Input() actionError = '';

  @Output() assignRole = new EventEmitter<void>();
  @Output() removeRole = new EventEmitter<SystemRole>();

  handleAssign(): void {
    this.assignRole.emit();
  }

  handleRemove(role: SystemRole): void {
    this.removeRole.emit(role);
  }
}
