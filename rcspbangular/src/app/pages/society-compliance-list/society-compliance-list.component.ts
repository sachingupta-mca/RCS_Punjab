import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router } from '@angular/router';
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';

@Component({
  selector: 'app-society-compliance-list',
  standalone: true,
  imports: [CommonModule, PortalShellComponent],
  templateUrl: './society-compliance-list.component.html',
})
export class SocietyComplianceListComponent implements OnInit {
  private router = inject(Router);
  
  // Mock Data Signal
  paras = signal<any[]>([]);

  ngOnInit() {
    // Simulate loading data relevant ONLY to this logged-in society
    setTimeout(() => {
      this.paras.set([
        {
          id: '101',
          paraNumber: '1',
          title: 'Unaccounted Cash Withdrawal',
          description: 'Cash withdrawal of Rs 50,000 on 12-Jan-2025 not recorded in cash book.',
          amount: 50000,
          status: 'PENDING'
        },
        {
          id: '102',
          paraNumber: '2',
          title: 'Procedural Lapse in AGM',
          description: 'Quorum was not complete during the AGM held on 01-Feb-2025.',
          amount: 0,
          status: 'SUBMITTED'
        },
        {
          id: '103',
          paraNumber: '3',
          title: 'Missing Vouchers for Stationary',
          description: 'Bill No 45 for purchase of registers is missing from the file.',
          amount: 1200,
          status: 'PENDING'
        }
      ]);
    }, 500);
  }

  getCount(status: string) {
    return this.paras().filter(p => p.status === status).length;
  }

  navigateToReply(paraId: string) {
    this.router.navigate(['/dashboard/society/compliance', paraId, 'reply']);
  }
}