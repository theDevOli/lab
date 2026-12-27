import { TestBed } from '@angular/core/testing';

import { ReportTypeComponent } from './report-type.component';
import { HttpService } from '../../../core/services/http.service';
import { AuthenticationService } from '../../../core/services/authentication.service';

describe('ReportTypeComponent', () => {
  afterEach(() => localStorage.removeItem('token'));

  function setup(role: string) {
    const bytes = new TextEncoder().encode(JSON.stringify({ role, exp: 4e9 }));
    const payload = btoa(String.fromCharCode(...bytes))
      .replace(/\+/g, '-')
      .replace(/\//g, '_')
      .replace(/=/g, '');
    (window as any).bootstrap = { Modal: class { dispose() {} } };
    TestBed.configureTestingModule({
      imports: [ReportTypeComponent],
      providers: [
        {
          provide: HttpService,
          useValue: { makeRequestAsync: async () => ({ data: [] }) },
        },
      ],
    });
    TestBed.inject(AuthenticationService).setToken(`e30.${payload}.x`);
    const fixture = TestBed.createComponent(ReportTypeComponent);
    fixture.detectChanges();
    return fixture.nativeElement.querySelector('.toolbar-end').textContent;
  }

  for (const role of ['admin', 'químico'])
    it(`deixa o perfil ${role} cadastrar`, () =>
      expect(setup(role)).toContain('Novo Tipo de Laudo'));

  it('deixa a recepção só consultar', () =>
    expect(setup('recepção')).not.toContain('Novo Tipo de Laudo'));
});
