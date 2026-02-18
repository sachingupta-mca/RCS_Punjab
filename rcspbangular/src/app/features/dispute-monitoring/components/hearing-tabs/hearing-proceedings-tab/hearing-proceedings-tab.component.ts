import { Component, Input, OnInit, signal, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import {
  FormBuilder,
  FormGroup,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatNativeDateModule } from '@angular/material/core';
import { MatIconModule } from '@angular/material/icon';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { Router } from '@angular/router';

import {
  DisputeMonitoringService,
  DisputeHearing,
  UpdateHearingRequest,
} from '../../../../../core/services/dispute-monitoring.service';

@Component({
  selector: 'app-hearing-proceedings-tab',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatDatepickerModule,
    MatCheckboxModule,
    MatNativeDateModule,
    MatIconModule,
    MatSnackBarModule,
  ],
  templateUrl: './hearing-proceedings-tab.component.html',
  styleUrls: ['./hearing-proceedings-tab.component.scss'],
})
export class HearingProceedingsTabComponent implements OnInit {
  @Input() hearing: DisputeHearing | null = null;

  fb = inject(FormBuilder);
  snackBar = inject(MatSnackBar);
  disputeService = inject(DisputeMonitoringService);
  router = inject(Router);

  hearingForm!: FormGroup;
  isSaving = signal(false);
  minDate = new Date();

  ngOnInit(): void {
    this.initForm();
    if (this.hearing) {
      this.patchForm();
    }
  }

  initForm() {
    this.hearingForm = this.fb.group({
      attendancePetitioner: [false],
      attendanceRespondent: [false],
      isExParte: [false],
      proceedings: ['', Validators.required],
      internalNotes: [''],
      nextHearingDate: [null],
      hearingTime: ['10:00'],
      isFinalHearing: [false],
    });
  }

  patchForm() {
    if (this.hearing?.proceedings) {
      this.hearingForm.patchValue({
        proceedings: this.hearing.proceedings,
        internalNotes: this.hearing.internalNotes,
      });
      // Logic to parse existing attendees if needed
    }
  }

  onFinalHearingChange() {
    const isFinal = this.hearingForm.get('isFinalHearing')?.value;
    if (isFinal) {
      this.hearingForm.get('nextHearingDate')?.disable();
      this.hearingForm.get('nextHearingDate')?.setValue(null);
    } else {
      this.hearingForm.get('nextHearingDate')?.enable();
    }
  }

  onSubmit() {
    if (this.hearingForm.invalid || !this.hearing) return;
    this.isSaving.set(true);

    const formValue = this.hearingForm.value;
    const attendees = [];
    if (formValue.attendancePetitioner) attendees.push('Petitioner');
    if (formValue.attendanceRespondent) attendees.push('Respondent');

    const request: UpdateHearingRequest = {
      hearingId: this.hearing.hearingId,
      proceedings: formValue.proceedings,
      internalNotes: formValue.internalNotes,
      nextHearingDate:
        formValue.isFinalHearing || !formValue.nextHearingDate
          ? undefined
          : new Date(formValue.nextHearingDate).toISOString(),
      nextHearingTime: formValue.hearingTime || '10:00',
      partiesAttended: attendees.join(', '),
      isFinalHearing: formValue.isFinalHearing,
      isExParte: formValue.isExParte,
      status: formValue.isFinalHearing ? 'DISPOSED' : 'CONDUCTED',
    };

    this.disputeService.updateHearing(request).subscribe({
      next: () => {
        this.isSaving.set(false);
        this.snackBar.open('Proceedings recorded successfully', 'Close', {
          duration: 3000,
        });
        // Ideally output an event to refresh or navigate back
        this.router.navigate(['/dashboard/dispute-monitoring/causelist']);
      },
      error: (err) => {
        this.isSaving.set(false);
        this.snackBar.open('Failed to save proceedings', 'Close', {
          duration: 3000,
        });
        console.error(err);
      },
    });
  }
}
