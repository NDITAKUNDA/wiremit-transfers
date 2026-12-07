import { DOCUMENT } from '@angular/common';
import { ChangeDetectionStrategy, Component, HostListener, effect, inject, input, output } from '@angular/core';

// Side drawer for create forms. The backdrop fades and the panel slides in from the right,
// and both play in reverse on close (animate.leave keeps them in the DOM until done).
// prefers-reduced-motion turns the animations off (styles.css).
@Component({
  selector: 'app-drawer',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './drawer.html',
})
export class DrawerComponent {
  readonly open = input.required<boolean>();
  readonly title = input.required<string>();
  readonly subtitle = input('');
  readonly widthPx = input(480);
  readonly close = output<void>();

  constructor() {
    // Lets the toast stack move up so it doesn't cover the drawer's footer buttons (styles.css).
    const body = inject(DOCUMENT).body;
    effect((onCleanup) => {
      body.classList.toggle('drawer-open', this.open());
      onCleanup(() => body.classList.remove('drawer-open'));
    });
  }

  @HostListener('document:keydown.escape')
  onEscape(): void {
    if (this.open()) this.close.emit();
  }
}
