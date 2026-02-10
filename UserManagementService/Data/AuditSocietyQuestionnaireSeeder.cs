using Dapper;
using System;
using System.Data;
using System.Threading.Tasks;
using System.Text.Json;

public class AuditSocietyQuestionnaireSeeder
{
    private readonly IDbConnection _db;

    public AuditSocietyQuestionnaireSeeder(IDbConnection db)
    {
        _db = db;
    }

    public async Task SeedAsync()
    {
        const string typeSql = "SELECT type_id FROM type_of_society WHERE type_name = 'PACS'";
        var pacsId = await _db.QuerySingleOrDefaultAsync<int?>(typeSql);

        var count = await _db.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM audit_society_questionnaire WHERE society_type_id = @Id", 
            new { Id = pacsId }
        );

        if (count > 0) 
        {
            return; // EXIT: Data already exists, do not insert again.
        }

        if (pacsId == null)
        {
            // Handle case where PACS type doesn't exist yet
            throw new Exception("Society Type 'PACS' not found in DB. Please seed types first.");
        }

        const string sql = @"
            INSERT INTO public.audit_society_questionnaire 
            (id, society_type_id,question, created_by, updated_by, created_at, updated_at)
            VALUES
            (@Id, @SocietyTypeId , @Question, null, null, @CreatedAt, @UpdatedAt);";

