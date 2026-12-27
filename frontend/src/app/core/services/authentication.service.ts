import { inject, Injectable, signal } from '@angular/core';
import { Authentication } from '../../shared/models/Authentication.model';
import { Router } from '@angular/router';
import { jwtDecode } from 'jwt-decode';

import { HttpService } from './http.service';
import { LoaderService } from './loader.service';
import { NotificationsService } from './notifications.service';

import { Utils } from '../../shared/Utils/Utils';
import { ILogin } from '../../shared/interfaces/ILogin.interface';
import { IToken } from '../../shared/interfaces/IToken.interface';
import { IAuthGet } from '../../shared/api-contracts/IAuthGet.interface';
import { Constants } from '../../shared/Utils/Constants';
import { ApiResponse } from '../../shared/models/ApiResponse.model';
import { ErrorMessage } from '../../shared/Utils/ErrorMessage';
import { AppNotification } from '../../shared/models/AppNotification.model';
import { IAuthenticationGet } from '../../shared/api-contracts/IAuthenticationGet.interface';
import { User } from '../../shared/models/User.model';

@Injectable({
  providedIn: 'root',
})
export class AuthenticationService {
  private _router = inject(Router);
  private _httpService = inject(HttpService);
  private _notificationsService = inject(NotificationsService);
  private _loaderService = inject(LoaderService);
  private _auth = signal<Authentication>(Authentication.getUnauthenticated());

  public auth = this._auth.asReadonly();

  public async login(login: ILogin): Promise<void> {
    try {
      this._loaderService.setLoading();
      localStorage.removeItem('token');

      const response = await this._httpService.makeRequestAsync<IAuthGet>(
        'POST',
        Constants.LOGIN_END_POINT,
        login
      );

      if (Utils.isRequestFailure(response)) return;
      const token: string = response?.data.token!;

      this.setToken(token);

      this._router.navigate(['/home']);
    } catch (error: any) {
      const message =
        error.status === 0 || error.status >= 500
          ? ErrorMessage.fetchError
          : error.status === 403
          ? ErrorMessage.inactive
          : ErrorMessage.unauthorized;

      this._notificationsService.openNotification(new AppNotification(message));
    } finally {
      this._loaderService.setLoading();
    }
  }

  public async autoLogin(): Promise<void> {
    try {
      this._loaderService.setLoading();

      const response = await this.refreshToken();
      if (Utils.isRequestFailure(response)) {
        localStorage.removeItem('token');
        return;
      }

      const token: string = response?.data.token!;

      this.setToken(token);

      this._router.navigate(['/home']);
    } catch (error: any) {
      if (error.status === 401) this.expireSession();
      else this._notificationsService.setFetchErrorNotification();
    } finally {
      this._loaderService.setLoading();
    }
  }

  private async setUser(token: string): Promise<User | null> {
    const decodedToken = this.getDecodedToken();
    if (!decodedToken) return null;
    const { userId } = decodedToken;
    const authentication =
      await this._httpService.makeRequestAsync<IAuthenticationGet>(
        'GET',
        `${Constants.AUTHENTICATION_END_POINT}/${userId}`
      );
    const updateAuth = Authentication.fromInterface(
      authentication?.data,
      token,
      userId
    );

    this._auth.set(updateAuth);

    return updateAuth.user;
  }

  public logout(): void {
    this._auth.set(Authentication.getUnauthenticated());
    localStorage.removeItem('token');
    this._router.navigate(['/login']);
  }

  public expireSession(): void {
    // Vários pedidos podem falhar juntos; só o primeiro encerra a sessão.
    if (!this.getToken()) return;

    this.logout();
    this._notificationsService.openNotification(
      new AppNotification(ErrorMessage.sessionExpired, 'info')
    );
  }

  public async isAuthenticated(): Promise<boolean> {
    try {
      const token = this.getToken();
      const data = { token };
      const response = await this._httpService.makeRequestAsync<IAuthGet>(
        'POST',
        Constants.TOKEN_VALIDATOR_END_POINT,
        data
      );
      if (!response?.data) return false;
      await this.setUser(token!);
      return true;
    } catch (error) {
      return false;
    }
  }

  public setToken(token: string): void {
    localStorage.setItem('token', token);
  }

  public getToken(): string | null {
    const tokenStr = localStorage.getItem('token');
    if (!tokenStr) return null;
    return tokenStr;
  }

  public isTokenExpired(): boolean {
    try {
      const decodedToken = this.getDecodedToken();
      if (!decodedToken) return false;

      const now = Math.floor(Date.now() / 1000);
      return decodedToken.exp < now;
    } catch (error) {
      return false;
    }
  }

  public isTokenNearExpiry(): boolean {
    try {
      const decodedToken = this.getDecodedToken();
      if (!decodedToken) return false;

      const remaining = decodedToken.exp * 1000 - Date.now();
      return remaining < Constants.RENEW_SESSION_BEFORE;
    } catch (error) {
      return false;
    }
  }

  // Roda em segundo plano: uma falha de rede não interrompe quem está usando.
  public async renewSession(): Promise<void> {
    const current = this.getToken();

    try {
      const response = await this.refreshToken();
      const renewed = response?.data?.token;

      // A pessoa pode ter saído enquanto a resposta não chegava.
      if (renewed && this.getToken() === current) this.setToken(renewed);
    } catch (error: any) {
      if (error.status === 401 && this.getToken() === current)
        this.expireSession();
    }
  }

  public async refreshToken(): Promise<ApiResponse<IAuthGet> | null> {
    const token = this.getToken();
    const data = { refreshToken: token };
    const response = await this._httpService.makeRequestAsync<IAuthGet>(
      'POST',
      Constants.REFRESH_END_POINT,
      data
    );
    return response;
  }

  public hasRole(...roles: string[]): boolean {
    const role = this.getDecodedToken()?.role;
    return !!role && roles.includes(role);
  }

  private getDecodedToken(): IToken | null {
    const token = this.getToken();
    if (!token) return null;

    return jwtDecode<IToken>(token);
  }
}
