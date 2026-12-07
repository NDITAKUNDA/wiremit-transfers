import { TransferStatus } from './enums/TransferStatus';

// camelCase mirrors the API's JSON (ASP.NET's default naming policy).
export interface TransferDto {
  id: number;
  customerId: number;
  recipientId: number;
  amount: number;
  fee: number;
  total: number;
  status: TransferStatus;
  createdAt: string;
}
