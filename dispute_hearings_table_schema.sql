-- Full Dispute Hearings Table Schema
-- This table stores all hearing records for dispute cases

CREATE TABLE IF NOT EXISTS dispute_hearings (
    hearing_id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    case_id UUID NOT NULL,
    hearing_date DATE NOT NULL,
    hearing_time TIME,
    status VARCHAR(50) NOT NULL DEFAULT 'SCHEDULED',
    proceedings TEXT,
    internal_notes TEXT,
    parties_attended VARCHAR(255),
    next_hearing_date DATE,
    next_hearing_time TIME,
    is_final_hearing BOOLEAN DEFAULT FALSE,
    is_ex_parte BOOLEAN DEFAULT FALSE,
    final_order_file_path VARCHAR(500),
    created_by UUID NOT NULL,
    created_on TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_on TIMESTAMP,
    conducted_by UUID,
    conducted_on TIMESTAMP,
    
    -- Foreign key constraints
    CONSTRAINT fk_dispute_hearings_case 
        FOREIGN KEY (case_id) 
        REFERENCES disputes_cases(case_id) 
        ON DELETE CASCADE,
    
    CONSTRAINT fk_dispute_hearings_created_by 
        FOREIGN KEY (created_by) 
        REFERENCES users(user_id),
    
    CONSTRAINT fk_dispute_hearings_conducted_by 
        FOREIGN KEY (conducted_by) 
        REFERENCES users(user_id),
    
    -- Check constraints
    CONSTRAINT chk_hearing_status 
        CHECK (status IN ('SCHEDULED', 'CONDUCTED', 'POSTPONED', 'CANCELLED'))
);

-- Indexes for better query performance
CREATE INDEX IF NOT EXISTS idx_dispute_hearings_case_id 
    ON dispute_hearings(case_id);

CREATE INDEX IF NOT EXISTS idx_dispute_hearings_hearing_date 
    ON dispute_hearings(hearing_date);

CREATE INDEX IF NOT EXISTS idx_dispute_hearings_status 
    ON dispute_hearings(status);

CREATE INDEX IF NOT EXISTS idx_dispute_hearings_created_by 
    ON dispute_hearings(created_by);

-- Column descriptions
COMMENT ON COLUMN dispute_hearings.hearing_id IS 'Unique identifier for the hearing';
COMMENT ON COLUMN dispute_hearings.case_id IS 'Reference to the dispute case';
COMMENT ON COLUMN dispute_hearings.hearing_date IS 'Date when the hearing is scheduled';
COMMENT ON COLUMN dispute_hearings.hearing_time IS 'Time when the hearing is scheduled';
COMMENT ON COLUMN dispute_hearings.status IS 'Current status: SCHEDULED, CONDUCTED, POSTPONED, CANCELLED';
COMMENT ON COLUMN dispute_hearings.proceedings IS 'Record of proceedings from the hearing';
COMMENT ON COLUMN dispute_hearings.internal_notes IS 'Internal notes visible only to court officials';
COMMENT ON COLUMN dispute_hearings.parties_attended IS 'Record of which parties attended (e.g., Both, Petitioner Only, Respondent Only, None)';
COMMENT ON COLUMN dispute_hearings.next_hearing_date IS 'Date for the next scheduled hearing';
COMMENT ON COLUMN dispute_hearings.is_final_hearing IS 'Indicates if this is the final hearing with order reserved';
COMMENT ON COLUMN dispute_hearings.is_ex_parte IS 'Indicates if proceedings were ex-parte';
COMMENT ON COLUMN dispute_hearings.final_order_file_path IS 'Path to the final order document if submitted';
COMMENT ON COLUMN dispute_hearings.created_by IS 'User who created/scheduled the hearing';
COMMENT ON COLUMN dispute_hearings.created_on IS 'Timestamp when the hearing was created';
COMMENT ON COLUMN dispute_hearings.updated_on IS 'Timestamp when the hearing was last updated';
COMMENT ON COLUMN dispute_hearings.conducted_by IS 'Officer who conducted the hearing';
COMMENT ON COLUMN dispute_hearings.conducted_on IS 'Timestamp when the hearing was conducted';
