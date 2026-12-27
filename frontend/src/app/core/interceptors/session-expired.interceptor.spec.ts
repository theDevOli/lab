import { TestBed } from '@angular/core/testing';
import {
  HttpClient,
  provideHttpClient,
  withInterceptors,
} from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { Router } from '@angular/router';

import { sessionExpiredInterceptor } from './session-expired.interceptor';
import { NotificationsService } from '../services/notifications.service';
import { ErrorMessage } from '../../shared/Utils/ErrorMessage';

describe('sessionExpiredInterceptor', () => {
  let http: HttpClient;
  let controller: HttpTestingController;
  let notifications: NotificationsService;
  let navigate: jasmine.Spy;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([sessionExpiredInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpClient);
    controller = TestBed.inject(HttpTestingController);
    notifications = TestBed.inject(NotificationsService);
    navigate = spyOn(TestBed.inject(Router), 'navigate').and.resolveTo(true);
    localStorage.setItem('token', 'x');
  });

  afterEach(() => localStorage.removeItem('token'));

  const fail = (url: string, status: number, body: any): void => {
    http.get(url).subscribe({ error: () => {} });
    controller.expectOne(url).flush(body, { status, statusText: 'erro' });
  };

  it('token recusado leva ao login uma vez só e mantém o aviso', () => {
    fail('/a', 401, null);
    fail('/b', 401, null);
    notifications.setFetchErrorNotification();

    expect(localStorage.getItem('token')).toBeNull();
    expect(navigate).toHaveBeenCalledOnceWith(['/login']);
    expect(notifications.toastNotifications().notification).toBe(
      ErrorMessage.sessionExpired
    );
  });

  it('401 com mensagem da API e outros erros não encerram a sessão', () => {
    fail('/a', 401, { data: null, error: { message: 'senha errada' } });
    fail('/b', 403, null);
    fail('/c', 500, null);

    expect(localStorage.getItem('token')).toBe('x');
    expect(navigate).not.toHaveBeenCalled();
  });
});
