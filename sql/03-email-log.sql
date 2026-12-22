CREATE TABLE IF NOT EXISTS email_log (
    registration_id INT PRIMARY KEY,
    sent_at TIMESTAMPTZ NOT NULL DEFAULT now()
);