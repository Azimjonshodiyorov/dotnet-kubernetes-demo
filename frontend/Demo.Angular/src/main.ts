import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { bootstrapApplication } from '@angular/platform-browser';
import { AppComponent } from './app.component';
import { apiAuthorization } from './auth/auth-session';

bootstrapApplication(AppComponent, {
    providers: [provideHttpClient(withInterceptors([apiAuthorization]))],
});
