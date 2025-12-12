
CREATE TABLE IF NOT EXISTS applicable_acts (
    act_id     SERIAL PRIMARY KEY,
    act_name   VARCHAR(200) NOT NULL UNIQUE,
    description TEXT,
    is_active  BOOLEAN NOT NULL DEFAULT TRUE
);

INSERT INTO applicable_acts (act_name, description, is_active)
VALUES
    ('The Punjab Cooperative Societies Act, 1961', 'Cooperative societies registered under the Punjab Cooperative Societies Act, 1961.', TRUE),
    ('The Punjab Self-Supporting Cooperative Societies Act, 2006', 'Cooperative societies registered under the Punjab Self-Supporting Cooperative Societies Act, 2006.', TRUE)
ON CONFLICT (act_name) DO NOTHING;
-- You can add more acts as needed using similar INSERT statements.
