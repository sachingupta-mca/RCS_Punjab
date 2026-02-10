import { HttpClient } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { PortalShellComponent } from '../../shared/components/portal-shell/portal-shell.component';
import { AuthService } from '../../core/services/auth.service';
import { AuditQuestion, AuditQuestionnaireDto } from '../../core/models/audit.models';
import { environment } from '../../../environments/environment';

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
  styleUrl: './audit-report-page.component.scss', // Linked the SCSS file here
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AuditReportPageComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private fb = inject(FormBuilder);
  private authService = inject(AuthService);
  private http = inject(HttpClient);

  private readonly auditSocietyQuestionnaireBaseUrl = `${environment.rcsapiBaseUrl}/AuditSocietyQuestionnaire`;

  // --- State Signals ---
  readonly auditId = signal<string>('');
  readonly currentStepIndex = signal<number>(0);
  readonly loading = signal<boolean>(true);
  readonly saving = signal<boolean>(false);
  
  // Controls when the Portal Shell renders to prevent Auth race conditions
  readonly viewReady = signal<boolean>(false);

  // --- Stepper Configuration ---
  readonly steps: WizardStep[] = [
    { key: 'financials', title: 'Financial Metrics', caption: 'Profit, Loss & Balances' },
    { key: 'loans', title: 'Loans & Advances', caption: 'Outstanding & Overdue Details' },
    { key: 'checklist', title: 'Compliance Checklist', caption: 'Mandatory Audit Checks' },
    { key: 'general', title: 'General Observations', caption: 'Remarks & Grading' },
    { key: 'questionnaire', title: 'Detailed Questionnaire', caption: 'Standard 94 Questions' }
  ];

  readonly currentStep = computed(() => this.steps[this.currentStepIndex()].key);

  // --- STEP 1: Financials Form ---
  readonly financialsForm = this.fb.group({
    NetProfit: [null, Validators.required],
    CashBalance: [null, Validators.required],
    PreviousLosses: [null],
    AreTheyNonEarning: [false],
    
    // Fertilizer Section
    FertilizerAccount: [null],
    StockFertilizerBalance: [null],
    AdvancesOutstanding: [null],
    CashCreditFertilizerBalance: [null],
    SalesDuringAuditPeriod: [null],
    CashCreditFertilizerReturn: [null],
    InterestPaidFertilizer: [null], // Fixed naming
    GrossProfitFertilizer: [null],
    ExpensesFertilizerLabor: [null],
    DifferenceParaAmt: [null],
  });

  // --- STEP 2: Loans & Advances Form ---
  readonly loansForm = this.fb.group({
    ShortTerm: [null],
    CattleFeed: [null],
    Ec: [null],
    Mt: [null],
    CbLoanPayable: [null],
    MembersLoanReceivable: [null],
    InterestPaidLoan: [null],
    RecoveryInterestLoan: [null],
    BadDebts: [null]
  });

  // --- STEP 3: Compliance Checklist ---
  readonly checklistState = signal<Record<string, boolean>>({});
  
  readonly checklistItems = [
    { key: 'VerifiedAccountsList', label: 'Has the list of verified accounts been attached?' },
    { key: 'InterestCheckedList', label: 'Has the list of interest checked been attached?' },
    { key: 'RecoverableLoansList', label: 'Has the list of recoverable loans been attached?' },
    { key: 'RecoverableInterestList', label: 'Has the list of recoverable interest on loans been attached?' }
  ];

  // --- STEP 4: General Observations Form ---
  readonly generalForm = this.fb.group({
    PhysicalVerification: ['', Validators.required],
    SchemeRuralWorldBank: [false, Validators.required],
    OutstandingMarginalMoney: [{ value: 'Nil', disabled: true }],
    OutstandingCashCreditEc: [null],
    ClosingStockEc: [null],
    IsSocietyInLoss: [false],
    LossReasons: [''],
    IsSocietyInProfit: [false],
    OtherRemarks: ['']
  });

  // --- STEP 5: Dynamic Questionnaire State ---
  questions = signal<AuditQuestion[]>([]);
  isLoading = signal<boolean>(false);

  ngOnInit() {
    const id = this.route.snapshot.paramMap.get('id');
    if (id) {
      this.auditId.set(id);
      this.loadQuestionnaire(id);
    }

    // Wait for Auth to settle
    setTimeout(() => {
      this.viewReady.set(true); 
      this.loading.set(false);
    }, 500); 
  }

  // --- Logic for Step 3 (Checklist) ---
  updateChecklist(key: string, value: boolean) {
    this.checklistState.update(current => ({
      ...current,
      [key]: value
    }));
  }

  // --- Logic for Step 5 (Questionnaire) ---
  async loadQuestionnaire(auditId: string) {
    this.isLoading.set(true);
    
    try {
      console.log(`${this.auditSocietyQuestionnaireBaseUrl}/${auditId}`);
      this.http.get<AuditQuestionnaireDto[]>(`${this.auditSocietyQuestionnaireBaseUrl}/${auditId}`)
        .subscribe({
          next: (response) => {
            const mappedQuestions = response.map(dto => {
              const q = dto.question;
              return {
                ...q,
                // SAVE THE DB ID HERE!
                // We attach the outer DTO 'id' to the inner question object
                dbId: dto.id, 
                
                sub_questions: q.sub_questions.map(sub => ({
                  ...sub,
                  value: sub.value ?? '' 
                }))
              };
            });
            
            this.questions.set(mappedQuestions);
            this.isLoading.set(false);
          }
      });

    } catch (error) {
      console.error('Unexpected error loading questionnaire', error);
      this.isLoading.set(false);
    }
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

  // --- SAVE & NAVIGATION LOGIC ---

  async goToNextStep() {
    // 1. Determine which form/data is active
    const currentKey = this.currentStep();
    let isValid = true;

    if (currentKey === 'financials') isValid = this.financialsForm.valid;
    if (currentKey === 'loans') isValid = this.loansForm.valid;
    if (currentKey === 'general') isValid = this.generalForm.valid;
    // Checklist & Questionnaire are always "valid" in terms of saving drafts

    if (!isValid) {
      alert('Please fill in all required fields before continuing.');
      this.financialsForm.markAllAsTouched(); // Trigger UI errors
      this.loansForm.markAllAsTouched();
      this.generalForm.markAllAsTouched();
      return;
    }

    // 2. Trigger Save
    await this.saveCurrentStep();
  }

  async saveCurrentStep() {
    this.saving.set(true);
    const currentKey = this.currentStep();
    const isFinalSubmission = currentKey === 'questionnaire'; // Step 5

    // 1. Get the Specific Data for this Step
    const stepData = this.getStepData(currentKey);

    // 2. Construct the Payload
    // Note: We include auditId and status in every payload so the backend knows context
    const payload = {
      auditId: this.auditId(),
      status: isFinalSubmission ? 'SUBMITTED' : 'DRAFT', 
      ...stepData // Spread the form data directly into the root of the payload
    };

    // 3. Select the Correct API Endpoint
    let endpoint = '';
    switch (currentKey) {
      case 'financials':     endpoint = 'AuditReports/Financials'; break;
      case 'loans':          endpoint = 'AuditReports/Loans'; break;
      case 'checklist':      endpoint = 'AuditReports/Checklist'; break;
      case 'general':        endpoint = 'AuditReports/General'; break;
      case 'questionnaire':  endpoint = 'AuditReports/Questionnaire'; break;
    }

    console.log(`Saving to ${environment.rcsapiBaseUrl}/${endpoint}`, payload);

    try {
      await this.http.post(`${environment.rcsapiBaseUrl}/${endpoint}`, payload).toPromise();

      if (this.currentStepIndex() < this.steps.length - 1) {
        this.currentStepIndex.update(i => i + 1);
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

  // Helper to extract data based on current step
  private getStepData(stepKey: string): any {
    switch (stepKey) {
      case 'financials': return this.financialsForm.getRawValue();
      case 'loans': return this.loansForm.getRawValue();
      case 'checklist': return this.checklistState();
      case 'general': return this.generalForm.getRawValue();
      case 'questionnaire': 
        return {
          Questions: this.questions().map(q => ({
            Id: q.dbId,       
            Question: q
          }))
        };
      default: return {};
    }
  }

  submitFinalReport() {
    console.log('Final Submission Complete!');
    // Redirect to dashboard or success page
    this.router.navigate(['/portal/audit-dashboard']); // Adjust route as needed
  }
}