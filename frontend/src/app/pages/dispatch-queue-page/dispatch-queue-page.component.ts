import { DOCUMENT } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, Inject, OnInit, signal } from '@angular/core';
import { Title } from '@angular/platform-browser';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { finalize, forkJoin, Subscription } from 'rxjs';
import { DispatcherSelectorComponent } from '../../components/dispatcher-selector/dispatcher-selector.component';
import { JobSectionComponent } from '../../components/job-section/job-section.component';
import { AppLanguage, PageHeaderComponent } from '../../components/page-header/page-header.component';
import { ClaimResponse, Dispatcher, Job } from '../../models/dispatch.models';
import { JobService } from '../../services/job.service';

interface UiMessage {
  key: string;
  params?: Record<string, string | number>;
}

@Component({
  imports: [
    DispatcherSelectorComponent,
    JobSectionComponent,
    PageHeaderComponent,
    TranslatePipe,
  ],
  selector: 'app-dispatch-queue-page',
  styleUrl: './dispatch-queue-page.component.scss',
  templateUrl: './dispatch-queue-page.component.html',
})
export class DispatchQueuePageComponent implements OnInit {
  protected readonly dispatchers = signal<Dispatcher[]>([]);
  protected readonly availableJobs = signal<Job[]>([]);
  protected readonly claimedJobs = signal<Job[]>([]);
  protected readonly selectedDispatcherId = signal('D1');
  protected readonly pendingJobIds = signal<ReadonlySet<string>>(new Set());
  protected readonly loadingDispatchers = signal(true);
  protected readonly loadingJobs = signal(false);
  protected readonly dispatcherError = signal<UiMessage | null>(null);
  protected readonly queueError = signal<UiMessage | null>(null);
  protected readonly claimMessage = signal<UiMessage | null>(null);
  protected readonly language = signal<AppLanguage>('en');
  protected readonly retryableClaim = signal<{ jobId: string; dispatcherId: string } | null>(null);

  private queueRequest?: Subscription;
  private readonly dispatcherStorageKey = 'dispatchQueue.dispatcherId';

  constructor(
    private readonly jobService: JobService,
    private readonly translate: TranslateService,
    private readonly title: Title,
    @Inject(DOCUMENT) private readonly document: Document,
  ) {}

  ngOnInit(): void {
    const storedDispatcherId = sessionStorage.getItem(this.dispatcherStorageKey);
    if (storedDispatcherId) {
      this.selectedDispatcherId.set(storedDispatcherId);
    }

    this.document.documentElement.lang = 'en';
    this.translate.use('en').subscribe({
      next: () => this.updateDocumentTitle(),
      error: () => this.queueError.set({ key: 'errors.translations' }),
    });
    this.loadDispatchers();
  }

  protected onLanguageChange(language: AppLanguage): void {
    this.translate.use(language).subscribe({
      next: () => {
        this.language.set(language);
        this.document.documentElement.lang = language;
        this.updateDocumentTitle();
      },
      error: () => this.queueError.set({ key: 'errors.translations' }),
    });
  }

  protected onDispatcherChange(dispatcherId: string): void {
    if (this.retryableClaim()) {
      return;
    }

    this.selectedDispatcherId.set(dispatcherId);
    sessionStorage.setItem(this.dispatcherStorageKey, dispatcherId);
    this.claimMessage.set(null);
    this.refreshQueue();
  }

  protected refreshQueue(preserveNotice = false): void {
    const dispatcherId = this.selectedDispatcherId();
    if (!dispatcherId) {
      return;
    }

    this.queueRequest?.unsubscribe();
    if (!preserveNotice && !this.retryableClaim()) {
      this.queueError.set(null);
    }
    this.loadingJobs.set(true);
    this.queueRequest = forkJoin({
      available: this.jobService.getAvailableJobs(),
      claimed: this.jobService.getClaimedJobs(dispatcherId),
    })
      .pipe(finalize(() => this.loadingJobs.set(false)))
      .subscribe({
        next: ({ available, claimed }) => {
          this.availableJobs.set(available);
          this.claimedJobs.set(claimed);
        },
        error: (error: unknown) => this.queueError.set(this.getErrorMessage(error)),
      });
  }

