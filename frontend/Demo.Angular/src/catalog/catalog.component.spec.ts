import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { CatalogComponent } from './catalog.component';

describe('School catalog', () => {
    let backend: HttpTestingController;
    let catalog: CatalogComponent;
    const endpoint = '/api/v1/schools';

    beforeEach(() => {
        vi.useFakeTimers();
        TestBed.configureTestingModule({
            providers: [provideHttpClient(), provideHttpClientTesting()],
        });
        backend = TestBed.inject(HttpTestingController);
        const fixture = TestBed.createComponent(CatalogComponent);
        catalog = fixture.componentInstance;
        fixture.detectChanges();
        backend.expectOne('/api/catalog/regions').flush([]);
        backend.expectOne('/api/catalog/notifications').flush([]);
        vi.advanceTimersByTime(0);
        backend
            .expectOne((req) => req.url === endpoint)
            .flush({
                data: { items: [], page: 1, hasMore: false },
            });
    });

    afterEach(() => {
        vi.useRealTimers();
        backend.verify();
    });

    it('uses the newest search term and keeps it when requesting the next page', () => {
        catalog.filter('Sama');
        catalog.filter(' Samarqand ');
        vi.advanceTimersByTime(300);
        const first = backend.expectOne((req) => req.url === endpoint);
        expect(first.request.params.get('search')).toBe('Samarqand');
        first.flush({ data: { items: [], page: 1, hasMore: true } });
        catalog.load(2);
        vi.advanceTimersByTime(0);
        const second = backend.expectOne((req) => req.url === endpoint);
        expect(second.request.params.get('page')).toBe('2');
        expect(second.request.params.get('search')).toBe('Samarqand');
        second.flush({ data: { items: [], page: 2, hasMore: false } });
        expect(catalog.result().page).toBe(2);
    });

    it('reuses the same idempotency key only when retrying an unchanged form', () => {
        const name = document.createElement('input');
        const region = document.createElement('input');
        name.value = '12-maktab';
        region.value = 'Samarqand';
        function attempt() {
            catalog.save(new SubmitEvent('submit'), name, region);
            const request = backend.expectOne({ url: endpoint, method: 'POST' });
            request.error(new ProgressEvent('error'));
            return request.request.headers.get('Idempotency-Key');
        }
        const key = attempt();
        expect(key).toBeTruthy();
        expect(attempt()).toBe(key);
        name.value = '13-maktab';
        expect(attempt()).not.toBe(key);
    });
});