        var questions = new[]
        {
            // --- Q1 ---
            new 
            {
                question_id = "q1",
                title = "1. Name and Address",
                sub_questions = new[] 
                {
                    new { 
                        key = "q1", 
                        label = "Registered Name and full address of the society (including Post Office, Tehsil, and District).", 
                        input_type = "textarea" 
                    }
                }
            },

            // --- Q2 ---
            new 
            {
                question_id = "q2",
                title = "2. Registration Details",
                sub_questions = new[] 
                {
                    new { 
                        key = "q2", 
                        label = "Registration Number and Date of Registration.", 
                        input_type = "text" 
                    }
                }
            },

            // --- Q3 ---
            new 
            {
                question_id = "q3",
                title = "3. Classification",
                sub_questions = new[] 
                {
                    new { 
                        key = "q3", 
                        label = "Classification.", 
                        input_type = "text" 
                    }
                }
            },

            // --- Q4 ---
            new 
            {
                question_id = "q4",
                title = "4. Maximum Credit Limit",
                sub_questions = new[] 
                {
                    new { 
                        key = "q4", 
                        label = "Sanctioned Maximum Credit Limit (MCL) with order and date.", 
                        input_type = "textarea" 
                    }
                }
            },

            // --- Q5 ---
            new 
            {
                question_id = "q5",
                title = "5. Area of Operation",
                sub_questions = new[] 
                {
                    new { 
                        key = "q5", 
                        label = "Area of Operation.", 
                        input_type = "textarea" 
                    }
                }
            },

            // --- Q6 ---
            new 
            {
                question_id = "q6",
                title = "6. Current Audit Details",
                sub_questions = new[] 
                {
                    new { 
                        key = "q6", 
                        label = "Current Audit Period, Name of Auditor, and date of commencement and completion of audit.", 
                        input_type = "textarea" 
                    }
                }
            },

            // --- Q7 ---
            new 
            {
                question_id = "q7",
                title = "7. Previous Audit Details",
                sub_questions = new[] 
                {
                    new { 
                        key = "q7", 
                        label = "Date and period of previous audit and name of Auditor.", 
                        input_type = "textarea" 
                    }
                }
            },

            new 
            {
                question_id = "q8",
                title = "8. Membership Details",
                sub_questions = new[] 
                {
                    // Row 1: Individuals
                    new { key = "q8_ind_start", label = "(a) Individuals - Beginning", input_type = "number" },
                    new { key = "q8_ind_add", label = "(a) Individuals - Admissions", input_type = "number" },
                    new { key = "q8_ind_term", label = "(a) Individuals - Terminations", input_type = "number" },
                    new { key = "q8_ind_close", label = "(a) Individuals - Closing", input_type = "number" },

                    // Row 2: Government
                    new { key = "q8_govt_start", label = "(a) State Govt - Beginning", input_type = "number" },
                    new { key = "q8_govt_add", label = "(a) State Govt - Admissions", input_type = "number" },
                    new { key = "q8_govt_term", label = "(a) State Govt - Terminations", input_type = "number" },
                    new { key = "q8_govt_close", label = "(a) State Govt - Closing", input_type = "number" },

                    // Row 3: Total (Explicitly requested)
                    new { key = "q8_total_start", label = "(a) Total - Beginning", input_type = "number" },
                    new { key = "q8_total_add", label = "(a) Total - Admissions", input_type = "number" },
                    new { key = "q8_total_term", label = "(a) Total - Terminations", input_type = "number" },
                    new { key = "q8_total_close", label = "(a) Total - Closing", input_type = "number" },

                    // Part (b) - Reason
                    new { key = "q8_decrease_reason", label = "(b) If there is any decrease in members, give reasons.", input_type = "textarea" }
                }
            },

            new 
            {
                question_id = "q9",
                title = "9. Member Register Maintenance",
                sub_questions = new[] 
                {
                    new { key = "q9_a", label = "(a) Is the Member Register maintained correctly? State deficiencies.", input_type = "textarea" },
                    new { key = "q9_b", label = "(b) Bylaw Violations in admission/allotment/termination. Describe deficiencies and suggestions.", input_type = "textarea" }
                }
            },

            // --- Q10: Committee List ---
            new 
            {
                question_id = "q10",
                title = "10. Committee Members List",
                sub_questions = new[] 
                {
                    new { key = "q10", label = "Attach a list of committee members giving details.", input_type = "textarea" } 
                }
            },

            // --- Q11: Election & Administrator ---
            new 
            {
                question_id = "q11",
                title = "11. Election & Administrator",
                sub_questions = new[] 
                {
                    new { key = "q11_a", label = "(a) Date of next election of Managing Committee.", input_type = "date" },
                    new { key = "q11_b", label = "(b) Has election been held against Act/Rules? Action taken?", input_type = "textarea" },
                    new { key = "q11_c", label = "(c) Administrator Details (Order No, Date, Section, Term Expiry).", input_type = "textarea" },
                    new { key = "q11_d", label = "(d) Administrator Salary/Allowance violations. Give details.", input_type = "textarea" }
                }
            },

            // --- Q12: Proceeding Book ---
            new 
            {
                question_id = "q12",
                title = "12. Proceeding Book",
                sub_questions = new[] 
                {
                    new { key = "q12_a", label = "(a) Maintenance (Cuttings, Erasures, Blank Spaces, Page Numbering). State deficiencies.", input_type = "textarea" },
                    new { key = "q12_b", label = "(b) Signatures, Writer details, and Quorum verification.", input_type = "textarea" }
                }
            },

            // --- Q13: Committee Interest ---
            new 
            {
                question_id = "q13",
                title = "13. Committee Performance",
                sub_questions = new[] 
                {
                    new { key = "q13", label = "Does the committee take interest in work/welfare? Is it conscious of rights/responsibilities?", input_type = "textarea" }
                }
            },

            // --- Q14: General Meeting ---
            new 
            {
                question_id = "q14",
                title = "14. General Meeting (AGM)",
                sub_questions = new[] 
                {
                    new { key = "q14_a", label = "(a) Was AGM held? If not, give reasons.", input_type = "textarea" },
                    new { key = "q14_b", label = "(b) Action taken on previous Balance Sheet/Audit Note in AGM.", input_type = "textarea" }
                }
            },

            // --- Q15: Management Meeting ---
            new 
            {
                question_id = "q15",
                title = "15. Audit Discussion Meeting",
                sub_questions = new[] 
                {
                    new { key = "q15_members", label = "How many members were present?", input_type = "number" },
                    new { key = "q15_comments", label = "Did you explain accounts? Describe management comments.", input_type = "textarea" }
                }
            },

            // --- Q16: Share Capital (Grid) ---
            new 
            {
                question_id = "q16",
                title = "16. Paid-up Share Capital",
                sub_questions = new[] 
                {
                    // Part (a) - Previous Audit
                    new { key = "q16_prev_ind", label = "(a) Previous Audit - Individual Shares", input_type = "number" },
                    new { key = "q16_prev_govt", label = "(a) Previous Audit - Government Shares", input_type = "number" },
                    
                    // Part (a) - Current Audit
                    new { key = "q16_curr_ind", label = "(a) Current Audit - Individual Shares", input_type = "number" },
                    new { key = "q16_curr_govt", label = "(a) Current Audit - Government Shares", input_type = "number" },

                    // Part (b)
                    new { key = "q16_b", label = "(b) Comments on increase/decrease of shares.", input_type = "textarea" },

                    // Part (c) - Govt Retirement Details
                    new { key = "q16_c_principal", label = "(c) 1. Principal received by Govt as share money", input_type = "number" },
                    new { key = "q16_c_retired", label = "(c) 3. Amount actually retired", input_type = "number" },
                    new { key = "q16_c_details", label = "(c) 4-6. Details of outstanding, installments, and collection efforts.", input_type = "textarea" }
                }
            },

            // --- Q17: Share Value ---
            new 
            {
                question_id = "q17",
                title = "17. Share Value & Bylaws",
                sub_questions = new[] 
                {
                    new { key = "q17_val", label = "Value of a share", input_type = "number" },
                    new { key = "q17_desc", label = "Payment method and violation of holding limits (Min/Max).", input_type = "textarea" }
                }
            },

            // --- Q18: Admission Fee ---
            new 
            {
                question_id = "q18",
                title = "18. Admission Fee",
                sub_questions = new[] 
                {
                    new { key = "q18", label = "Has admission fee been taken from members at the time of admission? (Yes/No)", input_type = "text" }
                }
            },

            new 
            {
                question_id = "q19",
                title = "19. Govt Share Certificates",
                sub_questions = new[] 
                {
                    new { key = "q19", label = "Have share certificates been issued for Govt shares? Has a resolution been passed?", input_type = "textarea" }
                }
            },

            // --- Q20: Outstanding Loans & Deposits (Liability) ---
            new 
            {
                question_id = "q20",
                title = "20. Society Liabilities (Loans/Deposits)",
                sub_questions = new[] 
                {
                    new { key = "q20_a", label = "(a) Details of outstanding loans and deposits standing against the society.", input_type = "textarea" },
                    new { key = "q20_b", label = "(b) If society is a defaulter, record amount and period.", input_type = "textarea" },
                    new { key = "q20_c", label = "(c) Rate of interest payable and result of checking interest paid.", input_type = "textarea" },
                    new { key = "q20_d", label = "(d) Are half-yearly interest entries recorded as per Bank Advice?", input_type = "text" }
                }
            },

            // --- Q21: Reconciliation ---
            new 
            {
                question_id = "q21",
                title = "21. Financing Agency Reconciliation",
                sub_questions = new[] 
                {
                    new { key = "q21", label = "Reconcile account entries with passbooks/receipts and state result.", input_type = "textarea" }
                }
            },

            // --- Q22: Deposits ---
            new 
            {
                question_id = "q22",
                title = "22. Deposit Details",
                sub_questions = new[] 
                {
                    new { key = "q22_a_total", label = "(a) Total deposits (Members + Non-members).", input_type = "number" },
                    new { key = "q22_a_comment", label = "(a) Comment on increase or decrease in deposits.", input_type = "textarea" },
                    new { key = "q22_b", label = "(b) Interest rates (Member/Non-member), Committee approval, and checking result.", input_type = "textarea" }
                }
            },

            // --- Q23: Passbooks & Receipts ---
            new 
            {
                question_id = "q23",
                title = "23. Passbooks & Custody",
                sub_questions = new[] 
                {
                    new { key = "q23_a", label = "(a) Proof of passbooks/receipts issued. Result of reconciliation with ledgers.", input_type = "textarea" },
                    new { key = "q23_b", label = "(b) Who keeps the Fixed Deposit receipt book? Verify custody.", input_type = "text" }
                }
            },

            // --- Q24: Borrowing Limit ---
            new 
            {
                question_id = "q24",
                title = "24. Borrowing Limit Check",
                sub_questions = new[] 
                {
                    new { key = "q24", label = "Is total borrowing within the authorized Maximum Credit Limit (MCL)?", input_type = "text" }
                }
            },

            // --- Q25: Funds Investment ---
            new 
            {
                question_id = "q25",
                title = "25. Funds & Investments",
                sub_questions = new[] 
                {
                    new { key = "q25_a", label = "(a) Reserve Fund investment details. Is it invested outside society business?", input_type = "textarea" },
                    new { key = "q25_b", label = "(b) Comments on other funds (started/found). Are they according to rules?", input_type = "textarea" },
                    new { key = "q25_c", label = "(c) Has provision for Education Fund and Common Good Fund been made?", input_type = "text" },
                    new { key = "q25_d", label = "(d) Common Good Fund: Registrar approval taken? Amount used correctly?", input_type = "textarea" },
                    new { key = "q25_e", label = "(e) Has admission fee been kept in the Reserve Fund?", input_type = "text" }
                }
            },

            // --- Q26: Cash Balance Verification ---
            new 
            {
                question_id = "q26",
                title = "26. Cash Balance Verification",
                sub_questions = new[] 
                {
                    new { key = "q26_a", label = "(a) Daily balance calculation correctness, signatures, and history of physical verification.", input_type = "textarea" },
                    new { key = "q26_b", label = "(b) Result and Date of your cash count before audit.", input_type = "textarea" },
                    new { key = "q26_c", label = "(c) Action taken if cash was not found with Cashier.", input_type = "textarea" },
                    new { key = "q26_d", label = "(d) Details of cash shortage reports sent (if any).", input_type = "textarea" }
                }
            },

            // --- Q27: Cash Limits & Book ---
            new 
            {
                question_id = "q27",
                title = "27. Cash Limits & Cash Book",
                sub_questions = new[] 
                {
                    new { key = "q27_a_details", label = "(a) Cash Limit fixed (Amount, Resolution No/Date).", input_type = "textarea" },
                    new { key = "q27_a_violations", label = "(a) Instances of cash exceeding limit > 3 days.", input_type = "textarea" },
                    new { key = "q27_b", label = "(b) Is Cash Book complete and totaled up to date?", input_type = "text" }
                }
            },

            // --- Q28: Bank/Post Office Dealings ---
            new 
            {
                question_id = "q28",
                title = "28. Bank Dealings",
                sub_questions = new[] 
                {
                    new { key = "q28_a", label = "(a) Name of Bank or Post Office dealt with.", input_type = "text" },
                    new { key = "q28_b", label = "(b) Has Registrar approval been taken?", input_type = "text" },
                    new { key = "q28_c", label = "(c) Limit for cash with Bankers. Any violations?", input_type = "textarea" }
                }
            },

            // --- Q29: Bank Reconciliation & Operation ---
            new 
            {
                question_id = "q29",
                title = "29. Bank Reconciliation",
                sub_questions = new[] 
                {
                    new { key = "q29_a", label = "(a) Result of reconciling Passbooks with Cash Book.", input_type = "textarea" },
                    new { key = "q29_b", label = "(b) Confirmation of balances certificates check result.", input_type = "textarea" },
                    new { key = "q29_c", label = "(c) Who operates the account? (Names, Resolution No/Date).", input_type = "textarea" }
                }
            },  

            // --- Q30: Investments & Bonds ---
            new 
            {
                question_id = "q30",
                title = "30. Investments & Govt Bonds",
                sub_questions = new[] 
                {
                    new { key = "q30_a", label = "(a) Purchase of Govt/Small Savings/Security Certificates. Verification, dates, and custody.", input_type = "textarea" },
                    new { key = "q30_b", label = "(b) If matured during audit period, has payment been received/entered?", input_type = "textarea" },
                    new { key = "q30_c", label = "(c) Were investments made with proper authority and financial condition check?", input_type = "textarea" }
                }
            },

            // --- Q31: Fixed Deposits ---
            new 
            {
                question_id = "q31",
                title = "31. Fixed Deposits (FD)",
                sub_questions = new[] 
                {
                    new { key = "q31_a", label = "(a) FD details, custody of receipts, maturity dates. Confirmation of matured entries.", input_type = "textarea" },
                    new { key = "q31_b", label = "(b) Verify interest received on deposits/investments. Record result.", input_type = "textarea" }
                }
            },

            // --- Q32: Land Record Register ---
            new 
            {
                question_id = "q32",
                title = "32. Land Record Register",
                sub_questions = new[] 
                {
                    new { key = "q32", label = "Is Land Record Register correct/complete? Are corrections attested by competent authority?", input_type = "textarea" }
                }
            },

            // --- Q33: MCL Reconciliation ---
            new 
            {
                question_id = "q33",
                title = "33. MCL Reconciliation",
                sub_questions = new[] 
                {
                    new { key = "q33", label = "Reconcile MCL Register with Land Record Register. Is MCL fixed correctly based on land holding?", input_type = "textarea" }
                }
            },

            // --- Q34: Bond (Tamassuk) ---
            new 
            {
                question_id = "q34",
                title = "34. Bond (Tamassuk) Verification",
                sub_questions = new[] 
                {
                    new { key = "q34", label = "Bond Checks: Filled per MCL? Signed/Thumb-marked? Approved by Committee? Sureties/Witnesses obtained?", input_type = "textarea" }
                }
            },

            // --- Q35: MCL General Meeting ---
            new 
            {
                question_id = "q35",
                title = "35. MCL Approval",
                sub_questions = new[] 
                {
                    new { key = "q35", label = "Was MCL fixed in General Meeting and certified by Bank/Department?", input_type = "text" }
                }
            },

            // --- Q36: Personal Accounts MCL ---
            new 
            {
                question_id = "q36",
                title = "36. Personal Account Limits",
                sub_questions = new[] 
                {
                    new { key = "q36", label = "Is component-wise MCL recorded in personal accounts? Did any loan exceed the limit?", input_type = "textarea" }
                }
            },

            // --- Q37: Cheque Books ---
            new 
            {
                question_id = "q37",
                title = "37. Cheque Book Recording",
                sub_questions = new[] 
                {
                    new { key = "q37", label = "Are cheque book numbers recorded in personal accounts?", input_type = "text" }
                }
            },

            // --- Q38: Loan Issue List ---
            new 
            {
                question_id = "q38",
                title = "38. Daily Loan List",
                sub_questions = new[] 
                {
                    new { key = "q38", label = "Is daily loan list based on bank cheques? Are entries made in books/accounts accordingly?", input_type = "textarea" }
                }
            },

            // --- Q39: Defaulter Loans ---
            new 
            {
                question_id = "q39",
                title = "39. Loans to Defaulters",
                sub_questions = new[] 
                {
                    new { key = "q39", label = "Was loan given to any defaulter? If yes, record details.", input_type = "textarea" }
                }
            },

            // --- Q40: Recovery Schedule ---
            new 
            {
                question_id = "q40",
                title = "40. Recovery Schedule",
                sub_questions = new[] 
                {
                    new { key = "q40_schedule", label = "Has crop-wise installment schedule been prepared? Check correctness.", input_type = "textarea" },
                    new { key = "q40_figures", label = "Record demand, recovery, and overdue (Principal & Interest) for every crop.", input_type = "textarea" },
                    new { key = "q40_views", label = "Auditor's views regarding recovery.", input_type = "textarea" }
                }
            },

            // --- Q41: Direct Deposits ---
            new 
            {
                question_id = "q41",
                title = "41. Direct Bank Deposits",
                sub_questions = new[] 
                {
                    new { key = "q41", label = "Entries for amounts deposited directly in bank by members. Record audit result.", input_type = "textarea" }
                }
            },

            // --- Q42: Interest Verification ---
            new 
            {
                question_id = "q42",
                title = "42. Interest Verification",
                sub_questions = new[] 
                {
                    new { key = "q42", label = "Verify interest received in 10% cases (especially committee members). Record result.", input_type = "textarea" }
                }
            },

            // --- Q43: Bad Debts ---
            new 
            {
                question_id = "q43",
                title = "43. Bad & Doubtful Debts",
                sub_questions = new[] 
                {
                    new { key = "q43", label = "Is record maintained? Assess bad debts and attach overdue list.", input_type = "textarea" }
                }
            },

            // --- Q44: Surety Register ---
            new 
            {
                question_id = "q44",
                title = "44. Surety Register",
                sub_questions = new[] 
                {
                    new { key = "q44", label = "Are sureties taken only on bond? Is separate surety register NOT maintained?", input_type = "text" }
                }
            },

            // --- Q45: Committee Surety ---
            new 
            {
                question_id = "q45",
                title = "45. Committee Cross-Surety",
                sub_questions = new[] 
                {
                    new { key = "q45", label = "If a committee member is surety for another committee member, record details.", input_type = "textarea" }
                }
            },

            // --- Q46: Deceased/Terminated Sureties ---
            new 
            {
                question_id = "q46",
                title = "46. Deceased/Terminated Sureties",
                sub_questions = new[] 
                {
                    new { key = "q46_a", label = "(a) Has new surety been taken for deceased/terminated members?", input_type = "text" },
                    new { key = "q46_b", label = "(b) Action taken for recovery from deceased members.", input_type = "textarea" }
                }
            },

            // --- Q47: Section 67 Action ---
            new 
            {
                question_id = "q47",
                title = "47. Section 67 Action",
                sub_questions = new[] 
                {
                    new { key = "q47_a", label = "(a) Has Section 67 action been taken against defaulters?", input_type = "text" },
                    new { key = "q47_b", label = "(b) Is expense on Section 67-A (Jail) reasonable? Has it been recovered?", input_type = "textarea" }
                }
            },

            // --- Q48: Arbitration Register ---
            new 
            {
                question_id = "q48",
                title = "48. Arbitration Stats",
                sub_questions = new[] 
                {
                    new { key = "q48_maint", label = "Is Arbitration Register maintained?", input_type = "text" },
                    new { key = "q48_taken_count", label = "Cases taken during audit period (Count)", input_type = "number" },
                    new { key = "q48_recovered_count", label = "Cases recovered during audit period (Count)", input_type = "number" },
                    new { key = "q48_pending_count", label = "Total pending cases at end (Count)", input_type = "number" },
                    new { key = "q48_amount", label = "Pending Amount involved", input_type = "number" }
                }
            },

            // --- Q49: Pending Arbitration Details ---
            new 
            {
                question_id = "q49",
                title = "49. Pending Arbitration Analysis",
                sub_questions = new[] 
                {
                    new { key = "q49_1", label = "(1) Cases pending > 1 year (Count & Amount).", input_type = "textarea" },
                    new { key = "q49_2", label = "(2) Cases decided > 6 months ago but not executed. Give reasons.", input_type = "textarea" },
                    new { key = "q49_3", label = "(3) Other cases that should have been arbitration cases.", input_type = "textarea" }
                }
            },

            // --- Q50: Account Confirmation ---
            new 
            {
                question_id = "q50",
                title = "50. Account Confirmation",
                sub_questions = new[] 
                {
                    new { key = "q50_1", label = "(1) Is Confirmation Register maintained? Any case not confirmed for 3 years?", input_type = "textarea" },
                    new { key = "q50_2", label = "(2) Spot confirmation (10%). Record Account Nos and page reference.", input_type = "textarea" }
                }
            },

            new 
            {
                question_id = "q51",
                title = "51. Recovery & Share Proportion",
                sub_questions = new[] 
                {
                    new { key = "q51_1", label = "(1) Details of cases where recovery or payment is fictitious.", input_type = "textarea" },
                    new { key = "q51_2", label = "(2) Did loans exceed the proportion of paid-up shares? Give details.", input_type = "textarea" }
                }
            },

            // --- Q53(a): Interest Loan Balance Book ---
            // Note: User provided Q53(a), treating it as Q53
            new 
            {
                question_id = "q53",
                title = "53. Interest Loan Balance Book",
                sub_questions = new[] 
                {
                    new { key = "q53", label = "Has Interest Loan Balance Book been prepared? Verify total with Ledger.", input_type = "textarea" }
                }
            },

            // --- Q54: Fertilizer License & Purchases ---
            new 
            {
                question_id = "q54",
                title = "54. Fertilizer License & Purchase Sources",
                sub_questions = new[] 
                {
                    new { key = "q54_1", label = "(1) Fertilizer Control Act License obtained/renewed?", input_type = "text" },
                    new { key = "q54_2", label = "(2) Purchase source (Markfed/Agencies), bill verification, and requirement check. Comment on unsold stocks.", input_type = "textarea" }
                }
            },

            // --- Q55: Bank Drafts & Advances ---
            new 
            {
                question_id = "q55",
                title = "55. Bank Drafts & Advances",
                sub_questions = new[] 
                {
                    new { key = "q55_a", label = "Resolution/Receipts for drafts favor of supplier. Book entries check.", input_type = "textarea" },
                    new { key = "q55_b", label = "Receipt of stocks against drafts. Any goods pending? Confirmation of advances.", input_type = "textarea" }
                }
            },

            // --- Q56: Stock Receipt & Register ---
            new 
            {
                question_id = "q56",
                title = "56. Stock Transfer & Register",
                sub_questions = new[] 
                {
                    new { key = "q56_1", label = "(1) Salesman signatures taken as proof of stock receipt?", input_type = "text" },
                    new { key = "q56_2", label = "(2) Stock Register maintenance (Variety/Weight-wise), daily balances, and signatures. Verification with bills.", input_type = "textarea" }
                }
            },

            // --- Q57: Miscellaneous Expenses ---
            new 
            {
                question_id = "q57",
                title = "57. Misc Expenses (Fertilizer/Rent/Freight)",
                sub_questions = new[] 
                {
                    new { key = "q57", label = "Verify expenses with receipts. Are they reasonable and approved by committee?", input_type = "textarea" }
                }
            },

            // --- Q58: Sales Summary ---
            new 
            {
                question_id = "q58",
                title = "58. Cash Memos & Sales Summary",
                sub_questions = new[] 
                {
                    new { key = "q58", label = "Are cash memos/bills issued? Is Sales Summary prepared? Check calculations.", input_type = "textarea" }
                }
            },

            // --- Q59: Daily Sales Entry ---
            new 
            {
                question_id = "q59",
                title = "59. Stock Register Sales Entries",
                sub_questions = new[] 
                {
                    new { key = "q59", label = "Has daily sales entry been recorded in stock register based on Sales Summary?", input_type = "text" }
                }
            },

            // --- Q60: Lifted Fertilizer Statement ---
            new 
            {
                question_id = "q60",
                title = "60. Lifted Fertilizer (Cheques)",
                sub_questions = new[] 
                {
                    new { key = "q60_a", label = "Statement details (Member Name, A/c No, Cheque No). Copy sent to bank? Signatures taken?", input_type = "textarea" },
                    new { key = "q60_b", label = "Recording in accounts. Were cheques accepted by bank?", input_type = "textarea" }
                }
            },

            // --- Q61: Cheque Deposits & Cash Credit ---
            new 
            {
                question_id = "q61",
                title = "61. Cheque Deposits & CC Balance",
                sub_questions = new[] 
                {
                    new { key = "q61_1", label = "(1) Are cheques deposited immediately? Any excess interest paid due to delay?", input_type = "textarea" },
                    new { key = "q61_2", label = "(2) Did stock balance ever fall below Cash Credit limit?", input_type = "textarea" }
                }
            },

            // --- Q62: Write-offs ---
            new 
            {
                question_id = "q62",
                title = "62. Write-offs",
                sub_questions = new[] 
                {
                    new { key = "q62", label = "Was anything written off? Verify justification and approval.", input_type = "textarea" }
                }
            },

            // --- Q63: Physical Verification (Fertilizer) ---
            new 
            {
                question_id = "q63",
                title = "63. Physical Verification (Fertilizer)",
                sub_questions = new[] 
                {
                    new { key = "q63_dates", label = "Dates and person responsible for physical verification during audit period.", input_type = "textarea" },
                    new { key = "q63_shortage", label = "Details of shortages found and responsibility fixed.", input_type = "textarea" },
                    new { key = "q63_audit_check", label = "Result of physical verification done at time of audit.", input_type = "textarea" }
                }
            },

            // --- Q64: Godown Rent ---
            new 
            {
                question_id = "q64",
                title = "64. Godown Rent & Utilization",
                sub_questions = new[] 
                {
                    new { key = "q64", label = "Godown capacity utilization, rent paid/payable verification.", input_type = "textarea" }
                }
            },

            // --- Q65: Variety-wise List ---
            new 
            {
                question_id = "q65",
                title = "65. Fertilizer Stock List",
                sub_questions = new[] 
                {
                    new { key = "q65", label = "Attach variety-wise list (Opening, Purchase, Sold, Closing - Units/Rate/Price).", input_type = "textarea" }
                }
            },

            // --- Q66: Subsidy/Permits ---
            new 
            {
                question_id = "q66",
                title = "66. Subsidy & Permits",
                sub_questions = new[] 
                {
                    new { key = "q66", label = "Subsidy/Permit items account verification.", input_type = "textarea" }
                }
            },

            // --- Q67: Purchase Basis ---
            new 
            {
                question_id = "q67",
                title = "67. Basis of Purchase",
                sub_questions = new[] 
                {
                    new { key = "q67", label = "Basis of purchase. Any over-purchasing or non-saleable items? Details.", input_type = "textarea" }
                }
            },

            // --- Q68: Commodity Purchase Advances ---
            new 
            {
                question_id = "q68",
                title = "68. Commodity Advances",
                sub_questions = new[] 
                {
                    new { key = "q68_stock", label = "Receipts/Approvals verification. Timely stock receipt?", input_type = "textarea" },
                    new { key = "q68_unadjusted", label = "Unadjusted advances details and responsibility. Confirmation status.", input_type = "textarea" }
                }
            },

            // --- Q69: Purchase Bills & Expenses ---
            new 
            {
                question_id = "q69",
                title = "69. Purchase Bills & Sources",
                sub_questions = new[] 
                {
                    new { key = "q69_1", label = "(1) Verification of purchase bills.", input_type = "textarea" },
                    new { key = "q69_2", label = "(2) Other expenses verification. Any unauthorized purchases?", input_type = "textarea" }
                }
            },

            // --- Q70: Salesman Stock Handover ---
            new 
            {
                question_id = "q70",
                title = "70. Salesman Stock Handover",
                sub_questions = new[] 
                {
                    new { key = "q70", label = "Signatures on handover? Stock register vs Account books vs Purchase bills reconciliation.", input_type = "textarea" }
                }
            },

            // --- Q71: Cash Memos & Sales Summary ---
            new 
            {
                question_id = "q71",
                title = "71. Cash Memos & Sales Register",
                sub_questions = new[] 
                {
                    new { key = "q71", label = "Are cash memos issued? Sales Summary prepared? Result of verification/reconciliation with accounts/stock.", input_type = "textarea" }
                }
            },

            // --- Q72: Cash Credit Limit (CCB) ---
            new 
            {
                question_id = "q72",
                title = "72. Cash Credit Limit",
                sub_questions = new[] 
                {
                    new { key = "q72_a", label = "Is Cash Credit Limit received? Are sales deposited simultaneously?", input_type = "textarea" },
                    new { key = "q72_b", label = "Did stock value remain less than Cash Credit Balance at any time?", input_type = "text" }
                }
            },

            // --- Q73: Physical Verification (Dates) ---
            new 
            {
                question_id = "q73",
                title = "73. Physical Verification Dates",
                sub_questions = new[] 
                {
                    new { key = "q73_dates", label = "Dates of physical verification during audit period. Results found.", input_type = "textarea" },
                    new { key = "q73_audit", label = "Result of physical verification done on date of audit.", input_type = "textarea" }
                }
            },

            // --- Q74: Stock Write-off ---
            new 
            {
                question_id = "q74",
                title = "74. Stock Write-offs",
                sub_questions = new[] 
                {
                    new { key = "q74", label = "Has any stock been written off? Check reasons, approval, and justification.", input_type = "textarea" }
                }
            },

            // --- Q75: Stock List Attachment ---
            new 
            {
                question_id = "q75",
                title = "75. Stock List",
                sub_questions = new[] 
                {
                    new { key = "q75", label = "Attach list of stocks (Opening, Purchased, Sold, Closing) with rates/prices.", input_type = "textarea" }
                }
            },

            // --- Q76: Immovable Property ---
            new 
            {
                question_id = "q76",
                title = "76. Immovable Property",
                sub_questions = new[] 
                {
                    new { key = "q76_a", label = "(a) Details of property (Office/Godown). Condition and capacity.", input_type = "textarea" },
                    new { key = "q76_b", label = "(b) Constructed according to approved plan?", input_type = "text" },
                    new { key = "q76_c", label = "(c) Registrar approval taken?", input_type = "text" },
                    new { key = "q76_d", label = "(d) Amount spent during audit period. Is expenditure verified and justified?", input_type = "textarea" },
                    new { key = "q76_e", label = "(e) Supervision by sub-committee?", input_type = "text" },
                    new { key = "q76_f", label = "(f) Approved by Managing Committee?", input_type = "text" },
                    new { key = "q76_g", label = "(g) Total details: Number of offices/godowns etc.", input_type = "textarea" },
                    new { key = "q76_h", label = "(h) Additions/Alterations made? Details.", input_type = "textarea" },
                    new { key = "q76_i", label = "(i) Confirmation of purchase/mutation verification.", input_type = "textarea" }
                }
            },

            // --- Q77: Building Insurance & Depreciation ---
            new 
            {
                question_id = "q77",
                title = "77. Building Insurance",
                sub_questions = new[] 
                {
                    new { key = "q77_a", label = "(a) Is building insured against fire?", input_type = "text" },
                    new { key = "q77_b", label = "(b) Are installments paid on time? Receipts present?", input_type = "text" },
                    new { key = "q77_c", label = "(c) Depreciation provision made? Rate and Amount.", input_type = "textarea" }
                }
            },

            // --- Q78: Construction Loan/Subsidy ---
            new 
            {
                question_id = "q78",
                title = "78. Construction Loan/Subsidy",
                sub_questions = new[] 
                {
                    new { key = "q78_a", label = "(a) Loan/Subsidy received? Used correctly?", input_type = "textarea" },
                    new { key = "q78_b", label = "(b) Is repayment done as per agreement?", input_type = "text" }
                }
            },

            // --- Q79: Furniture & Fixtures ---
            new 
            {
                question_id = "q79",
                title = "79. Furniture & Fixtures",
                sub_questions = new[] 
                {
                    new { key = "q79_a", label = "(a) Register maintained and up to date? Audit result.", input_type = "textarea" },
                    new { key = "q79_b", label = "(b) Depreciation provision made? Rate.", input_type = "textarea" },
                    new { key = "q79_c", label = "(c) Physical verification? Any shortages?", input_type = "textarea" },
                    new { key = "q79_d", label = "(d) Value of furniture purchased during audit period.", input_type = "number" },
                    new { key = "q79_e", label = "(e) Verification of quotations/bills and committee approval.", input_type = "textarea" }
                }
            },

            // --- Q80: Profit, Loss & Dividend ---
            new 
            {
                question_id = "q80",
                title = "80. Profit & Dividend",
                sub_questions = new[] 
                {
                    new { key = "q80_a", label = "(a) Is Trading Account prepared?", input_type = "text" },
                    new { key = "q80_b", label = "(b) Profit figures of last 2 years. Comment if decreased.", input_type = "textarea" },
                    new { key = "q80_c", label = "(c) Dividend distribution rate (Govt shares specially verified).", input_type = "textarea" },
                    new { key = "q80_d", label = "(d) Rate of dividend of last two years.", input_type = "textarea" },
                    new { key = "q80_e", label = "(e) Amounts written off? Reasons and Amount.", input_type = "textarea" },
                    new { key = "q80_f", label = "(f) Registrar approval for bad debts?", input_type = "text" },
                    new { key = "q80_g", label = "(g) Govt Share Dividend deposited in Treasury?", input_type = "text" }
                }
            },

            // --- Q81: Staff Details ---
            new 
            {
                question_id = "q81",
                title = "81. Staff & Training",
                sub_questions = new[] 
                {
                    new { key = "q81_a", label = "(a) Attach staff list (Name, Designation, Salary, Security, Qualification, Relations). Verification of securities.", input_type = "textarea" },
                    new { key = "q81_b", label = "(b) Is Secretary trained and aware of Acts/Rules?", input_type = "text" },
                    new { key = "q81_c", label = "(c) Training at society expense? Amount and approval.", input_type = "textarea" }
                }
            },

            // --- Q82: Salary & Subsidy ---
            new 
            {
                question_id = "q82",
                title = "82. Salary & Managerial Subsidy",
                sub_questions = new[] 
                {
                    new { key = "q82_a", label = "(a) Advance Salary/TA given? Taken back on time?", input_type = "textarea" },
                    new { key = "q82_b", label = "(b) Check of salaries/TA paid during audit period.", input_type = "textarea" },
                    new { key = "q82_c", label = "(c) Managerial subsidy received? Amount/Year and utilization.", input_type = "textarea" }
                }
            },

            // --- Q83: Misc Expenditure ---
            new 
            {
                question_id = "q83",
                title = "83. Miscellaneous Expenditure",
                sub_questions = new[] 
                {
                    new { key = "q83_a", label = "(a) Examine misc expenditure. Receipts verified?", input_type = "textarea" },
                    new { key = "q83_b", label = "(b) Authority/Approval of Managing Committee taken?", input_type = "text" }
                }
            },

            // --- Q84: Totals Verification ---
            new 
            {
                question_id = "q84",
                title = "84. Totals Verification",
                sub_questions = new[] 
                {
                    new { key = "q84_a", label = "(a) Cash Book total verified up to cash count date?", input_type = "text" },
                    new { key = "q84_b", label = "(b) Verified entries posted for whole year (General/Personal/Stock Ledgers)?", input_type = "textarea" },
                    new { key = "q84_c", label = "(c) Reconciled opening balances brought forward?", input_type = "text" }
                }
            },

            // --- Q85: Vouching ---
            new 
            {
                question_id = "q85",
                title = "85. Payment Vouching",
                sub_questions = new[] 
                {
                    new { key = "q85_a", label = "(a) Payments confirmed by receipts/bills?", input_type = "text" },
                    new { key = "q85_b", label = "(b) Are payments regular and per bylaws?", input_type = "text" }
                }
            },

            // --- Q86: Registers & Records ---
            new 
            {
                question_id = "q86",
                title = "86. Registers & Custody",
                sub_questions = new[] 
                {
                    new { key = "q86_a", label = "(a) All registers/forms started and complete?", input_type = "text" },
                    new { key = "q86_b", label = "(b) Record Register maintained? Registers started under authority?", input_type = "text" },
                    new { key = "q86_c", label = "(c) Resolution for custody of books (Date, No, Custodian Name).", input_type = "textarea" },
                    new { key = "q86_d", label = "(d) Receipt of record from custodian attached?", input_type = "text" }
                }
            },

            // --- Q87: File Completeness ---
            new 
            {
                question_id = "q87",
                title = "87. Permanent File",
                sub_questions = new[] 
                {
                    new { key = "q87", label = "Does society have complete file (Act, Rules, Registration Cert, Bylaws, Share Certs etc.)? Action taken if not.", input_type = "textarea" }
                }
            },

            // --- Q88: Litigation ---
            new 
            {
                question_id = "q88",
                title = "88. Litigation",
                sub_questions = new[] 
                {
                    new { key = "q88", label = "Any litigation in society? Mention briefly.", input_type = "textarea" }
                }
            },

            // --- Q89: Audit Fee ---
            new 
            {
                question_id = "q89",
                title = "89. Audit Fee & PCU",
                sub_questions = new[] 
                {
                    new { key = "q89_a", label = "(a) Audit fee recovered? Details of outstanding.", input_type = "textarea" },
                    new { key = "q89_b", label = "(b) PCU (Puncofed) subscription paid?", input_type = "text" }
                }
            },

            // --- Q90: Previous Audit Compliance ---
            new 
            {
                question_id = "q90",
                title = "90. Previous Audit Compliance",
                sub_questions = new[] 
                {
                    new { key = "q90_a", label = "(a) Compliance of previous audit note. Comments.", input_type = "textarea" },
                    new { key = "q90_b", label = "(b) Special points neglected by society.", input_type = "textarea" }
                }
            },

            new 
            {
                question_id = "q91",
                title = "91. Returns & Accounts Quality",
                sub_questions = new[] 
                {
                    new { key = "q91_a", label = "(a) Returns (Balance Sheet/PL/Trading) prepared correctly and filed?", input_type = "text" },
                    new { key = "q91_b", label = "(b) Accounts free from cutting?", input_type = "text" },
                    new { key = "q91_c", label = "(c) Any erased or corrected unsigned entries?", input_type = "text" }
                }
            },

            new 
            {
                question_id = "q92",
                title = "92. Violations & Embezzlement",
                sub_questions = new[] 
                {
                    new { key = "q92_a", label = "(a) Violation of Act, Rules or Bylaws. Details.", input_type = "textarea" },
                    new { key = "q92_b", label = "(b) Embezzlement/Misappropriation/Serious deficiencies found. Special report details.", input_type = "textarea" }
                }
            },

            new 
            {
                question_id = "q93",
                title = "93. Concluding Remarks",
                sub_questions = new[] 
                {
                    new { key = "q93_a", label = "(a) Special/Extraordinary matters not mentioned elsewhere.", input_type = "textarea" },
                    new { key = "q93_b", label = "(b) Suggestions on general condition of society.", input_type = "textarea" },
                    new { key = "q93_c", label = "(c) Other Comment 1.", input_type = "textarea" },
                    new { key = "q93_d", label = "(d) Other Comment 2.", input_type = "textarea" }
                }
            },

            new 
            {
                question_id = "q94",
                title = "94. Final Attachments",
                sub_questions = new[] 
                {
                    new { key = "q94", label = "Confirm attachment of audited Trading Account, Balance Sheet, Profit Loss, Income Exp, and related lists.", input_type = "text" }
                }
            }
        };    

        foreach (var question in questions)
        {

            var jsonString = JsonSerializer.Serialize(question);

            await _db.ExecuteAsync(sql, new
            {
                Id = Guid.NewGuid(),
                Question = jsonString,
                SocietyTypeId = pacsId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
        }
    }
}
