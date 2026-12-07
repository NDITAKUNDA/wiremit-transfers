-- Wiremit transfers schema (PostgreSQL 16)
--
-- Constraints are named explicitly so the API can map a violation
-- (SQLSTATE 23xxx + constraint name) to a meaningful error message.
CREATE TABLE customers (
    id BIGINT GENERATED ALWAYS AS IDENTITY,
    full_name TEXT NOT NULL,
    email TEXT NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    CONSTRAINT customers_pkey PRIMARY KEY (id),
    CONSTRAINT customers_full_name_not_blank CHECK (btrim(full_name) <> ''),
    CONSTRAINT customers_email_key UNIQUE (email)
);

CREATE TABLE recipients (
    id BIGINT GENERATED ALWAYS AS IDENTITY,
    customer_id BIGINT NOT NULL,
    full_name TEXT NOT NULL,
    phone_number TEXT NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    CONSTRAINT recipients_pkey PRIMARY KEY (id),
    CONSTRAINT recipients_customer_id_fkey FOREIGN KEY (customer_id) REFERENCES customers (id) ON DELETE CASCADE,
    CONSTRAINT recipients_full_name_not_blank CHECK (btrim(full_name) <> ''),
    CONSTRAINT recipients_id_customer_id_key UNIQUE (id, customer_id)
);

CREATE INDEX recipients_customer_id_idx ON recipients (customer_id);

CREATE TABLE transfers (
    id BIGINT GENERATED ALWAYS AS IDENTITY,
    customer_id BIGINT NOT NULL,
    recipient_id BIGINT NOT NULL,
    amount NUMERIC(12, 2) NOT NULL,
    fee NUMERIC(12, 2) NOT NULL,
    total NUMERIC(12, 2) NOT NULL,
    status TEXT NOT NULL DEFAULT 'PENDING',
    created_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    CONSTRAINT transfers_pkey PRIMARY KEY (id),
    CONSTRAINT transfers_customer_id_fkey FOREIGN KEY (customer_id) REFERENCES customers (id),
    CONSTRAINT transfers_recipient_belongs_to_customer_fkey FOREIGN KEY (recipient_id, customer_id) REFERENCES recipients (id, customer_id),
    CONSTRAINT transfers_amount_range CHECK (
        amount BETWEEN 10
        AND 1000
    ),
    CONSTRAINT transfers_fee_minimum CHECK (fee >= 2),
    CONSTRAINT transfers_total_matches CHECK (total = amount + fee),
    CONSTRAINT transfers_status_valid CHECK (
        status IN ('PENDING', 'PAID', 'FAILED', 'CANCELLED')
    )
);

CREATE INDEX transfers_customer_id_created_at_idx ON transfers (customer_id, created_at DESC);

CREATE INDEX transfers_status_created_at_idx ON transfers (status, created_at);