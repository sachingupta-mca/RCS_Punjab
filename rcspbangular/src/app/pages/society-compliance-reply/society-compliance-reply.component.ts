import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule, FormBuilder, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';

@Component({
  selector: 'app-society-compliance-reply',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, PortalShellComponent],
  templateUrl: './society-compliance-reply.component.html',
})
export class SocietyComplianceReplyComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private fb = inject(FormBuilder);

  paraDetails = signal<any>(null);
  saving = signal(false);
  
  selectedFile: File | null = null;
  fileError = '';

  replyForm = this.fb.group({
    description: ['', [Validators.required, Validators.minLength(10)]]
  });

  ngOnInit() {
    const paraId = this.route.snapshot.paramMap.get('paraId');
    this.loadParaDetails(paraId);
  }

  loadParaDetails(id: string | null) {
    // Mock Data based on ID
    setTimeout(() => {
        this.paraDetails.set({
            paraNumber: '1',
            title: 'Unaccounted Cash Withdrawal',
            description: 'Cash withdrawal of Rs 50,000 on 12-Jan-2025 not recorded in cash book. No voucher found in the daily docket.',
            amount: 50000
        });
    }, 200);
  }

  onFileSelected(event: any) {
    const file = event.target.files[0];
    this.fileError = '';
    
    if (file) {
        if (file.type !== 'application/pdf') {
            this.fileError = 'Only PDF files are allowed.';
            this.selectedFile = null;
            return;
        }
        if (file.size > 5 * 1024 * 1024) { // 5MB limit
            this.fileError = 'File size must be less than 5MB.';
            this.selectedFile = null;
            return;
        }
        this.selectedFile = file;
    }
  }

  submitReply() {
    if (this.replyForm.invalid || !this.selectedFile) return;

    this.saving.set(true);
    
    const payload = {
        description: this.replyForm.value.description,
        fileName: this.selectedFile.name
    };

    console.log('Submitting Reply:', payload);

    // Mock API Call
    setTimeout(() => {
        this.saving.set(false);
        alert('Reply submitted successfully!');
        this.navigateBack();
    }, 1500);
  }

  navigateBack() {
    this.router.navigate(['/dashboard/society/compliance']);
  }
}