import { Component, EventEmitter, Input, Output } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

export type AppLanguage = 'en' | 'hu';

@Component({
  imports: [TranslatePipe],
  selector: 'app-page-header',
  styleUrl: './page-header.component.scss',
  templateUrl: './page-header.component.html',
})
export class PageHeaderComponent {
  @Input() language: AppLanguage = 'en';
  @Input() loading = false;
  @Output() languageChange = new EventEmitter<AppLanguage>();
  @Output() refresh = new EventEmitter<void>();

  protected onLanguageChange(event: Event): void {
    if (!(event.target instanceof HTMLSelectElement)) {
      return;
    }

    const language = event.target.value;
    if (language === 'en' || language === 'hu') {
      this.languageChange.emit(language);
    }
  }
}
