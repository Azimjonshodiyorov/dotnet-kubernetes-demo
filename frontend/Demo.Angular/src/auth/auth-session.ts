import { HttpClient, HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import type { User, UserManager } from 'oidc-client-ts';
import { firstValueFrom, tap } from 'rxjs';

interface AuthConfig {
    enabled: boolean;
    authority: string;
    clientId: string;
    scope: string;
    storageEnabled: boolean;
}

const configUrl = '/api/auth/config';

@Injectable({ providedIn: 'root' })
export class AuthSession {
    private readonly http = inject(HttpClient);
    private manager?: UserManager;
    readonly user = signal<User | null>(null);
    readonly config = signal<AuthConfig | null>(null);
    readonly pending = signal(false);
    readonly error = signal('');
    readonly ready = computed(() => this.config()?.enabled === false || !!this.user());

    async initialize() {
        if (this.pending()) return;
        this.pending.set(true);
        this.error.set('');
        const url = new URL(location.href);
        const isCallback = url.searchParams.has('code') || url.searchParams.has('error');
        if (isCallback) history.replaceState(null, '', '/');

        try {
            const config = await firstValueFrom(
                this.http.get<AuthConfig>(configUrl, {
                    timeout: 10000,
                    cache: 'no-store',
                    redirect: 'error',
                })
            );
            if (typeof config?.enabled !== 'boolean') throw new Error('Invalid auth configuration');
            if (config.enabled) {
                if (!config.authority || !config.clientId || !config.scope) {
                    throw new Error('Incomplete identity provider settings');
                }
                const { UserManager, WebStorageStateStore } = await import('oidc-client-ts');
                const store = new WebStorageStateStore({ store: sessionStorage });
                this.manager = new UserManager({
                    authority: config.authority,
                    client_id: config.clientId,
                    scope: config.scope,
                    response_type: 'code',
                    response_mode: 'query',
                    disablePKCE: false,
                    redirect_uri: location.origin + '/',
                    post_logout_redirect_uri: location.origin + '/',
                    // Only use a refresh token for renewal. The app root is not an iframe callback.
                    silent_redirect_uri: '',
                    automaticSilentRenew: true,
                    userStore: store,
                    stateStore: store,
                });
                this.manager.events.addUserLoaded((user) => this.user.set(user));
                this.manager.events.addUserUnloaded(() => this.user.set(null));
                this.manager.events.addAccessTokenExpired(() => this.expire());
                if (isCallback) {
                    await this.manager.signinRedirectCallback(url.href);
                } else {
                    const user = await this.manager.getUser();
                    if (user?.expired) await this.expire();
                    else this.user.set(user);
                }
            }
            this.config.set(config);
        } catch {
            this.manager?.stopSilentRenew();
            this.user.set(null);
            this.error.set(
                isCallback
                    ? 'Kirishni tasdiqlab bo‘lmadi. Qayta urinib ko‘ring.'
                    : 'Kirish sozlamalarini olib bo‘lmadi. Ulanishni tekshiring.'
            );
        } finally {
            this.pending.set(false);
        }
    }

    async redirect() {
        if (!this.manager || this.pending()) return;
        this.pending.set(true);
        this.error.set('');
        const signingOut = !!this.user();
        try {
            if (signingOut) await this.manager.signoutRedirect();
            else await this.manager.signinRedirect();
        } catch {
            this.error.set(
                signingOut
                    ? 'Tizimdan chiqish yakunlanmadi. Kirish provayderidagi sessiya faol bo‘lishi mumkin.'
                    : 'Kirish sahifasini ochib bo‘lmadi. Qayta urinib ko‘ring.'
            );
            this.pending.set(false);
        }
    }

    async expire() {
        this.user.set(null);
        this.error.set('Sessiya tugadi. Qayta kiring.');
        await this.manager?.removeUser();
    }
}

export const apiAuthorization: HttpInterceptorFn = (request, next) => {
    const url = new URL(request.url, document.baseURI);
    if (
        url.origin !== location.origin ||
        !url.pathname.startsWith('/api/') ||
        url.pathname === configUrl
    ) {
        return next(request);
    }

    const session = inject(AuthSession);
    const token = session.user()?.access_token;
    if (!token) return next(request);

    return next(
        request.clone({
            setHeaders: { Authorization: 'Bearer ' + token },
            redirect: 'error',
        })
    ).pipe(
        tap({
            error: (error: HttpErrorResponse) => {
                if (error.status === 401 && session.user()?.access_token === token)
                    void session.expire();
            },
        })
    );
};
