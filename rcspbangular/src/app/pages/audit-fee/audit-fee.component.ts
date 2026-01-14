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
import { AuditFeeService } from '../../core/services/audit-fee.service';
import {
  AuditFeeReceipt,
  AuditFeeTask,
} from '../../core/models/audit-module.models';

@Component({
  selector: 'app-audit-fee',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, PortalShellComponent],
  templateUrl: './audit-fee.component.html',
  styleUrl: './audit-fee.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AuditFeeComponent {
  private readonly auditFeeService = inject(AuditFeeService);
  private readonly fb = inject(NonNullableFormBuilder);
  readonly task = signal<AuditFeeTask | null>(null);
  readonly receipt = signal<AuditFeeReceipt | null>(null);
  readonly paymentId = signal<number | null>(null);
  readonly loading = signal(false);
  readonly errorMessage = signal('');
  readonly statusMessage = signal('');

  readonly lookupForm = this.fb.group({
    userSocietyId: [
      '',
      [
        Validators.required,
        Validators.pattern(
          /^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$/
        ),
      ],
    ],
    auditId: [0, [Validators.required, Validators.min(1)]],
  });

  readonly initiateForm = this.fb.group({
    financialYear: ['', [Validators.required]],
  });

  readonly confirmForm = this.fb.group({
    paymentId: [0, [Validators.required, Validators.min(1)]],
    transactionId: ['', [Validators.required, Validators.maxLength(100)]],
    paymentReference: ['', [Validators.required, Validators.maxLength(100)]],
    paymentStatus: ['PAID', [Validators.required]],
  });

  async fetchTask(): Promise<void> {
    this.errorMessage.set('');
    this.statusMessage.set('');
    if (this.lookupForm.invalid) {
      this.lookupForm.markAllAsTouched();
      return;
    }

    const { userSocietyId, auditId } = this.lookupForm.getRawValue();
    this.loading.set(true);
    try {
      const task = await firstValueFrom(
        this.auditFeeService.getAuditFeeTask(userSocietyId, auditId)
      );
      this.task.set(task);
      this.initiateForm.reset({
        financialYear: task.financialYear ?? '',
      });
    } catch (error: any) {
      this.errorMessage.set(
        error?.error?.message ?? error?.message ?? 'Unable to load audit fee task.'
      );
    } finally {
      this.loading.set(false);
    }
  }

  async initiatePayment(): Promise<void> {
    this.errorMessage.set('');
    this.statusMessage.set('');
    if (this.lookupForm.invalid || this.initiateForm.invalid) {
      this.lookupForm.markAllAsTouched();
      this.initiateForm.markAllAsTouched();
      return;
    }

    const { userSocietyId, auditId } = this.lookupForm.getRawValue();
    const { financialYear } = this.initiateForm.getRawValue();
    this.loading.set(true);
    try {
      const response = await firstValueFrom(
        this.auditFeeService.initiatePayment({
          userSocietyId,
          auditId,
          financialYear,
        })
      );
      this.paymentId.set(response.paymentId);
      this.confirmForm.reset({
        paymentId: response.paymentId,
        transactionId: '',
        paymentReference: '',
        paymentStatus: 'PAID',
      });
      this.statusMessage.set('Payment initiated successfully.');
    } catch (error: any) {
      this.errorMessage.set(
        error?.error?.message ?? error?.message ?? 'Unable to initiate payment.'
      );
    } finally {
      this.loading.set(false);
    }
  }

  async confirmPayment(): Promise<void> {
    this.errorMessage.set('');
    this.statusMessage.set('');
    if (this.confirmForm.invalid) {
      this.confirmForm.markAllAsTouched();
      return;
    }

    const payload = this.confirmForm.getRawValue();
    this.loading.set(true);
    try {
      const receipt = await firstValueFrom(
        this.auditFeeService.confirmPayment({
          paymentId: payload.paymentId,
          transactionId: payload.transactionId,
          paymentReference: payload.paymentReference,
          paymentStatus: payload.paymentStatus,
        })
      );
      this.receipt.set(receipt);
      this.statusMessage.set('Payment confirmed and receipt generated.');
    } catch (error: any) {
      this.errorMessage.set(
        error?.error?.message ?? error?.message ?? 'Unable to confirm payment.'
      );
    } finally {
      this.loading.set(false);
    }
  }
}
