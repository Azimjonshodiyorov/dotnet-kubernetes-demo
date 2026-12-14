import { ProcessingComponent } from './processing.component';
import { Component, inject, signal } from '@angular/core';
import { JsonPipe } from '@angular/common';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { finalize } from 'rxjs';
import { AuthSession } from '../auth/auth-session';
import { requestError } from '../request-error';
import { Action, Screen, screens } from './enterprise.screens';

const uuid = /^[\da-f]{8}(?:-[\da-f]{4}){3}-[\da-f]{12}$/i;

@Component({
    selector: 'app-enterprise',
    imports: [JsonPipe, ProcessingComponent],
    templateUrl: './enterprise.component.html',
    styleUrl: './enterprise.component.css',
})
export class EnterpriseComponent {
    private readonly http = inject(HttpClient);
    readonly session = inject(AuthSession);
    readonly screens = screens;
    readonly selected = signal(screens[0]);
    readonly action = signal<Action | null>(null);
    readonly data = signal<unknown>(null);
    readonly busy = signal(false);
    readonly error = signal('');
    readonly message = signal('');
    readonly input = signal('');
    readonly resourceId = signal('');
    readonly query = signal('');
    readonly cursor = signal('');
    readonly downloadId = signal('');
    private readonly url = '/api/enterprise/';
    open(screen: Screen) {
        if (this.busy()) return;
        this.selected.set(screen);
        this.action.set(null);
        this.data.set(null);
        this.cursor.set('');
        this.resourceId.set('');
        this.error.set('');
        this.message.set('');
        if (screen.path !== 'search' && !screen.path.includes('{id}')) this.load();
    }
    load() {
        if (this.busy()) return;
        let path = this.selected().path;
        if (path.includes('{id}')) {
            const id = this.resourceId().trim();
            if (!uuid.test(id)) {
                this.error.set('Hujjat UUID raqamini kiriting.');
                return;
            }
            path = path.replace('{id}', encodeURIComponent(id));
        }
        let query = '';
        if (path === 'search' && !this.query().trim()) {
            this.error.set('Qidiruv so‘zini kiriting.');
            return;
        }
        if (path === 'search') query = '?query=' + encodeURIComponent(this.query().trim());
        else if (this.cursor().trim())
            query =
                '?' +
                (path === 'audit' ? 'before' : 'after') +
                '=' +
                encodeURIComponent(this.cursor().trim());
        this.request('GET', path + query);
    }
    choose(action: Action) {
        this.action.set(action);
        this.input.set(JSON.stringify(action.example, null, 2));
        this.resourceId.set('');
        this.message.set('');
        this.error.set('');
    }
    submit() {
        const action = this.action();
        if (!action || this.busy()) return;
        let body: unknown;
        try {
            body = JSON.parse(this.input());
        } catch {
            this.error.set('JSON formati noto‘g‘ri.');
            return;
        }
        const id = this.resourceId().trim();
        if (action.path.includes('{id}') && !uuid.test(id)) {
            this.error.set('To‘g‘ri UUID kiriting.');
            return;
        }
        if (action.method === 'DELETE' && !window.confirm('Fayl o‘chirilsinmi?')) return;
        this.request(
            action.method,
            action.path.replace('{id}', encodeURIComponent(id)),
            action.method === 'DELETE' ? undefined : body
        );
    }
    upload(event: Event) {
        const file = (event.target as HTMLInputElement).files?.[0];
        if (!file || this.busy()) return;
        (event.target as HTMLInputElement).value = '';
        if (file.size < 1 || file.size > 1048576) {
            this.error.set('Fayl hajmi 1 baytdan 1 MiB gacha bo‘lsin.');
            return;
        }
        this.busy.set(true);
        const reader = new FileReader();
        reader.onerror = () => {
            this.busy.set(false);
            this.error.set('Fayl o‘qilmadi.');
        };
        reader.onload = () => {
            this.busy.set(false);
            const data = String(reader.result).split(',')[1];
            if (data) this.request('POST', 'files', { name: file.name, data });
        };
        reader.readAsDataURL(file);
    }
    archive() {
        if (!this.session.config()?.storageEnabled || this.busy()) return;
        const id = this.downloadId().trim();
        if (!uuid.test(id)) {
            this.error.set('Fayl UUID raqamini kiriting.');
            return;
        }
        if (window.confirm('Fayl nusxasi arxiv omboriga saqlansinmi?'))
            this.request('PUT', 'files/' + id + '/archive');
    }
    download() {
        if (this.busy()) return;
        const id = this.downloadId().trim();
        if (!uuid.test(id)) {
            this.error.set('Fayl UUID raqamini kiriting.');
            return;
        }
        this.busy.set(true);
        this.error.set('');
        this.http
            .get(this.url + 'files/' + encodeURIComponent(id), { responseType: 'blob' })
            .pipe(finalize(() => this.busy.set(false)))
            .subscribe({
                next: (blob) => this.saveBlob(blob, 'attachment-' + id),
                error: (e) => this.report(e),
            });
    }
    export() {
        if (this.data() === null) return;
        this.saveBlob(
            new Blob([JSON.stringify(this.data(), null, 2)], { type: 'application/json' }),
            'enterprise-page.json'
        );
    }
    private saveBlob(blob: Blob, name: string) {
        const url = URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = name;
        a.click();
        setTimeout(() => URL.revokeObjectURL(url), 1000);
    }
    private request(method: string, path: string, body?: unknown) {
        this.busy.set(true);
        this.error.set('');
        this.message.set('');
        this.http
            .request<{ data: unknown }>(method, this.url + path, { body })
            .pipe(finalize(() => this.busy.set(false)))
            .subscribe({
                next: (r) => {
                    this.data.set(r.data);
                    this.message.set('Muvaffaqiyatli bajarildi.');
                },
                error: (e) => this.report(e),
            });
    }
    private report(e: HttpErrorResponse) {
        this.error.set(requestError(e, 'So‘rov bajarilmadi (' + e.status + ').'));
    }
}
