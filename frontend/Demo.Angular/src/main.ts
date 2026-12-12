import { Component, computed, inject, signal } from '@angular/core';
import { bootstrapApplication } from '@angular/platform-browser';
import { HttpClient, HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { finalize } from 'rxjs';
import { EnterpriseComponent } from './enterprise/enterprise.component';

type School = { id: string; name: string; region: string };
type ResponseData<T> = { data: T; traceId: string };

@Component({
  selector: 'app-root',
  imports: [EnterpriseComponent],
  templateUrl: './catalog.html',
  styleUrl: './catalog.css'
})
class Catalog {
  private readonly http = inject(HttpClient);
  private readonly url = '/api/schools';
  readonly schools = signal<School[]>([]);
  readonly search = signal('');
  readonly busy = signal(false);
  readonly error = signal('');
  readonly visible = computed(() => {
    const query = this.search().trim().toLowerCase();
    return this.schools().filter(s => [s.name, s.region].some(v => v.toLowerCase().includes(query)));
  });

  readonly regions = signal<{region:string; total:string}[]>([]);
  readonly notifications = signal<School[]>([]);
  readonly answers = signal<{question:string; response:string}[]>([]);
  readonly helpStatus = signal('');
  readonly reportStatus = signal('');
  readonly feedStatus = signal('');

  refreshInsights() {
    this.http.get<{region:string; total:string}[]>('/api/catalog/regions').subscribe({
      next: rows => { this.regions.set(rows); this.reportStatus.set(rows.length ? '' : 'Hisobot tayyorlanmoqda'); },
      error: () => this.reportStatus.set('Hisobot vaqtincha mavjud emas.')
    });
    this.http.get<School[]>('/api/catalog/notifications').subscribe({
      next: rows => { this.notifications.set(rows); this.feedStatus.set(rows.length ? '' : 'Hozircha xabar yo‘q'); },
      error: () => this.feedStatus.set('Xabarlarni olib bo‘lmadi.')
    });
  }

  help(text: string) {
    if (!text.trim()) return;
    this.answers.set([]);
    this.helpStatus.set('Qidirilmoqda…');
    this.http.post<{question:string; response:string}[]>('/api/catalog/search', {text}).subscribe({
      next: rows => { this.answers.set(rows); this.helpStatus.set(rows.length ? '' : 'Javob topilmadi.'); },
      error: () => this.helpStatus.set('Qidiruv amalga oshmadi.')
    });
  }

  constructor() { this.load(); }

  load() {
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set('');
    this.refreshInsights();
    this.http.get<ResponseData<School[]>>(this.url)
      .pipe(finalize(() => this.busy.set(false)))
      .subscribe({ next: result => this.schools.set(result.data), error: this.report });
  }

  save(event: SubmitEvent, name: HTMLInputElement, region: HTMLInputElement) {
    event.preventDefault();
    if (this.busy()) return;
    const body = { name: name.value.trim(), region: region.value.trim() };
    if (!body.name || !body.region) {
      this.error.set('Ikkala maydonni ham to‘ldiring.');
      return;
    }
    this.busy.set(true);
    this.error.set('');
    this.http.post<ResponseData<School>>(this.url, body)
      .pipe(finalize(() => this.busy.set(false)))
      .subscribe({
        next: result => {
          this.schools.update(rows => [result.data, ...rows]);
          this.search.set('');
          setTimeout(() => this.refreshInsights(), 4500);
          name.value = region.value = '';
        },
        error: this.report
      });
  }

  private readonly report = (e: HttpErrorResponse) => {
    const id = e.headers.get('X-Request-Id');
    const message = e.status === 401 ? 'Tizimga kirish talab qilinadi.'
      : e.status === 403 ? 'Sizda yozish huquqi yo‘q.'
      : 'So‘rov bajarilmadi. Ro‘yxatni yangilab tekshiring.';
    this.error.set(id ? message + ' ID ' + id : message);
  };
}

bootstrapApplication(Catalog, { providers: [provideHttpClient()] });
