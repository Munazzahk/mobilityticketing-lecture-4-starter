CREATE OR REPLACE FUNCTION lab09.book(
    p_request_id text,
    p_passenger_id text,
    p_trip_id text
)
RETURNS bigint
LANGUAGE plpgsql
AS $$
DECLARE
    existing_booking lab09.bookings%ROWTYPE;
    new_booking_id bigint;
    reserved_trip_id text;
BEGIN
    -- Reject invalid input.
    IF p_request_id IS NULL OR btrim(p_request_id) = ''
       OR p_passenger_id IS NULL OR btrim(p_passenger_id) = ''
       OR p_trip_id IS NULL OR btrim(p_trip_id) = '' THEN
        RAISE EXCEPTION 'Invalid booking input'
            USING ERRCODE = '22023';
    END IF;

    -- Serialize concurrent requests with the same request ID.
    PERFORM pg_advisory_xact_lock(
        hashtextextended('lab09:booking:' || p_request_id, 0)
    );

    -- Return the original booking for an identical retry.
    SELECT *
    INTO existing_booking
    FROM lab09.bookings
    WHERE request_id = p_request_id;

    IF FOUND THEN
        IF existing_booking.passenger_id IS DISTINCT FROM p_passenger_id
           OR existing_booking.trip_id IS DISTINCT FROM p_trip_id THEN
            RAISE EXCEPTION 'Request ID already used with different details'
                USING ERRCODE = '22023';
        END IF;

        RETURN existing_booking.id;
    END IF;

    -- Atomically reserve a seat only when one is available.
    UPDATE lab09.trips
    SET reserved_seats = reserved_seats + 1
    WHERE id = p_trip_id
      AND status = 'Scheduled'
      AND reserved_seats < capacity
    RETURNING id INTO reserved_trip_id;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'Trip unavailable: %', p_trip_id
            USING ERRCODE = 'P0001';
    END IF;

    -- Store the booking in the same transaction.
    INSERT INTO lab09.bookings (
        request_id,
        passenger_id,
        trip_id
    )
    VALUES (
        p_request_id,
        p_passenger_id,
        reserved_trip_id
    )
    RETURNING id INTO new_booking_id;

    RETURN new_booking_id;
END;
$$;
