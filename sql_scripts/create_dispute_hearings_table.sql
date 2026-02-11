-- Protocol for Settlement of Disputes - Hearings Table
-- This table tracks all hearings scheduled and conducted for dispute cases

CREATE TABLE IF NOT EXISTS dispute_hearings (
    hearing_id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    case_id UUID NOT NULL REFERENCES disputes_cases(case_id) ON DELETE CASCADE,
    
    hearing_date DATE NOT NULL,
    hearing_time TIME,
    proceedings TEXT, -- Official court proceedings (public)
    internal_notes TEXT, -- Internal notes (not exposed publicly)
    next_hearing_date DATE,
    
    status VARCHAR(50) DEFAULT 'SCHEDULED', -- SCHEDULED, CONDUCTED, POSTPONED, CANCELLED
    conducted_by UUID, -- Officer who conducted the hearing
    
    created_on TIMESTAMP DEFAULT NOW(),
    created_by UUID,
    updated_on TIMESTAMP DEFAULT NOW(),
    updated_by UUID
);

-- Indexes for performance
CREATE INDEX IF NOT EXISTS idx_dispute_hearings_case ON dispute_hearings(case_id);
CREATE INDEX IF NOT EXISTS idx_dispute_hearings_date ON dispute_hearings(hearing_date);
CREATE INDEX IF NOT EXISTS idx_dispute_hearings_status ON dispute_hearings(status);

-- Add final order path to disputes_cases table
ALTER TABLE disputes_cases ADD COLUMN IF NOT EXISTS final_order_path VARCHAR(500);

-- Add indexes to disputes_cases for monitoring queries
CREATE INDEX IF NOT EXISTS idx_disputes_court_level ON disputes_cases(court_level);
CREATE INDEX IF NOT EXISTS idx_disputes_status ON disputes_cases(status);
CREATE INDEX IF NOT EXISTS idx_disputes_filing_date ON disputes_cases(filing_date);
CREATE INDEX IF NOT EXISTS idx_disputes_case_number ON disputes_cases(case_number);
