import { Component, inject, signal } from '@angular/core';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';

interface State {
    status: string;
    sha256?: string;
    extension?: string;
    bytes?: number;
    scanned?: boolean;
}

@Component({
    selector: 'app-processing',
    templateUrl: './processing.component.html',
    styleUrl: './processing.component.css',
})
export class ProcessingComponent {
    private http = inject(HttpClient);
    private api = '/api/enterprise/processing';
    readonly busy = signal(false);
    readonly note = signal('');
    readonly progress = signal(0);
    readonly result = signal<State | null>(null);
    readonly id = signal('');
    readonly mode = signal('xlsx');
    readonly file = signal<File | null>(null);

    async run(title: string, columns: string, filter: string, value: string, group: string) {
        const file = this.file();
        if (!file?.size || this.busy()) return;
        this.busy.set(true);
        this.result.set(null);
        this.progress.set(0);
        this.id.set('');
        this.note.set('Yuklash boshlanmoqda…');
        try {
            const job = await firstValueFrom(this.http.post<{ id: string; partSize: number }>(
                this.api, {
                    size: file.size, mode: this.mode(), title: title || 'Hisobot',
                    columns: columns.split(',').map(c => c.trim()).filter(Boolean),
                    filter: filter.trim(), value, group: group.trim(),
                }));
            this.id.set(job.id);
            for (let offset = 0; offset < file.size; offset += job.partSize) {
                const data = file.slice(offset, offset + job.partSize, 'application/octet-stream');
                const url = this.api + '/' + job.id + '/' + (1 + offset / job.partSize);
                for (let attempt = 0; ; attempt++) {
                    try {
                        await firstValueFrom(this.http.put(url, data));
                        break;
                    } catch (e) {
                        if (!(e instanceof HttpErrorResponse) || attempt >= 3 ||
                            ![0, 429, 502, 503, 504].includes(e.status)) throw e;
                        this.note.set('Bo‘lak qayta yuboriladi…');
                        await new Promise(r => setTimeout(r, e.status === 429 ? 61000 : 2000));
                    }
                }
                this.progress.set(Math.round(100 * (offset + data.size) / file.size));
                this.note.set('Yuklanmoqda');
            }
            await firstValueFrom(this.http.post(this.api + '/' + job.id, null));
            this.note.set('Navbatga qo‘shildi. Holatni tekshiring.');
        } catch (e) { this.error(e); }
        finally { this.busy.set(false); }
    }

    async check(id: string) {
        if (this.busy() || !/^[a-f0-9]{8}(-[a-f0-9]{4}){3}-[a-f0-9]{12}$/i.test(id)) {
            this.note.set('Ish UUID raqamini kiriting.');
            return;
        }
        this.busy.set(true);
        this.result.set(null);
        this.id.set(id);
        try {
            const state = await firstValueFrom(this.http.get<State>(this.api + '/' + id));
            this.result.set(state);
            const labels: Record<string,string> = {
                ready: 'Tayyor', failed: 'Xato. Fayl formati va ustunlarni tekshiring.',
                processing: 'Hisobot tayyorlanmoqda', checking: 'Tekshirilmoqda',
                queued: 'Navbatda', uploading: 'Yuklash tugamagan',
            };
            this.note.set(labels[state.status] || state.status);
        } catch (e) { this.error(e); }
        finally { this.busy.set(false); }
    }

    async download() {
        const state = this.result();
        if (state?.status !== 'ready' || this.busy()) return;
        this.busy.set(true);
        try {
            const blob = await firstValueFrom(this.http.get(this.api + '/' + this.id() + '/result',
                { responseType: 'blob' }));
            const link = document.createElement('a');
            link.href = URL.createObjectURL(blob);
            link.download = 'hisobot-' + this.id() + '.' + state.extension;
            link.click();
            setTimeout(() => URL.revokeObjectURL(link.href), 30000);
        } catch (e) { this.error(e); }
        finally { this.busy.set(false); }
    }

    private error(e: unknown) {
        this.note.set(e instanceof HttpErrorResponse && e.status === 503
            ? 'Servis mavjud emas. Documents overlay va RabbitMQ holatini tekshiring.'
            : 'So‘rov bajarilmadi. HTTP ' + (e instanceof HttpErrorResponse ? e.status : '—'));
    }
}
