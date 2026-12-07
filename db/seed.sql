-- Wiremit sample data (made up). Load after schema.sql.
BEGIN;

TRUNCATE transfers,
recipients,
customers RESTART IDENTITY;

-- =========================================================================
-- customers
-- =========================================================================
INSERT INTO
    customers (full_name, email, created_at)
VALUES
    (
        'Tendai Moyo',
        'tendai.moyo@example.com',
        now() - interval '90 days'
    ),
    -- id 1
    (
        'Rudo Chikwanha',
        'rudo.chikwanha@example.com',
        now() - interval '75 days'
    ),
    -- id 2
    (
        'Tatenda Ncube',
        'tatenda.ncube@example.com',
        now() - interval '60 days'
    ),
    -- id 3
    (
        'Nyasha Mutasa',
        'nyasha.mutasa@example.com',
        now() - interval '20 days'
    );

-- =========================================================================
-- recipients
-- =========================================================================
INSERT INTO
    recipients (customer_id, full_name, phone_number, created_at)
VALUES
    (
        1,
        'Farai Moyo',
        '+263771234567',
        now() - interval '89 days'
    ),
    (
        1,
        'Chipo Moyo',
        '+263772345678',
        now() - interval '85 days'
    ),
    (
        2,
        'Kudzai Chikwanha',
        '+263713456789',
        now() - interval '74 days'
    ),
    (
        3,
        'Tafadzwa Ncube',
        '+263784567890',
        now() - interval '59 days'
    ),
    (
        4,
        'Rufaro Mutasa',
        '+263735678901',
        now() - interval '19 days'
    );

-- =========================================================================
-- transfers
-- fee = GREATEST(round(amount * 0.03, 2), 2.00); total = amount + fee
-- =========================================================================
INSERT INTO
    transfers (
        customer_id,
        recipient_id,
        amount,
        fee,
        total,
        status,
        created_at
    )
VALUES
    -- 35-40 days ago: always before the current month
    (
        1,
        1,
        50.00,
        2.00,
        52.00,
        'PAID',
        now() - interval '40 days'
    ),
    -- 3% = 1.50, minimum applies
    (
        1,
        2,
        1000.00,
        30.00,
        1030.00,
        'PAID',
        now() - interval '38 days'
    ),
    -- upper limit
    (
        2,
        3,
        250.00,
        7.50,
        257.50,
        'FAILED',
        now() - interval '36 days'
    ),
    -- fractional fee
    (
        3,
        4,
        100.00,
        3.00,
        103.00,
        'CANCELLED',
        now() - interval '35 days'
    ),
    -- this month: never earlier than the 1st (see note at the bottom)
    (
        1,
        1,
        66.67,
        2.00,
        68.67,
        'PAID',
        GREATEST(
            date_trunc('month', now()),
            now() - interval '5 days'
        )
    ),
    -- 3% = 2.0001
    (
        2,
        3,
        200.00,
        6.00,
        206.00,
        'PAID',
        GREATEST(
            date_trunc('month', now()),
            now() - interval '3 days'
        )
    ),
    (
        3,
        4,
        10.00,
        2.00,
        12.00,
        'FAILED',
        GREATEST(
            date_trunc('month', now()),
            now() - interval '1 day'
        )
    ),
    -- lower limit
    -- PENDING, older than 1 hour
    (
        1,
        2,
        150.00,
        4.50,
        154.50,
        'PENDING',
        now() - interval '3 hours'
    ),
    (
        2,
        3,
        333.33,
        10.00,
        343.33,
        'PENDING',
        now() - interval '2 hours'
    ),
    -- 3% = 9.9999, rounds up
    -- PENDING, newer than 1 hour
    (
        3,
        4,
        500.00,
        15.00,
        515.00,
        'PENDING',
        now() - interval '30 minutes'
    ),
    (
        1,
        1,
        800.00,
        24.00,
        824.00,
        'PENDING',
        now() - interval '10 minutes'
    );

DO $$
BEGIN
    IF EXISTS (
        SELECT 1
        FROM transfers
        WHERE fee <> GREATEST(round(amount * 0.03, 2), 2.00)
    ) THEN
        RAISE EXCEPTION 'seed.sql: a transfer fee does not follow the 3%% / 2.00 minimum rule';
    END IF;
END $$;

COMMIT;