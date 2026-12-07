import { HttpClient, HttpErrorResponse, HttpHeaders, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { CreateTransferDto } from '../../contracts/transfers/CreateTransferDto';
import { TransferDto } from '../../contracts/transfers/TransferDto';
import { Globals } from '../../environments/local';

const BASE = Globals.serviceUrl;
const JSON_HEADERS = new HttpHeaders({ 'Content-Type': 'application/json' });

@Injectable({ providedIn: 'root' })
export class TransferService {
  private readonly http = inject(HttpClient);

  /** Newest first. An empty status means all statuses. */
  listForCustomer(customerId: number, status: string): Promise<TransferDto[]> {
    let params = new HttpParams();
    if (status) params = params.set('status', status); // HttpParams URL-encodes the value
    return firstValueFrom(
      this.http.get<TransferDto[]>(`${BASE}/customers/${customerId}/transfers`, { params }),
    ).then((r) => r ?? []);
  }

  create(dto: CreateTransferDto): Promise<TransferDto> {
    return firstValueFrom(
      this.http.post<TransferDto>(`${BASE}/transfers`, JSON.stringify(dto), { headers: JSON_HEADERS }),
    ).then((r) => {
      if (!r) throw new Error('Create transfer failed.');
      return r;
    });
  }

  cancel(id: number): Promise<TransferDto> {
    return firstValueFrom(this.http.patch<TransferDto>(`${BASE}/transfers/${id}/cancel`, null)).then((r) => {
      if (!r) throw new Error('Cancel transfer failed.');
      return r;
    });
  }
}

/**
 * The message to show for a failed request: the API's {"error": "..."} text when there is one.
 * Status 0 means the request never got an HTTP response (API down, wrong port, or blocked by CORS).
 */
export function errorMessage(err: unknown): string {
  if (err instanceof HttpErrorResponse) {
    if (err.status === 0) return `Can't reach the API at ${BASE}. Is it running?`;
    if (typeof err.error?.error === 'string') return err.error.error;
    return `The request failed (HTTP ${err.status}).`;
  }
  return err instanceof Error ? err.message : 'Something went wrong.';
}
