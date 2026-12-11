import { Component } from '@angular/core';
import { DispatchQueuePageComponent } from './pages/dispatch-queue-page/dispatch-queue-page.component';

@Component({
  imports: [DispatchQueuePageComponent],
  selector: 'app-root',
  template: '<app-dispatch-queue-page />',
})
export class App {}
