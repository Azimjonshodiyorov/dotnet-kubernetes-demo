import { Component, inject } from '@angular/core';
import { AuthSession } from './auth/auth-session';
import { CatalogComponent } from './catalog/catalog.component';
import { EnterpriseComponent } from './enterprise/enterprise.component';

@Component({
    selector: 'app-root',
    imports: [CatalogComponent, EnterpriseComponent],
    templateUrl: './app.component.html',
    styleUrl: './app.component.css',
})
export class AppComponent {
    readonly session = inject(AuthSession);

    constructor() {
        void this.session.initialize();
    }
}
