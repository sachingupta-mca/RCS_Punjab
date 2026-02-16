import {
  Component,
  Input,
  inject,
  signal,
  OnChanges,
  SimpleChanges,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { DisputeCaseService } from '../../../../../core/services/dispute-case.service';

@Component({
  selector: 'app-hearing-files-tab',
  standalone: true,
  imports: [CommonModule, MatTableModule, MatButtonModule, MatIconModule],
  templateUrl: './hearing-files-tab.component.html',
  styles: [],
})
export class HearingFilesTabComponent implements OnChanges {
  @Input() caseId: string | null = null;

  documents = signal<any[]>([]);
  isLoading = signal(false);
  displayedColumns = ['name', 'type', 'status', 'actions'];

  private disputeService = inject(DisputeCaseService);

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['caseId'] && this.caseId) {
      this.loadDocuments(this.caseId);
    }
  }

  loadDocuments(caseId: string) {
    this.isLoading.set(true);
    this.disputeService.getDocuments(caseId).subscribe({
      next: (docs) => {
        this.documents.set(docs || []);
        this.isLoading.set(false);
      },
      error: (err) => {
        console.error('Error loading documents', err);
        this.isLoading.set(false);
      },
    });
  }

  downloadDocument(doc: any) {
    // Implement download logic or open in new tab
    if (doc.url) {
      window.open(doc.url, '_blank');
    }
  }
}
