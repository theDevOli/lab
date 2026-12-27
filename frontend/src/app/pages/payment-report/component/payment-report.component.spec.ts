import { ComponentFixture, fakeAsync, flush, TestBed, tick } from '@angular/core/testing';

import { PaymentReportComponent } from './payment-report.component';
import { HttpService } from '../../../core/services/http.service';
import { AuthenticationService } from '../../../core/services/authentication.service';

describe('PaymentReportComponent', () => {
  let fixture: ComponentFixture<PaymentReportComponent>;
  let http: jasmine.SpyObj<HttpService>;

  const total = (label: string, paid: number, pending: number, partnerId: string | null = label) =>
    ({ label, paid, pending, partnerId });
  const report = (partners = [total('Bia', 90, 60), total('Ana', 40, 0)]) => ({
    paid: 130,
    pending: 60,
    oldestDays: 301,
    years: [2026, 2024],
    partners,
    periods: [total('Jan', 130, 60, null)],
    debts: [
      {
        protocolId: '0001/2026',
        partnerName: 'Bia',
        clientName: 'Cliente',
        entryDate: '2026-03-01T00:00:00',
        price: 100,
        paid: 40,
        pending: 60,
        daysOpen: 301,
      },
    ],
  });

  afterEach(() => localStorage.removeItem('token'));

  function setup(role: string, data = report()) {
    const payload = btoa(unescape(encodeURIComponent(JSON.stringify({ role, exp: 4e9 }))))
      .replace(/\+/g, '-')
      .replace(/\//g, '_')
      .replace(/=/g, '');
    http = jasmine.createSpyObj('HttpService', ['makeRequestAsync', 'getDocumentAsync']);
    http.makeRequestAsync.and.resolveTo({ data } as any);
    http.getDocumentAsync.and.resolveTo();
    TestBed.configureTestingModule({
      imports: [PaymentReportComponent],
      providers: [{ provide: HttpService, useValue: http }],
    });
    TestBed.inject(AuthenticationService).setToken(`e30.${payload}.x`);
    fixture = TestBed.createComponent(PaymentReportComponent);
    update();
  }

  function update() {
    fixture.detectChanges();
    tick();
    fixture.detectChanges();
  }

  const all = (selector: string): HTMLElement[] => [
    ...fixture.nativeElement.querySelectorAll(selector),
  ];

  function choose(selector: string, value: string) {
    const select = all(selector)[0] as HTMLSelectElement;
    select.value = value;
    select.dispatchEvent(new Event('change'));
    update();
  }

  it('mostra totais, barras e pendências', fakeAsync(() => {
    setup('recepção');

    expect(all('.row-bar').length).toBe(2);
    expect(all('.row-bar')[0].textContent).toContain('Falta');
    expect(all('.row-bar')[1].textContent).toContain('Em dia');
    expect(all('tbody tr').length).toBe(1);
    expect(all('tbody tr')[0].textContent).toContain('301 dias');
  }));

  it('só oferece o PDF com um projetista escolhido', fakeAsync(() => {
    setup('admin');
    expect(all('.toolbar-end button').length).toBe(0);

    choose('#paymentPartner', 'Bia');
    expect(http.makeRequestAsync.calls.mostRecent().args[3]).toEqual({
      year: new Date().getFullYear(),
      partnerId: 'Bia',
    });
    expect(all('.row-bar').length).toBe(1);

    choose('#paymentYear', '');
    all('.toolbar-end button')[0].click();
    tick();
    const [url, name] = http.getDocumentAsync.calls.mostRecent().args;
    expect(url).toMatch(/\/PaymentReport\/Bia\/PDF$/);
    expect(name).toBe('pagamentos-bia-todos-os-anos');
  }));

  it('mostra ao projetista só o que é dele', fakeAsync(() => {
    setup('projetista', report([total('Bia', 90, 60)]));

    expect(all('#paymentPartner').length).toBe(0);
    expect(all('th').some((th) => th.textContent === 'Projetista')).toBeFalse();
    expect(all('.toolbar-end button').length).toBe(1);
  }));

  it('junta os demais quando há muitos projetistas', fakeAsync(() => {
    setup('admin', report(Array.from({ length: 13 }, (_, i) => total(`P${i}`, 10, 5))));

    expect(all('.row-bar').length).toBe(10);
    expect(all('.row-bar')[9].textContent).toContain('Outros 4');
    expect(all('#paymentPartner option').length).toBe(14);
  }));

  it('apaga os números antigos quando o pedido falha', fakeAsync(() => {
    setup('admin');
    http.makeRequestAsync.and.rejectWith(new Error());

    choose('#paymentYear', '2024');

    expect(all('.content').length).toBe(0);
    // O aviso de erro some sozinho depois de alguns segundos.
    flush();
  }));
});
