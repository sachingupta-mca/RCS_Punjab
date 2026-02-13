import { Component, Inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import {
  FormBuilder,
  FormGroup,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import {
  MAT_DIALOG_DATA,
  MatDialogModule,
  MatDialogRef,
} from '@angular/material/dialog';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatSelectModule } from '@angular/material/select';
import { MatIconModule } from '@angular/material/icon';
import { MatNativeDateModule } from '@angular/material/core';
import {
  DisputeHearing,
  DisputeMonitoringService,
  UpdateHearingRequest,
} from '../../../../core/services/dispute-monitoring.service';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';

export interface ConductHearingData {
  hearing: DisputeHearing;
  caseNumber: string;
  petitionerName: string;
  respondentName: string;
}

@Component({
  selector: 'app-conduct-hearing-popup',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    MatDialogModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatDatepickerModule,
    MatCheckboxModule,
    MatSelectModule,
    MatIconModule,
    MatNativeDateModule,
    MatSnackBarModule,
  ],
  templateUrl: './conduct-hearing-popup.component.html',
  styleUrls: ['./conduct-hearing-popup.component.scss'],
})
export class ConductHearingPopupComponent implements OnInit {
  hearingForm: FormGroup;
  isSaving = false;
  minDate = new Date(); // Next hearing date cannot be in the past

  constructor(
    private fb: FormBuilder,
    @Inject(MatDialogRef)
    private dialogRef: MatDialogRef<ConductHearingPopupComponent>,
    @Inject(MAT_DIALOG_DATA) public data: ConductHearingData,
    private disputeService: DisputeMonitoringService,
    private snackBar: MatSnackBar,
  ) {
    this.hearingForm = this.fb.group({
      attendancePetitioner: [false],
      attendanceRespondent: [false],
      isExParte: [false],
      proceedings: ['', Validators.required],
      internalNotes: [''], // Optional
      nextHearingDate: [null],
      hearingTime: ['10:00'], // Default time
      isFinalHearing: [false],
      // Future: Final Order File, etc.
    });
  }

  ngOnInit(): void {
    // Populate form if hearing already has some data (e.g. if editing a conducted hearing)
    // For now, we assume we are conducting a scheduled hearing.
    if (this.data.hearing.proceedings) {
      this.hearingForm.patchValue({
        proceedings: this.data.hearing.proceedings,
        internalNotes: this.data.hearing.internalNotes,
        // Parsing attendance would require structured storage,
        // for now we start fresh or need parsing logic if we want to support re-edit
      });
    }
  }

  onAttendanceChange() {
    const petPresent = this.hearingForm.get('attendancePetitioner')?.value;
    const respPresent = this.hearingForm.get('attendanceRespondent')?.value;

    // Auto-suggest Ex-parte if Respondent is absent?
    // Rule says "if a party is absent... option to Proceed Ex-parte".
    // We let the user decide manually.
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
    if (this.hearingForm.invalid) {
      return;
    }

    this.isSaving = true;
    const formValue = this.hearingForm.value;

    // Construct PartiesAttended string
    const attendees = [];
    if (formValue.attendancePetitioner) attendees.push('Petitioner');
    if (formValue.attendanceRespondent) attendees.push('Respondent');
    const partiesAttended = attendees.join(', ');

    const request: UpdateHearingRequest = {
      hearingId: this.data.hearing.hearingId,
      proceedings: formValue.proceedings,
      internalNotes: formValue.internalNotes,
      nextHearingDate: formValue.isFinalHearing
        ? undefined
        : formValue.nextHearingDate
          ? new Date(formValue.nextHearingDate).toISOString()
          : undefined,
      partiesAttended: partiesAttended,
      isFinalHearing: formValue.isFinalHearing,
      isExParte: formValue.isExParte,
      status: formValue.isFinalHearing ? 'DISPOSED' : 'CONDUCTED', // Or maintain 'CONDUCTED' and let backend handle status based on isFinalHearing
      // Actually backend keys off IsFinalHearing to set case status. Hearing status should probably be CONDUCTED.
      // But if it's final, maybe the hearing itself is "DISPOSED"?
      // Let's stick to 'CONDUCTED' for the hearing itself, unless it's the final one, then maybe 'DECIDED'?
      // The requirement says: "Setting the status to DISPOSED makes the case read-only".
      // Let's send 'CONDUCTED' generally, unless we want to mark the hearing explicitly.
      // Actually `UpdateHearingDto` requires status.
    };

    // If needed, we can also update time if allowed

    this.disputeService.updateHearing(request).subscribe({
      next: () => {
        this.isSaving = false;
        this.snackBar.open('Hearing conducted successfully', 'Close', {
          duration: 3000,
        });
        this.dialogRef.close(true);
      },
      error: (err) => {
        this.isSaving = false;
        console.error('Error updating hearing', err);
        this.snackBar.open('Failed to save hearing details', 'Close', {
          duration: 3000,
        });
      },
    });
  }

  onCancel() {
    this.dialogRef.close(false);
  }
}
