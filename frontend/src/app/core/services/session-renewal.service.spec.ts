import { TestBed } from '@angular/core/testing';
import { signal } from '@angular/core';
import { provideHttpClient } from '@angular/common/http';
import { Router } from '@angular/router';

import { AuthenticationService } from './authentication.service';
import { HttpService } from './http.service';
import { SessionRenewalService } from './session-renewal.service';

const MINUTE = 60 * 1000;
const START = new Date('2026-12-27T12:00:00Z');

const tokenFor = (minutes: number): string => {
  const exp = Math.floor(START.getTime() / 1000) + minutes * 60;
  return `x.${btoa(JSON.stringify({ userId: 'u1', exp }))}.x`;
};

describe('Renovação da sessão', () => {
  let authentication: AuthenticationService;
  let request: jasmine.Spy;

  beforeEach(() => {
    jasmine.clock().install().mockDate(START);
    TestBed.configureTestingModule({ providers: [provideHttpClient()] });
    authentication = TestBed.inject(AuthenticationService);
    spyOn(TestBed.inject(Router), 'navigate').and.resolveTo(true);
    request = spyOn(
      TestBed.inject(HttpService),
      'makeRequestAsync'
    ).and.resolveTo({ data: { token: 'novo' }, error: null } as any);
  });

  afterEach(() => {
    jasmine.clock().uninstall();
    localStorage.removeItem('token');
  });

  describe('durante o uso', () => {
    let isLogin: ReturnType<typeof signal<any>>;

    const press = () => document.dispatchEvent(new KeyboardEvent('keydown'));

    beforeEach(() => {
      isLogin = signal({ isLogin: true });
      authentication.auth = isLogin.asReadonly();
      TestBed.inject(SessionRenewalService).start();
    });

    it('renova uma vez por minuto quando o vencimento está próximo', () => {
      localStorage.setItem('token', tokenFor(29));
      press();
      press();
      expect(request).toHaveBeenCalledTimes(1);

      jasmine.clock().tick(MINUTE);
      localStorage.setItem('token', tokenFor(29));
      press();
      expect(request).toHaveBeenCalledTimes(2);
    });

    it('não renova com o vencimento longe, sem uso ou fora do sistema', () => {
      localStorage.setItem('token', tokenFor(40));
      press();
      expect(request).not.toHaveBeenCalled();

      jasmine.clock().tick(20 * MINUTE);
      expect(request).not.toHaveBeenCalled();

      isLogin.set({ isLogin: false });
      press();
      expect(request).not.toHaveBeenCalled();
    });
  });

  it('guarda o token novo', async () => {
    localStorage.setItem('token', 'antigo');
    await authentication.renewSession();
    expect(localStorage.getItem('token')).toBe('novo');
  });

  it('não refaz a sessão de quem saiu durante a renovação', async () => {
    localStorage.setItem('token', 'antigo');
    const renewal = authentication.renewSession();
    authentication.logout();
    await renewal;
    expect(localStorage.getItem('token')).toBeNull();
  });

  it('falha de rede mantém a sessão e recusa da API encerra', async () => {
    localStorage.setItem('token', 'antigo');
    request.and.rejectWith({ status: 0 });
    await authentication.renewSession();
    expect(localStorage.getItem('token')).toBe('antigo');

    request.and.rejectWith({ status: 401 });
    await authentication.renewSession();
    expect(localStorage.getItem('token')).toBeNull();
  });
});
