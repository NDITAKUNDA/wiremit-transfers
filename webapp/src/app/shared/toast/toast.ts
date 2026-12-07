import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { ToastKind, ToastService } from './toast.service';

// Mounted once, in app.html. Toasts stack in the bottom-right corner, newest at the bottom.
@Component({
  selector: 'app-toast',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './toast.html',
})
export class ToastComponent {
  readonly toastService = inject(ToastService);

  kindClasses(kind: ToastKind): string {
    return kind === 'success' ? 'border-l-brand-green' : 'border-l-error';
  }
}
