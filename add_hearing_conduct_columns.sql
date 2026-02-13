-- Migration script: Add columns for hearing conduct workflow
-- Date: 2026-02-13
-- Description: Adds missing columns needed for comprehensive hearing conduct operations

-- Add parties_attended column (JSONB for flexible party attendance tracking)
ALTER TABLE public.dispute_hearings
ADD COLUMN IF NOT EXISTS parties_attended JSONB;

-- Add next_hearing_time column (to complement next_hearing_date)
ALTER TABLE public.dispute_hearings
ADD COLUMN IF NOT EXISTS next_hearing_time TIME WITHOUT TIME ZONE;

-- Add is_final_hearing column (marks if this is the final hearing with order)
ALTER TABLE public.dispute_hearings
ADD COLUMN IF NOT EXISTS is_final_hearing BOOLEAN DEFAULT FALSE;

-- Add is_ex_parte column (tracks if hearing proceeded ex-parte per Rule 55)
ALTER TABLE public.dispute_hearings
ADD COLUMN IF NOT EXISTS is_ex_parte BOOLEAN DEFAULT FALSE;

-- Add comment to parties_attended column for documentation
COMMENT ON COLUMN public.dispute_hearings.parties_attended IS 'JSONB field tracking attendance of all parties involved in the hearing';

-- Add comment to is_ex_parte column
COMMENT ON COLUMN public.dispute_hearings.is_ex_parte IS 'Indicates if hearing proceeded ex-parte per Rule 55 (party absent after being duly summoned)';

-- Add comment to is_final_hearing column
COMMENT ON COLUMN public.dispute_hearings.is_final_hearing IS 'Marks this as the final hearing where final order/award was given';

-- Add comment to next_hearing_time column
COMMENT ON COLUMN public.dispute_hearings.next_hearing_time IS 'Time component for next scheduled hearing (complements next_hearing_date)';
