import { Component, Input, inject, signal, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatIconModule } from '@angular/material/icon';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import {
  DisputeHearing,
  DisputeMonitoringService,
  UpdateHearingRequest,
} from '../../../../../core/services/dispute-monitoring.service';

@Component({
  selector: 'app-hearing-notes-tab',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatIconModule,
    MatSnackBarModule,
  ],
  templateUrl: './hearing-notes-tab.component.html',
  styles: [],
})
export class HearingNotesTabComponent implements OnInit {
  @Input() hearing: DisputeHearing | null = null;

  notes = signal('');
  isSaving = signal(false);

  private disputeService = inject(DisputeMonitoringService);
  private snackBar = inject(MatSnackBar);

  ngOnInit() {
    if (this.hearing) {
      this.notes.set(this.hearing.internalNotes || '');
    }
  }

  saveNotes() {
    if (!this.hearing) return;

    this.isSaving.set(true);
    const request: UpdateHearingRequest = {
      hearingId: this.hearing.hearingId,
      internalNotes: this.notes(),
      status: this.hearing.status, // Maintain status
    };

    this.disputeService.updateHearing(request).subscribe({
      next: (updated) => {
        this.isSaving.set(false);
        this.snackBar.open('Internal notes saved successfully', 'Close', {
          duration: 3000,
        });
        // Update local state if needed
      },
      error: (err) => {
        console.error('Error saving notes', err);
        this.isSaving.set(false);
        this.snackBar.open('Failed to save notes', 'Close', { duration: 3000 });
      },
    });
  }
}
