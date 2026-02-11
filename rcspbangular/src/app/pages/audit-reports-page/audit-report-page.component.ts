import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators, FormArray, FormGroup } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';
import { AuthService } from '../../core/services/auth.service';
import { AuditQuestion } from '../../core/models/audit.models';
import { environment } from '../../../environments/environment';
import { catchError, forkJoin, of } from 'rxjs';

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

  // API Endpoints
  private readonly rcsBaseUrl = environment.rcsapiBaseUrl;
  // Points to the new Paged endpoint
  private readonly questionnaireApiUrl = `${this.rcsBaseUrl}/AuditReports/Questionnaire/paged`;

  // --- State Signals ---
  readonly auditId = signal<string>('');
  readonly currentStepIndex = signal<number>(0);
  readonly highestAccessibleStep = signal<number>(0); 
  readonly loading = signal<boolean>(true);
  readonly saving = signal<boolean>(false);
  readonly viewReady = signal<boolean>(false);

  // --- Pagination State (Matching your custom design) ---
  readonly currentPage = signal<number>(1);
  readonly pageSize = signal<number>(10);
  readonly totalCount = signal<number>(0); // Total items in DB
  
  // Computed helpers for the UI (Showing X-Y of Z)
  readonly totalPages = computed(() => Math.ceil(this.totalCount() / this.pageSize()));
  
  readonly pageStart = computed(() => {
    if (this.totalCount() === 0) return 0;
    return (this.currentPage() - 1) * this.pageSize() + 1;
  });

  readonly pageEnd = computed(() => {
    if (this.totalCount() === 0) return 0;
    return Math.min(this.currentPage() * this.pageSize(), this.totalCount());
  });

  // Local Cache: Stores answers for ALL pages so data isn't lost when navigating pages
  // Key: QuestionId, Value: Object { subKey: value }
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

  // Stores the *current page* of questions
  questions = signal<AuditQuestion[]>([]);

  readonly auditParasForm = this.fb.group({ paras: this.fb.array([]) });
  readonly attachmentsForm = this.fb.group({ files: this.fb.array([]) });

  ngOnInit() {
    const id = this.route.snapshot.paramMap.get('id');
    if (id) {
      this.auditId.set(id);
      this.initializeAuditFlow(id);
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
      attachmentTitle: [data?.attachmentTitle || '', Validators.required],
      fileUrl: [data?.fileUrl || ''], 
      fileName: [data?.fileName || ''] 
    });
    (this.attachmentsForm.get('files') as FormArray).push(fileGroup);
  }

  removeAttachment(index: number) {
    (this.attachmentsForm.get('files') as FormArray).removeAt(index);
  }

  // --- API HELPER: Fetch Page ---
  fetchQuestionnairePage(auditId: string, page: number, size: number) {
    // Matches backend: pageNumber, pageSize
    const url = `${this.questionnaireApiUrl}/${auditId}?pageNumber=${page}&pageSize=${size}`;
    return this.http.get<any>(url).pipe(
      catchError(err => {
        console.error('Paged load failed', err);
        return of({ items: [], totalCount: 0 });
      })
    );
  }

  // --- PAGINATION METHODS (Matching Custom HTML) ---
  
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
    
    // 1. Save state of current inputs before loading new ones
    this.cacheCurrentPageAnswers();

    // 2. Fetch new data
    this.fetchQuestionnairePage(this.auditId(), newPage, this.pageSize()).subscribe(data => {
      this.currentPage.set(newPage);
      this.totalCount.set(data.totalCount);
      
      this.processPagedData(data.items);
      this.loading.set(false);
    });
  }

  // --- MASTER INITIALIZATION FLOW ---
  async initializeAuditFlow(id: string) {
    this.loading.set(true);

    const masterData$ = this.http.get<any>(`${this.rcsBaseUrl}/AuditReports/${id}`).pipe(
      catchError(err => of(null))
    );

    // Initial fetch: Page 1
    const pagedQuestions$ = this.fetchQuestionnairePage(id, 1, this.pageSize());

    forkJoin({ master: masterData$, paged: pagedQuestions$ }).subscribe({
      next: (results) => {
        let maxStep = 0;
        const data = results.master;
        const pagedData = results.paged;

        // 1. Process Questionnaire (Page 1)
        if (pagedData) {
            this.totalCount.set(pagedData.totalCount);
            this.processPagedData(pagedData.items);
        }

        // 2. Hydrate & Calculate Progress
        if (data) {
          if (data.financials) { this.financialsForm.patchValue(data.financials); maxStep = 1; }
          if (data.loans) { this.loansForm.patchValue(data.loans); if (maxStep >= 1) maxStep = 2; }
          if (data.checklist) { this.checklistState.set(data.checklist); if (maxStep >= 2) maxStep = 3; }
          if (data.general) {
            this.generalForm.patchValue(data.general);
            if (data.general.isSocietyInLoss === true) { this.generalForm.get('lossReasons')?.enable(); }
            if (maxStep >= 3) maxStep = 4;
          }

          // Step 4: Questionnaire Check
          // Check if we have answers in the FIRST page (or cache).
          const hasSavedAnswers = this.questions().some((q: any) => 
             q.sub_questions.some((sq: any) => sq.value)
          );
          
          if (maxStep >= 4 && hasSavedAnswers) {
             maxStep = 5; 
          }

          // Step 5: Audit Paras
          if (data.auditParas && Array.isArray(data.auditParas)) {
             (this.auditParasForm.get('paras') as FormArray).clear();
             data.auditParas.forEach((para: any) => this.addPara(para));
             if (maxStep >= 5) maxStep = 6; 
          }

          // Step 6: Attachments
          if (data.attachments && Array.isArray(data.attachments)) {
             (this.attachmentsForm.get('files') as FormArray).clear();
             data.attachments.forEach((att: any) => this.addAttachment(att));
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

  // --- DATA PROCESSING (Merge Server Data + Local Cache) ---
  private processPagedData(items: any[]) {
    const mapped = items.map((dto: any) => {
      let parsedData: any = {};
      try { parsedData = JSON.parse(dto.questionJson); } catch { }
      
      const qId = dto.questionId;
      const cachedAnswer = this.localAnswerCache[qId];

      const subQuestions = (parsedData.sub_questions || []).map((sub: any) => {
        // Use cached value if it exists (user modified it), otherwise server value
        const cachedVal = cachedAnswer ? cachedAnswer[sub.key] : undefined;
        return {
          ...sub,
          value: cachedVal !== undefined ? cachedVal : (sub.value ?? '')
        };
      });

      return {
        question_id: qId,
        title: parsedData.title || 'Untitled',
        dbId: dto.questionId,
        sub_questions: subQuestions
      };
    });
    this.questions.set(mapped);
  }

  // --- CACHING HELPER ---
  private cacheCurrentPageAnswers() {
    const currentQs = this.questions();
    currentQs.forEach(q => {
      const answerMap: any = {};
      q.sub_questions.forEach((sq: any) => {
        answerMap[sq.key] = sq.value;
      });
      // Update global cache with current page state
      this.localAnswerCache[q.question_id] = answerMap;
    });
  }

  // --- NAVIGATION ---
  canNavigateToStep(index: number): boolean {

    if (index == 6) {
      return true;
    }

    if (index < this.currentStepIndex()) return true;
    return index <= this.highestAccessibleStep();
  }

  onStepClick(index: number) {
    if (this.canNavigateToStep(index)) this.currentStepIndex.set(index);
  }

  async goToNextStep() {
    const currentKey = this.currentStep();
    let isValid = true;

    if (currentKey === 'financials') isValid = this.financialsForm.valid;
    if (currentKey === 'loans') isValid = this.loansForm.valid;
    if (currentKey === 'general') isValid = this.generalForm.valid;
    if (currentKey === 'auditParas') isValid = this.auditParasForm.valid;
    if (currentKey === 'attachments') isValid = this.attachmentsForm.valid;

    if (!isValid) {
      alert('Please fill in all required fields before continuing.');
      this.financialsForm.markAllAsTouched();
      this.loansForm.markAllAsTouched();
      this.generalForm.markAllAsTouched();
      return;
    }

    await this.saveCurrentStep();
  }

  async saveCurrentStep() {
    this.saving.set(true);
    const currentKey = this.currentStep();
    const isFinalSubmission = currentKey === 'attachments';

    const stepData = this.getStepData(currentKey);
    const payload = {
      auditId: this.auditId(),
      status: isFinalSubmission ? 'AR_SUBMITTED' : 'DRAFT', 
      ...stepData
    };

    let endpoint = '';
    switch (currentKey) {
      case 'financials':     endpoint = 'AuditReports/Financials'; break;
      case 'loans':          endpoint = 'AuditReports/Loans'; break;
      case 'checklist':      endpoint = 'AuditReports/Checklist'; break;
      case 'general':        endpoint = 'AuditReports/General'; break;
      case 'questionnaire':  endpoint = 'AuditReports/Questionnaire'; break;
      case 'auditParas':     endpoint = 'AuditReports/AuditParas'; break;
      case 'attachments':    endpoint = 'AuditReports/Attachments'; break;
    }

    try {
      await this.http.post(`${this.rcsBaseUrl}/${endpoint}`, payload).toPromise();

      const nextIndex = this.currentStepIndex() + 1;
      if (nextIndex > this.highestAccessibleStep()) {
        this.highestAccessibleStep.set(nextIndex);
      }

      if (nextIndex < this.steps.length) {
        this.currentStepIndex.set(nextIndex);
        window.scrollTo({ top: 0, behavior: 'smooth' });
      } else {
        this.submitFinalReport();
      }

    } catch (err) {
      console.error(`Failed to save ${currentKey}`, err);
      alert('Failed to save progress. Please try again.');
    } finally {
      this.saving.set(false);
    }
  }

  goToPreviousStep() {
    if (this.currentStepIndex() > 0) {
      this.currentStepIndex.update(i => i - 1);
      window.scrollTo({ top: 0, behavior: 'smooth' });
    }
  }

  // --- HELPERS ---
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
      case 'checklist': return this.checklistState();
      case 'general': return this.generalForm.getRawValue();
      case 'questionnaire': 
        // 1. Ensure current page is cached so we don't lose the latest edits
        this.cacheCurrentPageAnswers();

        // 2. Convert ENTIRE cache (answers from all pages) to array for backend
        const answers = Object.keys(this.localAnswerCache).map(qId => {
            const valueMap = this.localAnswerCache[qId];
            const answerObj = {
                question_id: qId,
                sub_questions: Object.keys(valueMap).map(k => ({ key: k, value: valueMap[k] }))
            };
            return {
                questionId: qId,
                answerJson: JSON.stringify(answerObj)
            };
        });
        return { answers };

      case 'auditParas': return this.auditParasForm.getRawValue(); 
      case 'attachments': return this.attachmentsForm.getRawValue();
      default: return {};
    }
  }

  submitFinalReport() {
    console.log('Final Submission Complete!');
    this.router.navigate(['/dashboard/audit/reports']);
  }
}