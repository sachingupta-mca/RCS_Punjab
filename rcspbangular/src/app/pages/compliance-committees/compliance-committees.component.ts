import {
  ChangeDetectionStrategy,
  Component,
  inject,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import {
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';
import { ComplianceCommitteeService } from '../../core/services/compliance-committee.service';

@Component({
  selector: 'app-compliance-committees',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, PortalShellComponent],
  templateUrl: './compliance-committees.component.html',
  styleUrl: './compliance-committees.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ComplianceCommitteesComponent {
  private readonly committeeService = inject(ComplianceCommitteeService);
  private readonly fb = inject(NonNullableFormBuilder);

  readonly loading = signal(false);
  readonly errorMessage = signal('');
  readonly statusMessage = signal('');

  readonly committeeForm = this.fb.group({
    societyId: [
      '',
      [
        Validators.required,
        Validators.pattern(
          /^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$/
        ),
      ],
    ],
    reportId: [0, [Validators.required, Validators.min(1)]],
  });

  async generateCommittee(): Promise<void> {
    this.errorMessage.set('');
    this.statusMessage.set('');
    if (this.committeeForm.invalid) {
      this.committeeForm.markAllAsTouched();
      return;
    }
    this.loading.set(true);
    try {
      await firstValueFrom(
        this.committeeService.generateCommittee(this.committeeForm.getRawValue())
      );
      this.statusMessage.set('Committee constituted successfully.');
      this.committeeForm.reset({ societyId: '', reportId: 0 });
    } catch (error: any) {
      this.errorMessage.set(
        error?.error?.message ??
          error?.message ??
          'Unable to constitute the committee.'
      );
    } finally {
      this.loading.set(false);
    }
  }
}
