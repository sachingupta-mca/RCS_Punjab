import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import {
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-audit-compliance-meeting',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, PortalShellComponent],
  templateUrl: './audit-compliance-meeting-schedule.component.html',
  styleUrl: './audit-compliance-meeting-schedule.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AuditComplianceMeetingComponent implements OnInit {
  private readonly authService = inject(AuthService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly fb = inject(NonNullableFormBuilder);

  readonly saving = signal(false);
  readonly statusMessage = signal('');
  readonly errorMessage = signal('');
  
  // 1. Signals for Society Dropdown
  readonly societies = signal<any[]>([]);
  readonly committeeDetails = signal<any | null>(null);

  readonly meetingForm = this.fb.group({
    societyId: ['', [Validators.required]], // Added Society Control
    meetingTitle: ['', [Validators.required, Validators.maxLength(200)]],
    meetingDate: ['', [Validators.required]],
    meetingTime: ['', [Validators.required]],
    venue: ['', [Validators.required, Validators.maxLength(200)]],
    remarks: [''],
  });

  ngOnInit(): void {
    // 2. Load Dummy Societies on Init
    this.loadDummySocieties();
  }

  loadDummySocieties() {
    // Hardcoded List of Societies
    this.societies.set([
        { id: '1', name: 'The Punjab State Cooperative Bank Ltd.', regNo: 'REG-001', type: 'APEX' },
        { id: '2', name: 'Jalandhar Central Cooperative Bank', regNo: 'REG-002', type: 'CENTRAL' },
        { id: '3', name: 'Ludhiana Primary Agri Society', regNo: 'REG-003', type: 'PRIMARY' }
    ]);
  }

  // 3. Handle Dropdown Change
  onSocietyChange(societyId: string) {
    if (!societyId) return;

    this.committeeDetails.set(null); // Clear previous details while loading

    // Simulate API Call to fetch Committee Details based on Society ID
    setTimeout(() => {
        // Logic to return different dummy data based on ID (for demo variety)
        if (societyId === '1') {
            this.committeeDetails.set({
                committeeLevel: 'Registrar (RCS) Level',
                chairmanName: 'Mr. Vikram Singh (RCS)',
                chairmanDesignation: 'Registrar Cooperative Societies',
                pendingParasCount: 15
            });
        } else if (societyId === '2') {
             this.committeeDetails.set({
                committeeLevel: 'Deputy Registrar Level',
                chairmanName: 'Mrs. Anita Sharma (DR)',
                chairmanDesignation: 'Deputy Registrar',
                pendingParasCount: 8
            });
        } else {
             this.committeeDetails.set({
                committeeLevel: 'Assistant Registrar Level',
                chairmanName: 'Mr. Davinder Pal (AR)',
                chairmanDesignation: 'Assistant Registrar',
                pendingParasCount: 3
            });
        }
    }, 300); // Small delay for realism
  }

  submitForm(): void {
    this.statusMessage.set('');
    this.errorMessage.set('');
    
    if (this.meetingForm.invalid) {
      this.meetingForm.markAllAsTouched();
      return;
    }

    this.saving.set(true);

    // MOCK SUBMISSION LOGIC
    console.log('Form Payload:', this.meetingForm.getRawValue());

    setTimeout(() => {
        this.saving.set(false);
        this.statusMessage.set('Meeting scheduled successfully. Members have been notified.');
        
        // Redirect after 1.5 seconds
        setTimeout(() => {
            this.navigateBack();
        }, 1500);
    }, 1000); 
  }

  resetForm(): void {
    this.meetingForm.reset();
    this.committeeDetails.set(null); // Also clear the details section
    this.statusMessage.set('');
    this.errorMessage.set('');
  }

  navigateBack(): void {
    this.router.navigate(['/dashboard/compliance/committees']);
  }
}