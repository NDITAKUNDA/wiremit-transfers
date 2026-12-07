import { CurrencyPipe, DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  OnInit,
  computed,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TransferDto } from '../../contracts/transfers/TransferDto';
import { ALL_TRANSFER_STATUSES } from '../../contracts/transfers/enums/TransferStatus';
import { TransferService, errorMessage } from '../../core/services/transfer.service';
import { DrawerComponent } from '../../shared/drawer/drawer';
import { StatusChipComponent } from '../../shared/status-chip/status-chip';
import { ToastService } from '../../shared/toast/toast.service';

@Component({
  selector: 'app-transfers',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './transfers.html',
  imports: [FormsModule, CurrencyPipe, DatePipe, StatusChipComponent, DrawerComponent],
})
export class TransfersComponent implements OnInit {
  private readonly transferService = inject(TransferService);
  private readonly toast = inject(ToastService);

  readonly statuses = ALL_TRANSFER_STATUSES;

  // Whose transfers are shown, and who sends from the drawer.
  readonly customerId = signal<number | null>(1);

  // List
  readonly statusFilter = signal('');
  readonly transfers = signal<TransferDto[]>([]);
  readonly loadingTransfers = signal(false);
  readonly loadFailed = signal(false);

  // "Send money" drawer
  readonly drawerOpen = signal(false);
  readonly recipientId = signal<number | null>(null);
  readonly amount = signal<number | null>(null);
  readonly busy = signal(false);
  private readonly recipientInput = viewChild<ElementRef<HTMLInputElement>>('recipientInput');

  // Preview only: the API calculates the real fee (3%, minimum 2.00, rounded to cents).
  readonly feePreview = computed(() => {
    const amount = this.amount();
    if (amount == null || amount <= 0) return null;
    const fee = Math.max(2, Math.round(amount * 3) / 100);
    return { fee, total: amount + fee };
  });

  ngOnInit() {
    this.loadTransfers();
  }

  loadTransfers() {
    const customerId = this.customerId();
    if (!customerId) {
      this.transfers.set([]);
      return;
    }

    this.loadingTransfers.set(true);
    this.loadFailed.set(false);
    this.transferService
      .listForCustomer(customerId, this.statusFilter())
      .then((transfers) => this.transfers.set(transfers))
      .catch((err) => {
        this.transfers.set([]);
        this.loadFailed.set(true);
        this.showError(err);
      })
      .finally(() => this.loadingTransfers.set(false));
  }

  openDrawer() {
    this.drawerOpen.set(true);
    // Focus the first field once the drawer has rendered.
    setTimeout(() => this.recipientInput()?.nativeElement.focus());
  }

  closeDrawer() {
    if (!this.busy()) this.drawerOpen.set(false);
  }

  createTransfer() {
    this.busy.set(true);
    this.transferService
      .create({
        // Missing values go through as null so the API reports which fields are missing.
        customerId: this.customerId()!,
        recipientId: this.recipientId()!,
        amount: this.amount()!,
      })
      .then((transfer) => {
        this.toast.success(
          `Transfer #${transfer.id} created. Fee ${transfer.fee.toFixed(2)}, total ${transfer.total.toFixed(2)} USD.`,
        );
        this.drawerOpen.set(false);
        this.recipientId.set(null);
        this.amount.set(null);
        this.loadTransfers();
      })
      // On an error the drawer stays open with the values, so they can be corrected.
      .catch((err) => this.showError(err))
      .finally(() => this.busy.set(false));
  }

  cancelTransfer(transfer: TransferDto) {
    this.busy.set(true);
    this.transferService
      .cancel(transfer.id)
      .then(() => {
        this.toast.success(`Transfer #${transfer.id} cancelled.`);
        this.loadTransfers();
      })
      .catch((err) => this.showError(err))
      .finally(() => this.busy.set(false));
  }

  private showError(err: unknown) {
    console.error(err);
    this.toast.error(errorMessage(err));
  }
}
