import { Component, effect, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';

import { LoaderService } from './core/services/loader.service';
import { LoaderComponent } from './core/shell/loader/loader.component';
import { HeaderComponent } from './core/shell/header/header.component';
import { AuthenticationService } from './core/services/authentication.service';
import { SessionRenewalService } from './core/services/session-renewal.service';
import { ToastComponent } from './core/shell/toast/toast.component';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [
    RouterOutlet,
    HeaderComponent,
    LoaderComponent,
    ToastComponent,
  ],
  templateUrl: './app.component.html',
  styleUrl: './app.component.scss',
})
export class AppComponent {
  private readonly _authenticationService = inject(AuthenticationService);

  public isLoading: boolean = true;
  public isLogin: boolean = false;

  constructor(private loaderService: LoaderService) {
    inject(SessionRenewalService).start();

    effect(() => {
      this.isLoading = this.loaderService.loading();
      this.isLogin = this._authenticationService.auth().isLogin;
    });
  }
}
