import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TransferStatus } from '../../contracts/transfers/enums/TransferStatus';

const STATUS_CLASSES: Record<TransferStatus, string> = {
  PENDING: 'bg-pending/10 text-pending border-pending/30',
  PAID: 'bg-ok/10 text-ok border-ok/30',
  FAILED: 'bg-error/10 text-error border-error/30',
  CANCELLED: 'bg-neutral/10 text-neutral border-neutral/30',
};

// Status is always dot + word + colour together: colour is never the only signal.
@Component({
  selector: 'app-status-chip',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './status-chip.html',
})
export class StatusChipComponent {
  readonly status = input.required<TransferStatus>();

  readonly classes = computed(() => STATUS_CLASSES[this.status()]);
}
