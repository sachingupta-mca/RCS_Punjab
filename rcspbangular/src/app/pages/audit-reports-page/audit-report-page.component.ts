import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators, FormArray, FormGroup } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';
import { AuthService } from '../../core/services/auth.service';
import { AuditQuestion } from '../../core/models/audit.models';
import { environment } from '../../../environments/environment';
import { catchError, forkJoin, of, tap, lastValueFrom } from 'rxjs';

export interface WizardStep {
  key: string;
  title: string;
  caption: string;
}

@Component({
  selector: 'app-audit-report-page',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, PortalShellComponent],
  templateUrl: './audit-report-page.component.html',
  styleUrl: './audit-report-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AuditReportPageComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private fb = inject(FormBuilder);
  private http = inject(HttpClient);
  private router = inject(Router);

  // --- API Endpoints ---
  private readonly rcsBaseUrl = environment.rcsapiBaseUrl;
  private readonly questionnaireApiUrl = `${this.rcsBaseUrl}/AuditReports/Questionnaire/paged`;
  private readonly auditParasApiUrl = `${this.rcsBaseUrl}/AuditReports/AuditParas`;

  // --- State Signals ---
  readonly auditId = signal<string>('');
  readonly currentStepIndex = signal<number>(0);
  readonly highestAccessibleStep = signal<number>(0); 
  readonly loading = signal<boolean>(true);
  readonly saving = signal<boolean>(false);
  readonly viewReady = signal<boolean>(false);

  // --- Pagination State ---
  readonly currentPage = signal<number>(1);
  readonly pageSize = signal<number>(10);
  readonly totalCount = signal<number>(0); 
  
  readonly totalPages = computed(() => Math.ceil(this.totalCount() / this.pageSize()));
  readonly pageStart = computed(() => this.totalCount() === 0 ? 0 : (this.currentPage() - 1) * this.pageSize() + 1);
  readonly pageEnd = computed(() => this.totalCount() === 0 ? 0 : Math.min(this.currentPage() * this.pageSize(), this.totalCount()));

  private localAnswerCache: Record<string, any> = {}; 

  // --- Stepper Configuration ---
  readonly steps: WizardStep[] = [
    { key: 'financials', title: 'Financial Metrics', caption: 'Profit, Loss & Balances' },
    { key: 'loans', title: 'Loans & Advances', caption: 'Outstanding & Overdue Details' },
    { key: 'checklist', title: 'Compliance Checklist', caption: 'Mandatory Audit Checks' },
    { key: 'general', title: 'General Observations', caption: 'Remarks & Grading' },
    { key: 'questionnaire', title: 'Detailed Questionnaire', caption: 'Standard 94 Questions' },
    { key: 'auditParas', title: 'Audit Paras', caption: 'Observations & Irregularities' },
    { key: 'attachments', title: 'Attachments', caption: 'Supporting Documents' }
  ];

  readonly currentStep = computed(() => this.steps[this.currentStepIndex()].key);

  // --- Attachment Options ---
  readonly attachmentTypes = [
    { value: 'Financial Metrics', label: 'Financial Metrics' },
    { value: 'Loans & Advances', label: 'Loans & Advances' },
    { value: 'Compliance Checklist', label: 'Compliance Checklist' },
    { value: 'General Observations', label: 'General Observations' },
    { value: 'Detailed Questionnaire', label: 'Detailed Questionnaire' },
    { value: 'Audit Paras', label: 'Audit Paras' }
  ];

  // --- FORMS ---
  readonly financialsForm = this.fb.group({
    netProfit: [null, Validators.required],  
    cashBalance: [null, Validators.required], 
    previousLosses: [null],
    areTheyNonEarning: [false],
    fertilizerAccount: [null],
    stockFertilizerBalance: [null],
    advancesOutstanding: [null],
    cashCreditFertilizerBalance: [null],
    salesDuringAuditPeriod: [null],
    cashCreditFertilizerReturn: [null],
    interestPaidFertilizer: [null], 
    grossProfitFertilizer: [null],
    expensesFertilizerLabor: [null],
    differenceParaAmt: [null],
  });

  readonly loansForm = this.fb.group({
    shortTerm: [null],
    cattleFeed: [null],
    ec: [null],
    mt: [null],
    cbLoanPayable: [null],
    membersLoanReceivable: [null],
    interestPaidLoan: [null],
    recoveryInterestLoan: [null],
    badDebts: [null]
  });

  readonly checklistState = signal<Record<string, boolean>>({});
  readonly checklistItems = [
    { key: 'verifiedAccountsList', label: 'Has the list of verified accounts been attached?' },
    { key: 'interestCheckedList', label: 'Has the list of interest checked been attached?' },
    { key: 'recoverableLoansList', label: 'Has the list of recoverable loans been attached?' },
    { key: 'recoverableInterestList', label: 'Has the list of recoverable interest on loans been attached?' }
  ];

  readonly generalForm = this.fb.group({
    physicalVerification: ['', Validators.required],
    schemeRuralWorldBank: [false, Validators.required],
    outstandingMarginalMoney: [{ value: '', disabled: false }],
    outstandingCashCreditEc: [null],
    closingStockEc: [null],
    isSocietyInLoss: [false],
    lossReasons: [''],
    isSocietyInProfit: [false],
    otherRemarks: ['']
  });

  questions = signal<AuditQuestion[]>([]);

  readonly auditParasForm = this.fb.group({ paras: this.fb.array([]) });
  readonly attachmentsForm = this.fb.group({ files: this.fb.array([]) });

  ngOnInit() {
    // 1. Try standard 'id'
    let id = this.route.snapshot.paramMap.get('id');
    
    // 2. Fallback to 'auditId' if needed
    if (!id) {
        id = this.route.snapshot.paramMap.get('auditId');
    }

    if (id) {
      this.auditId.set(id);
      this.initializeAuditFlow(id);
    } else {
        console.error("No Audit ID found in route parameters");
    }
  }

  // --- DYNAMIC FORM GETTERS ---
  get paraControls() {
    return (this.auditParasForm.get('paras') as FormArray).controls as FormGroup[];
  }

  get attachmentControls() {
    return (this.attachmentsForm.get('files') as FormArray).controls as FormGroup[];
  }

  // --- ADD/REMOVE LOGIC ---
  addPara(data?: any) {
    const paraGroup = this.fb.group({
      paraTitle: [data?.paraTitle || '', Validators.required],
      paraDescription: [data?.paraDescription || '', Validators.required],
      amountInvolved: [data?.amountInvolved || null]
    });
    (this.auditParasForm.get('paras') as FormArray).push(paraGroup);
  }

  removePara(index: number) {
    (this.auditParasForm.get('paras') as FormArray).removeAt(index);
  }

  addAttachment(data?: any) {
    const fileGroup = this.fb.group({
      attachmentType: [data?.attachmentType || '', Validators.required], 
      attachmentTitle: [data?.attachmentTitle || '', Validators.required],
      attachmentDescription: [data?.attachmentDescription || ''], 
      fileUrl: [data?.fileUrl || ''], 
      fileName: [data?.fileName || ''],
      documentId: [data?.documentId || null],
      rawFile: [null] // Stores the binary file locally
    });
    (this.attachmentsForm.get('files') as FormArray).push(fileGroup);
  }

  removeAttachment(index: number) {
    (this.attachmentsForm.get('files') as FormArray).removeAt(index);
  }

  // --- FILE SELECTION (Local Only) ---
  onFileSelected(event: any, index: number) {
    const file = event.target.files[0];
    if (!file) return;

    const group = this.attachmentControls[index];
    
    // Just update local form state - NO API CALL yet
    group.patchValue({
        fileName: file.name,
        rawFile: file 
    });
    
    // Reset input so change event fires again if needed
    event.target.value = '';
  }

  getDownloadUrl(documentId: string): string {
    if (!documentId) return 'javascript:void(0)';
    return `${this.rcsBaseUrl}/AuditReports/attachments/${documentId}/view`;
  }

  // --- PAGINATION & INIT LOGIC ---
  fetchQuestionnairePage(auditId: string, page: number, size: number) {
    const url = `${this.questionnaireApiUrl}/${auditId}?pageNumber=${page}&pageSize=${size}`;
    return this.http.get<any>(url).pipe(
      catchError(err => {
        console.error('Paged load failed', err);
        return of({ items: [], totalCount: 0 });
      })
    );
  }

  nextPage() {
    if (this.currentPage() < this.totalPages()) {
      this.changePage(this.currentPage() + 1);
    }
  }

  previousPage() {
    if (this.currentPage() > 1) {
      this.changePage(this.currentPage() - 1);
    }
  }

  changePage(newPage: number) {
    this.loading.set(true);
    this.cacheCurrentPageAnswers();
    this.fetchQuestionnairePage(this.auditId(), newPage, this.pageSize()).subscribe(data => {
      this.currentPage.set(newPage);
      this.totalCount.set(data.totalCount);
      this.processPagedData(data.items);
      this.loading.set(false);
    });
  }

  async initializeAuditFlow(id: string) {
    this.loading.set(true);

    const masterData$ = this.http.get<any>(`${this.rcsBaseUrl}/AuditReports/${id}`).pipe(catchError(err => of(null)));
    const pagedQuestions$ = this.fetchQuestionnairePage(id, 1, this.pageSize());
    const auditParas$ = this.http.get<any[]>(`${this.auditParasApiUrl}/${id}`).pipe(catchError(err => of([])));
    const attachments$ = this.http.get<any[]>(`${this.rcsBaseUrl}/AuditReports/${id}/attachments`).pipe(catchError(err => of([])));

    forkJoin({ 
      master: masterData$, 
      paged: pagedQuestions$,
      paras: auditParas$,
      docs: attachments$ 
    }).subscribe({
      next: (results) => {
        let maxStep = 0;
        const data = results.master;
        const pagedData = results.paged;
        const parasData = results.paras;
        const docsData = results.docs;

        if (pagedData) {
            this.totalCount.set(pagedData.totalCount);
            this.processPagedData(pagedData.items);
        }

        if (data) {
          if (data.financials) { this.financialsForm.patchValue(data.financials); maxStep = 1; }
          if (data.loans) { this.loansForm.patchValue(data.loans); if (maxStep >= 1) maxStep = 2; }
          
          if (data.checklist) { 
            // Fix checklist init
            const cleanChecklist = { ...data.checklist };
            this.checklistState.set(cleanChecklist); 
            if (maxStep >= 2) maxStep = 3; 
          }

          if (data.general) {
            this.generalForm.patchValue(data.general);
            if (data.general.isSocietyInLoss === true) { this.generalForm.get('lossReasons')?.enable(); }
            if (maxStep >= 3) maxStep = 4;
          }

          const hasSavedAnswers = this.questions().some((q: any) => q.sub_questions.some((sq: any) => sq.value));
          if (maxStep >= 4 && hasSavedAnswers) { maxStep = 5; }

          if (parasData && Array.isArray(parasData) && parasData.length > 0) {
             (this.auditParasForm.get('paras') as FormArray).clear();
             parasData.forEach((para: any) => this.addPara(para));
             if (maxStep >= 5) maxStep = 6; 
          }

          if (docsData && Array.isArray(docsData) && docsData.length > 0) {
             (this.attachmentsForm.get('files') as FormArray).clear();
             docsData.forEach((doc: any) => this.addAttachment(doc));
          }
        }

        this.highestAccessibleStep.set(maxStep);
        this.currentStepIndex.set(maxStep);
        this.viewReady.set(true);
        this.loading.set(false);
      },
      error: (err) => {
        console.error('Initialization error', err);
        this.loading.set(false);
      }
    });
  }

  private processPagedData(items: any[]) {
    const mapped = items.map((dto: any) => {
      let parsedData: any = {};
      try { parsedData = JSON.parse(dto.questionJson); } catch { }
      const qId = dto.questionId;
      const cachedAnswer = this.localAnswerCache[qId];
      const subQuestions = (parsedData.sub_questions || []).map((sub: any) => {
        const cachedVal = cachedAnswer ? cachedAnswer[sub.key] : undefined;
        return { ...sub, value: cachedVal !== undefined ? cachedVal : (sub.value ?? '') };
      });
      return { question_id: qId, title: parsedData.title || 'Untitled', dbId: dto.questionId, sub_questions: subQuestions };
    });
    this.questions.set(mapped);
  }

  private cacheCurrentPageAnswers() {
    this.questions().forEach(q => {
      const answerMap: any = {};
      q.sub_questions.forEach((sq: any) => answerMap[sq.key] = sq.value);
      this.localAnswerCache[q.question_id] = answerMap;
    });
  }

  canNavigateToStep(index: number): boolean {
    if (index < this.currentStepIndex()) return true;
    return index <= this.highestAccessibleStep();
  }

  onStepClick(index: number) {
    if (this.canNavigateToStep(index)) this.currentStepIndex.set(index);
  }

  // --- SAVE AS DRAFT ---
  async saveAsDraft() {
    const currentKey = this.currentStep();
    // Validate even for draft (or you can relax this)
    if (this.isStepInvalid(currentKey)) {
      alert('Please fill in required fields to save draft.');
      return; 
    }
    // Save without advancing
    await this.saveCurrentStep(false);
  }

  // --- SAVE AND CONTINUE ---
  async goToNextStep() {
    const currentKey = this.currentStep();
    if (this.isStepInvalid(currentKey)) {
      alert('Please fill in all required fields before continuing.');
      this.markStepTouched(currentKey);
      return;
    }
    // Save and advance
    await this.saveCurrentStep(true);
  }

  private isStepInvalid(stepKey: string): boolean {
    if (stepKey === 'financials') return this.financialsForm.invalid;
    if (stepKey === 'loans') return this.loansForm.invalid;
    if (stepKey === 'general') return this.generalForm.invalid;
    if (stepKey === 'auditParas') return this.auditParasForm.invalid;
    if (stepKey === 'attachments') return this.attachmentsForm.invalid;
    return false;
  }

  private markStepTouched(stepKey: string) {
    if (stepKey === 'financials') this.financialsForm.markAllAsTouched();
    if (stepKey === 'loans') this.loansForm.markAllAsTouched();
    if (stepKey === 'general') this.generalForm.markAllAsTouched();
  }

  // --- REFACTORED SAVE LOGIC ---
  async saveCurrentStep(advanceStep: boolean) {
    // 1. Safeguard against empty ID
    const currentId = this.auditId();
    if (!currentId || currentId === '00000000-0000-0000-0000-000000000000') {
      console.error('Critical Error: Audit ID is missing or invalid.');
      alert('Audit ID is missing. Please reload.');
      return;
    }

    this.saving.set(true);
    const currentKey = this.currentStep();

    // 2. Attachments handled separately
    if (currentKey === 'attachments') {
        await this.submitBulkAttachments(advanceStep);
        return;
    }

    // 3. Prepare payload - FIXED ORDERING
    const stepData = this.getStepData(currentKey);
    
    const payload = {
      ...stepData,             // <--- 1. Spread data first (risky data)
      auditId: currentId,      // <--- 2. Overwrite with explicit ID (safe data)
      status: 'DRAFT'          // <--- 3. Explicit status
    };

    let endpoint = '';
    switch (currentKey) {
      case 'financials':     endpoint = 'AuditReports/Financials'; break;
      case 'loans':          endpoint = 'AuditReports/Loans'; break;
      case 'checklist':      endpoint = 'AuditReports/Checklist'; break;
      case 'general':        endpoint = 'AuditReports/General'; break;
      case 'questionnaire':  endpoint = 'AuditReports/Questionnaire'; break;
      case 'auditParas':     endpoint = 'AuditReports/AuditParas'; break;
    }

    try {
      await this.http.post(`${this.rcsBaseUrl}/${endpoint}`, payload).toPromise();

      if (advanceStep) {
        // Move Forward
        const nextIndex = this.currentStepIndex() + 1;
        if (nextIndex > this.highestAccessibleStep()) {
          this.highestAccessibleStep.set(nextIndex);
        }
        if (nextIndex < this.steps.length) {
          this.currentStepIndex.set(nextIndex);
          window.scrollTo({ top: 0, behavior: 'smooth' });
        }
      } else {
        // Stay Put
        alert('Draft saved successfully.');
        this.saving.set(false);
      }

    } catch (err) {
      console.error(`Failed to save ${currentKey}`, err);
      alert('Failed to save progress. Please try again.');
      this.saving.set(false); 
    } finally {
        if (advanceStep) {
            this.saving.set(false);
        }
    }
  }

  async submitBulkAttachments(advanceStep: boolean) {
    const rows = this.attachmentsForm.getRawValue().files as any[]; 
    const formData = new FormData();
    const metaList: any[] = [];
    let fileCount = 0;

    for (let i = 0; i < rows.length; i++) {
        const row = rows[i];
        if (row.rawFile instanceof File) {
            formData.append('files', row.rawFile);
            metaList.push({
                attachmentType: row.attachmentType,
                attachmentTitle: row.attachmentTitle,
                attachmentDescription: row.attachmentDescription
            });
            fileCount++;
        }
    }

    // Handle case with no new files
    if (rows.length > 0 && fileCount === 0) {
        if (advanceStep) {
             this.submitFinalReport();
        } else {
             alert("No new files to save as draft.");
             this.saving.set(false);
        }
        return;
    }

    formData.append('metadataJson', JSON.stringify(metaList));
    const statusToSend = advanceStep ? 'SUBMITTED' : 'DRAFT';
    formData.append('status', statusToSend);

    try {
        const url = `${this.rcsBaseUrl}/AuditReports/${this.auditId()}/attachments`;
        await lastValueFrom(this.http.post(url, formData));
        
        if (advanceStep) {
            this.submitFinalReport();
        } else {
            alert('Attachments saved as draft.');
            this.saving.set(false);
        }
    } catch (err) {
        console.error('Bulk upload failed', err);
        alert('Upload failed. Please try again.');
        this.saving.set(false);
    }
  }

  goToPreviousStep() {
    if (this.currentStepIndex() > 0) {
      this.currentStepIndex.update(i => i - 1);
      window.scrollTo({ top: 0, behavior: 'smooth' });
    }
  }

  updateChecklist(key: string, value: boolean) {
    this.checklistState.update(current => ({ ...current, [key]: value }));
  }

  updateQuestionValue(qId: string, subKey: string, event: any) {
    const val = event.target.value;
    this.questions.update(currentQuestions => 
      currentQuestions.map(q => {
        if (q.question_id !== qId) return q;
        return {
          ...q,
          sub_questions: q.sub_questions.map(sub => 
            sub.key === subKey ? { ...sub, value: val } : sub
          )
        };
      })
    );
  }

  private getStepData(stepKey: string): any {
    switch (stepKey) {
      case 'financials': return this.financialsForm.getRawValue();
      case 'loans': return this.loansForm.getRawValue();
      case 'general': return this.generalForm.getRawValue();
      case 'auditParas': return { paras: this.auditParasForm.getRawValue().paras }; 
      
      case 'checklist': 
        // Create copy and remove 'auditId' if it exists to be safe
        const cleanState = { ...this.checklistState() };
        if ('auditId' in cleanState) delete (cleanState as any).auditId;
        if ('id' in cleanState) delete (cleanState as any).id;
        return cleanState;

      case 'questionnaire': 
        this.cacheCurrentPageAnswers();
        const answers = Object.keys(this.localAnswerCache).map(qId => {
            const valueMap = this.localAnswerCache[qId];
            const answerObj = {
                question_id: qId,
                sub_questions: Object.keys(valueMap).map(k => ({ key: k, value: valueMap[k] }))
            };
            return { questionId: qId, answerJson: JSON.stringify(answerObj) };
        });
        return { answers };

      default: return {};
    }
  }

  submitFinalReport() {
    console.log('Final Submission Complete!');
    this.router.navigate(['/dashboard/audit/reports']);
  }
}