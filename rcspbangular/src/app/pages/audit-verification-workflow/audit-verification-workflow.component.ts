import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { firstValueFrom } from 'rxjs';
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';
import { AuditVerificationWorkflowService } from '../../core/services/audit-verification-workflow.service';
import { AuditReport } from '../../core/models/audit-module.models';

type VerificationTab = 'srAuditor' | 'auditOfficer' | 'chiefAuditor';

@Component({
  selector: 'app-audit-verification-workflow',
  standalone: true,
  imports: [CommonModule, PortalShellComponent],
  templateUrl: './audit-verification-workflow.component.html',
  styleUrl: './audit-verification-workflow.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AuditVerificationWorkflowComponent implements OnInit {
  private readonly verificationService = inject(AuditVerificationWorkflowService);

  readonly activeTab = signal<VerificationTab>('srAuditor');
  readonly reports = signal<AuditReport[]>([]);
  readonly loading = signal(false);
  readonly errorMessage = signal('');

  readonly reportIdFilter = signal('');
  readonly statusFilter = signal('');

  ngOnInit(): void {
    this.loadQueue();
  }

  async setTab(tab: VerificationTab): Promise<void> {
    this.activeTab.set(tab);
    await this.loadQueue();
  }

  async loadQueue(): Promise<void> {
    this.loading.set(true);
    this.errorMessage.set('');
    try {
      const reportId = Number(this.reportIdFilter());
      const filters = {
        reportId: !Number.isNaN(reportId) && reportId > 0 ? reportId : undefined,
        status: this.statusFilter() || undefined,
      };
      let response;
      if (this.activeTab() === 'srAuditor') {
        response = await firstValueFrom(
          this.verificationService.getSrAuditorQueue(filters)
        );
      } else if (this.activeTab() === 'auditOfficer') {
        response = await firstValueFrom(
          this.verificationService.getAuditOfficerQueue(filters)
        );
      } else {
        response = await firstValueFrom(
          this.verificationService.getChiefAuditorQueue(filters)
        );
      }
      this.reports.set(response.items ?? []);
    } catch (error: any) {
      this.errorMessage.set(
        error?.error?.message ??
          error?.message ??
          'Unable to load verification queue.'
      );
    } finally {
      this.loading.set(false);
    }
  }

  async approveReport(reportId: number): Promise<void> {
    this.errorMessage.set('');
    try {
      if (this.activeTab() === 'srAuditor') {
        await firstValueFrom(
          this.verificationService.approveBySrAuditor(reportId)
        );
      } else if (this.activeTab() === 'auditOfficer') {
        await firstValueFrom(
          this.verificationService.approveByAuditOfficer(reportId)
        );
      } else {
        await firstValueFrom(
          this.verificationService.approveByChiefAuditor(reportId)
        );
      }
      await this.loadQueue();
    } catch (error: any) {
      this.errorMessage.set(
        error?.error?.message ??
          error?.message ??
          'Unable to approve the audit report.'
      );
    }
  }
}
