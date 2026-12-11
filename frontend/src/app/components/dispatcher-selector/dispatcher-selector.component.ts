import { Component, EventEmitter, Input, Output } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { Dispatcher } from '../../models/dispatch.models';

@Component({
  imports: [TranslatePipe],
  selector: 'app-dispatcher-selector',
  styleUrl: './dispatcher-selector.component.scss',
  templateUrl: './dispatcher-selector.component.html',
})
export class DispatcherSelectorComponent {
  @Input() dispatchers: Dispatcher[] = [];
  @Input() selectedDispatcherId = '';
  @Input() disabled = false;
  @Output() dispatcherChange = new EventEmitter<string>();

  protected onDispatcherChange(event: Event): void {
    if (event.target instanceof HTMLSelectElement) {
      this.dispatcherChange.emit(event.target.value);
    }
  }
}
