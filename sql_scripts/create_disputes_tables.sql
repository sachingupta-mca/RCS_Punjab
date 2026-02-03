-- Protocol for Settlement of Disputes Module
-- 1. disputes_cases
-- 2. dispute_documents
-- 3. dispute_fees

CREATE TABLE IF NOT EXISTS disputes_cases (
    case_id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    case_number VARCHAR(100) UNIQUE, -- Generated on filing (e.g., AR-LUD/DIS/2025/0001)
    status VARCHAR(50) NOT NULL, -- DRAFT, PENDING_FEE_PAYMENT, FILED, HEARING, DISPOSED
    
    -- Routing / Categorization
    court_level VARCHAR(50), -- AR, DR, JR, RCS, ACS
    dispute_category VARCHAR(100), -- New, Review
    dispute_type VARCHAR(100),
    
    -- Parties
    petitioner_details JSONB, -- Stores full petitioner object
    respondent_details JSONB, -- Stores full respondent object
    
    -- Particulars
    subject VARCHAR(500),
    description_of_dispute TEXT,
    cause_of_action TEXT,
    relief_claimed TEXT,
    is_verified BOOLEAN DEFAULT FALSE,
    
    -- Metadata
    filing_date TIMESTAMP,
    created_on TIMESTAMP DEFAULT NOW(),
    created_by UUID,
    updated_on TIMESTAMP DEFAULT NOW(),
    updated_by UUID
);

CREATE TABLE IF NOT EXISTS dispute_documents (
    document_id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    case_id UUID NOT NULL REFERENCES disputes_cases(case_id) ON DELETE CASCADE,
    
    document_type_id INT, -- Can reference document_type master if needed, or standalone
    original_file_name VARCHAR(255),
    storage_path VARCHAR(500),
    file_size_bytes BIGINT,
    
    uploaded_on TIMESTAMP DEFAULT NOW(),
    uploaded_by UUID
);

CREATE TABLE IF NOT EXISTS dispute_fees (
    fee_id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    case_id UUID NOT NULL REFERENCES disputes_cases(case_id) ON DELETE CASCADE,
    
    calculated_amount DECIMAL(18, 2),
    transaction_id VARCHAR(100), -- From Payment Gateway
    payment_status VARCHAR(50), -- PENDING, SUCCESS, FAILED
    gw_transaction_id VARCHAR(100), -- Gateway reference
    
    payment_date TIMESTAMP,
    created_on TIMESTAMP DEFAULT NOW(),
    created_by UUID
);

-- Indexing for performance
CREATE INDEX IF NOT EXISTS idx_disputes_petitioner ON disputes_cases USING GIN (petitioner_details);
CREATE INDEX IF NOT EXISTS idx_disputes_respondent ON disputes_cases USING GIN (respondent_details);
CREATE INDEX IF NOT EXISTS idx_disputes_created_by ON disputes_cases(created_by);
