// Matches the API's TransferStatus values (and the transfers_status_valid check in db/schema.sql).
export type TransferStatus = 'PENDING' | 'PAID' | 'FAILED' | 'CANCELLED';

export const ALL_TRANSFER_STATUSES: readonly TransferStatus[] = ['PENDING', 'PAID', 'FAILED', 'CANCELLED'];
