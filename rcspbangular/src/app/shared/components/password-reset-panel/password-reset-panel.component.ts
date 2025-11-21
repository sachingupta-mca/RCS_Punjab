import {
  ChangeDetectionStrategy,
  Component,
  EventEmitter,
  Input,
  Output,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormGroup, ReactiveFormsModule } from '@angular/forms';

@Component({
  selector: 'app-password-reset-panel',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './password-reset-panel.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PasswordResetPanelComponent {
  @Input() form!: FormGroup;
  @Input() submitting = false;
  @Input() statusMessage = '';
  @Input() errorMessage = '';
  @Input() containerClass =
    'rounded-2xl border border-slate-200 bg-white px-6 py-5';
  @Input() submitLabel = 'Update Password';
  @Input() submittingLabel = 'Updating...';
  @Input() cancelLabel = 'Cancel';

  @Output() submitReset = new EventEmitter<void>();
  @Output() cancel = new EventEmitter<void>();

  handleSubmit(): void {
    this.submitReset.emit();
  }

  handleCancel(): void {
    this.cancel.emit();
  }
}
