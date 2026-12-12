import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { User, UserManager, WebStorageStateStore } from 'oidc-client-ts';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { apiAuthorization, AuthSession } from './auth-session';

describe('AuthSession', () => {
    let session: AuthSession;
    let backend: HttpTestingController;
    let http: HttpClient;

    beforeEach(() => {
        TestBed.configureTestingModule({
            providers: [
                provideHttpClient(withInterceptors([apiAuthorization])),
                provideHttpClientTesting(),
            ],
        });
        session = TestBed.inject(AuthSession);
        backend = TestBed.inject(HttpTestingController);
        http = TestBed.inject(HttpClient);
    });

    afterEach(() => {
        vi.restoreAllMocks();
        sessionStorage.clear();
        backend.verify();
    });

    const config = {
        enabled: true,
        authority: 'https://login.example.invalid',
        clientId: 'sample-ui',
        scope: 'openid profile email',
        storageEnabled: false,
    };

    async function initializeOidc() {
        const ready = session.initialize();
        backend.expectOne('/api/auth/config').flush(config);
        await ready;
    }

    it('starts an authorization code flow with PKCE for an anonymous visitor', async () => {
        const signin = vi.spyOn(UserManager.prototype, 'signinRedirect').mockResolvedValue();
        await initializeOidc();
        expect(session.ready()).toBe(false);
        await session.redirect();
        expect(signin).toHaveBeenCalledOnce();
        const manager = signin.mock.contexts[0] as UserManager;
        expect(manager.settings).toMatchObject({
            authority: config.authority,
            client_id: config.clientId,
            response_type: 'code',
            disablePKCE: false,
            redirect_uri: location.origin + '/',
            post_logout_redirect_uri: location.origin + '/',
        });
    });

    it('restores a tab session and signs out through the same identity provider', async () => {
        const manager = new UserManager({
            authority: config.authority,
            client_id: config.clientId,
            redirect_uri: location.origin + '/',
            automaticSilentRenew: false,
            userStore: new WebStorageStateStore({ store: sessionStorage }),
        });
        await manager.storeUser(User.fromStorageString(JSON.stringify({ access_token: 'sample' })));
        const signout = vi.spyOn(UserManager.prototype, 'signoutRedirect').mockResolvedValue();
        await initializeOidc();
        expect(session.ready()).toBe(true);
        expect(session.user()?.access_token).toBe('sample');
        await session.redirect();
        expect(signout).toHaveBeenCalledOnce();
    });

    it('rejects unknown callback state and removes the code from the browser URL', async () => {
        history.replaceState(null, '', '/?code=example&state=missing');
        await initializeOidc();
        expect(session.ready()).toBe(false);
        expect(session.error()).toContain('tasdiqlab');
        expect(location.search).toBe('');
    });

    it('allows anonymous requests only after receiving explicit local configuration', async () => {
        const ready = session.initialize();
        expect(session.ready()).toBe(false);
        backend.expectOne('/api/auth/config').flush({ enabled: false });
        await ready;
        expect(session.ready()).toBe(true);
        http.get('/api/v1/schools').subscribe();
        const request = backend.expectOne('/api/v1/schools');
        expect(request.request.headers.has('Authorization')).toBe(false);
        request.flush({});
    });

    it('does not silently enter local mode on invalid or missing config', async () => {
        const ready = session.initialize();
        backend.expectOne('/api/auth/config').flush({ enabled: 'false' });
        await ready;
        expect(session.ready()).toBe(false);
        expect(session.error()).not.toBe('');
    });

    it('sends tokens only to same-origin API endpoints and clears a rejected session', () => {
        session.user.set(User.fromStorageString(JSON.stringify({ access_token: 'sample' })));
        for (const path of [
            'https://outside.invalid/api/data',
            '/api/auth/config',
            '/assets/image',
            '/api/../outside',
        ]) {
            http.get(path).subscribe();
            const request = backend.expectOne(path);
            expect(request.request.headers.has('Authorization')).toBe(false);
            request.flush({});
        }
        const path = location.origin + '/api/enterprise/identity';
        http.get(path).subscribe({ error: () => {} });
        const request = backend.expectOne(path);
        expect(request.request.headers.get('Authorization')).toBe('Bearer sample');
        expect(request.request.redirect).toBe('error');
        request.flush(null, { status: 401, statusText: 'Unauthorized' });
        expect(session.user()).toBeNull();
    });
});
