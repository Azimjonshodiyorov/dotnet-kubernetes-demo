import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { catchError, EMPTY, finalize, Subject, switchMap, timer } from 'rxjs';
import { requestError } from '../request-error';

type School = { id: string; name: string; region: string };
type SchoolPage = { items: School[]; page: number; hasMore: boolean };
type ResponseData<T> = { data: T; traceId: string };

@Component({
    selector: 'app-catalog',
    templateUrl: './catalog.component.html',
    styleUrl: './catalog.component.css',
})
export class CatalogComponent {
    private readonly http = inject(HttpClient);
    private readonly destroyRef = inject(DestroyRef);
    private readonly url = '/api/v1/schools';
    private readonly pages = new Subject<{ page: number; delay: number }>();
    private pendingCreate?: { name: string; region: string; key: string };
    readonly result = signal<SchoolPage>({ items: [], page: 1, hasMore: false });
    readonly search = signal('');
    readonly busy = signal(false);
    readonly saving = signal(false);
    readonly error = signal('');
    readonly confirmation = signal('');

    readonly regions = signal<{ region: string; total: string }[]>([]);
    readonly notifications = signal<School[]>([]);
    readonly answers = signal<{ question: string; response: string }[]>([]);
    readonly searching = signal(false);
    readonly loadingReport = signal(false);
    readonly loadingFeed = signal(false);
    readonly helpStatus = signal('');
    readonly reportStatus = signal('');
    readonly feedStatus = signal('');

    refreshInsights() {
        if (this.loadingReport() || this.loadingFeed()) return;
        this.loadingReport.set(true);
        this.loadingFeed.set(true);
        this.reportStatus.set('Hisobot yuklanmoqda…');
        this.feedStatus.set('Xabarlar yuklanmoqda…');
        this.http
            .get<{ region: string; total: string }[]>('/api/catalog/regions')
            .pipe(
                takeUntilDestroyed(this.destroyRef),
                finalize(() => this.loadingReport.set(false))
            )
            .subscribe({
                next: (rows) => {
                    this.regions.set(rows);
                    this.reportStatus.set(rows.length ? '' : 'Hisobot tayyorlanmoqda.');
                },
                error: (error) =>
                    this.reportStatus.set(requestError(error, 'Hisobot hozir mavjud emas.')),
            });
        this.http
            .get<School[]>('/api/catalog/notifications')
            .pipe(
                takeUntilDestroyed(this.destroyRef),
                finalize(() => this.loadingFeed.set(false))
            )
            .subscribe({
                next: (rows) => {
                    this.notifications.set(rows);
                    this.feedStatus.set(rows.length ? '' : 'Hozircha xabar yo‘q.');
                },
                error: (error) => this.feedStatus.set(requestError(error, 'Xabarlarni olib bo‘lmadi.')),
            });
    }

    help(text: string) {
        if (this.searching()) return;
        this.answers.set([]);
        if (!text.trim()) {
            this.helpStatus.set('Qidiruv so‘zini kiriting.');
            return;
        }
        this.searching.set(true);
        this.helpStatus.set('Qidirilmoqda…');
        this.http
            .post<{ question: string; response: string }[]>('/api/catalog/search', { text: text.trim() })
            .pipe(
                takeUntilDestroyed(this.destroyRef),
                finalize(() => this.searching.set(false))
            )
            .subscribe({
                next: (rows) => {
                    this.answers.set(rows);
                    this.helpStatus.set(rows.length ? '' : 'Javob topilmadi.');
                },
                error: (error) => this.helpStatus.set(requestError(error, 'Qidiruv amalga oshmadi.')),
            });
    }

    constructor() {
        this.pages
            .pipe(
                switchMap(({ page, delay }) => {
                    this.busy.set(true);
                    this.error.set('');
                    const params = { page, pageSize: 25, search: this.search().trim() };
                    return timer(delay).pipe(
                        switchMap(() => this.http.get<ResponseData<SchoolPage>>(this.url, { params })),
                        catchError((error) => {
                            this.report(error);
                            return EMPTY;
                        }),
                        finalize(() => this.busy.set(false))
                    );
                }),
                takeUntilDestroyed()
            )
            .subscribe((response) => this.result.set(response.data));
        this.load();
        this.refreshInsights();
    }

    load(page = 1) {
        this.pages.next({ page, delay: 0 });
    }

    filter(text: string) {
        this.search.set(text);
        this.confirmation.set('');
        this.pages.next({ page: 1, delay: 300 });
    }

    save(event: SubmitEvent, name: HTMLInputElement, region: HTMLInputElement) {
        event.preventDefault();
        if (this.saving()) return;
        this.confirmation.set('');
        const body = { name: name.value.trim(), region: region.value.trim() };
        if (!body.name || !body.region) {
            this.error.set('Ikkala maydonni ham to‘ldiring.');
            return;
        }
        // Reuse the key after a lost response until the request changes or succeeds.
        if (this.pendingCreate?.name !== body.name || this.pendingCreate.region !== body.region) {
            this.pendingCreate = { ...body, key: crypto.randomUUID() };
        }
        const headers = { 'Idempotency-Key': this.pendingCreate.key };
        this.saving.set(true);
        this.error.set('');
        this.http
            .post<ResponseData<School>>(this.url, body, { headers })
            .pipe(
                takeUntilDestroyed(this.destroyRef),
                finalize(() => this.saving.set(false))
            )
            .subscribe({
                next: (result) => {
                    this.pendingCreate = undefined;
                    this.search.set(result.data.name);
                    this.confirmation.set(result.data.name + ' saqlandi.');
                    timer(4500)
                        .pipe(takeUntilDestroyed(this.destroyRef))
                        .subscribe(() => this.refreshInsights());
                    name.value = region.value = '';
                    this.load();
                },
                error: this.report,
            });
    }

    private readonly report = (error: HttpErrorResponse) =>
        this.error.set(requestError(error, 'So‘rov bajarilmadi. Ro‘yxatni yangilab tekshiring.'));
}
