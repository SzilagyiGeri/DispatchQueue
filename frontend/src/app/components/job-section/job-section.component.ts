import { Component, EventEmitter, Input, Output } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { Job } from '../../models/dispatch.models';

export type JobSectionKind = 'available' | 'claimed';

@Component({
  imports: [TranslatePipe],
  selector: 'app-job-section',
  styleUrl: './job-section.component.scss',
  templateUrl: './job-section.component.html',
})
export class JobSectionComponent {
  @Input() kind: JobSectionKind = 'available';
  @Input() jobs: Job[] = [];
  @Input() loading = false;
  @Input() hasError = false;
  @Input() pendingJobIds: ReadonlySet<string> = new Set();
  @Input() dispatcherLoading = false;
  @Input() dispatcherId = '';
  @Input() dispatcherName = '';
  @Output() claim = new EventEmitter<Job>();

  protected get isAvailable(): boolean {
    return this.kind === 'available';
  }

  protected get eyebrowKey(): string {
    return this.isAvailable ? 'available.eyebrow' : 'claimed.eyebrow';
  }

  protected get headingKey(): string {
    return this.isAvailable ? 'available.heading' : 'claimed.heading';
  }

  protected get loadingKey(): string {
    return this.isAvailable ? 'available.loading' : 'claimed.loading';
  }

  protected get emptyTitleKey(): string {
    return this.isAvailable ? 'available.emptyTitle' : 'claimed.emptyTitle';
  }

  protected get emptyDescriptionKey(): string {
    return this.isAvailable ? 'available.emptyDescription' : 'claimed.emptyDescription';
  }

  protected get sectionId(): string {
    return this.isAvailable ? 'available-title' : 'claimed-title';
  }

  protected get unavailable(): boolean {
    return this.hasError;
  }
}
