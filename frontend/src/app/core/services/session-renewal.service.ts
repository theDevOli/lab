import { inject, Injectable, NgZone, OnDestroy } from '@angular/core';

import { AuthenticationService } from './authentication.service';
import { Constants } from '../../shared/Utils/Constants';

// Renova a sessão só de quem está usando o sistema. Sem uso, ela vence.
@Injectable({
  providedIn: 'root',
})
export class SessionRenewalService implements OnDestroy {
  private _authenticationService = inject(AuthenticationService);
  private _zone = inject(NgZone);
  private _events = ['pointerdown', 'keydown', 'wheel'];
  private _nextCheck = 0;

  public start(): void {
    // Fora do Angular, para não redesenhar a tela a cada tecla.
    this._zone.runOutsideAngular(() =>
      this._events.forEach((event) =>
        document.addEventListener(event, this._onActivity, {
          capture: true,
          passive: true,
        })
      )
    );
  }

  ngOnDestroy(): void {
    this._events.forEach((event) =>
      document.removeEventListener(event, this._onActivity, { capture: true })
    );
  }

  private _onActivity = (): void => {
    const now = Date.now();
    if (now < this._nextCheck) return;
    if (!this._authenticationService.auth().isLogin) return;

    this._nextCheck = now + Constants.RENEW_SESSION_INTERVAL;

    if (this._authenticationService.isTokenNearExpiry())
      this._zone.run(() => this._authenticationService.renewSession());
  };
}