  protected claim(job: Job): void {
    if (this.retryableClaim()) {
      return;
    }

    this.submitClaim(job.id, this.selectedDispatcherId());
  }

  protected retryClaim(): void {
    const retry = this.retryableClaim();
    if (retry) {
      this.submitClaim(retry.jobId, retry.dispatcherId);
    }
  }

  protected loadDispatchers(): void {
    this.dispatcherError.set(null);
    this.loadingDispatchers.set(true);
    this.jobService
      .getDispatchers()
      .pipe(finalize(() => this.loadingDispatchers.set(false)))
      .subscribe({
        next: (dispatchers) => {
          this.dispatchers.set(dispatchers);
          if (!dispatchers.some((dispatcher) => dispatcher.id === this.selectedDispatcherId())) {
            this.selectedDispatcherId.set(dispatchers[0]?.id ?? '');
          }
          if (this.selectedDispatcherId()) {
            sessionStorage.setItem(this.dispatcherStorageKey, this.selectedDispatcherId());
            this.refreshQueue();
          }
        },
        error: (error: unknown) => this.dispatcherError.set(this.getErrorMessage(error)),
      });
  }

  private submitClaim(jobId: string, dispatcherId: string): void {
    if (this.pendingJobIds().has(jobId)) {
      return;
    }

    this.retryableClaim.set(null);
    this.claimMessage.set(null);
    this.queueError.set(null);
    this.pendingJobIds.update((pending) => new Set(pending).add(jobId));
    this.jobService
      .claimJob(jobId, dispatcherId)
      .pipe(
        finalize(() =>
          this.pendingJobIds.update((pending) => {
            const next = new Set(pending);
            next.delete(jobId);
            return next;
          }),
        ),
      )
      .subscribe({
        next: (result) => {
          this.claimMessage.set(this.getClaimMessage(result));
          this.refreshQueue();
        },
        error: (error: unknown) => {
          this.queueError.set(this.getErrorMessage(error));
          if (error instanceof HttpErrorResponse && error.status === 0) {
            this.retryableClaim.set({ jobId, dispatcherId });
          } else if (error instanceof HttpErrorResponse && error.status === 409) {
            this.refreshQueue(true);
          }
        },
      });
  }

  private getClaimMessage(result: ClaimResponse): UiMessage {
    if (result.outcome === 'alreadyClaimed') {
      return { key: 'claim.alreadyOwned', params: { owner: result.ownerName ?? '' } };
    }
    return { key: 'claim.success', params: { jobId: result.jobId } };
  }

  private getErrorMessage(error: unknown): UiMessage {
    if (!(error instanceof HttpErrorResponse)) {
      return { key: 'errors.generic' };
    }

    if (error.status === 0) {
      return { key: 'errors.connection' };
    }

    if (error.status === 409) {
      return { key: 'errors.conflict' };
    }

    if (error.status === 404) {
      switch (this.getProblemCode(error.error)) {
        case 'job_not_found':
          return { key: 'errors.jobNotFound' };
        case 'dispatcher_not_found':
          return { key: 'errors.dispatcherNotFound' };
        default:
          return { key: 'errors.requestFailed', params: { status: error.status } };
      }
    }

    return { key: 'errors.requestFailed', params: { status: error.status } };
  }

  private getProblemCode(problem: unknown): string | null {
    if (typeof problem === 'object' && problem !== null && 'code' in problem) {
      const code = problem.code;
      return typeof code === 'string' ? code : null;
    }
    return null;
  }

  private updateDocumentTitle(): void {
    this.title.setTitle(this.translate.instant('app.title'));
  }
}
