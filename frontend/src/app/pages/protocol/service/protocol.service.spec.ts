import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';

import { ProtocolService } from './protocol.service';
import { HttpService } from '../../../core/services/http.service';
import { GlobalDataService } from '../../../core/services/global-data.service';
import { NotificationsService } from '../../../core/services/notifications.service';

describe('ProtocolService', () => {
  let service: ProtocolService;
  let getPropertyOptions: jasmine.Spy;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient()] });
    service = TestBed.inject(ProtocolService);
    getPropertyOptions = spyOn(
      TestBed.inject(GlobalDataService),
      'getPropertyOptions'
    ).and.resolveTo();
  });

  it('trocar o cliente descarta a propriedade do cliente anterior', () => {
    const form = service.getFormGroup();
    form.patchValue({ clientId: 'a', propertyId: 1 });
    service.setPropertiesOnChange(form);

    form.get('clientId')?.setValue('b');

    expect(form.get('propertyId')?.value).toBeNull();
    expect(form.get('propertyId')?.invalid).toBeTrue();
    expect(getPropertyOptions).toHaveBeenCalledOnceWith('b' as any);
  });

  it('avisa que resultados serão apagados só ao trocar o tipo de laudo', () => {
    const form = service.getFormGroup();
    const data = { details: { catalogId: 1, results: [{}] } };

    form.patchValue({ catalogId: 1 });
    expect(service.willEraseResults({ form, data })).toBeFalse();

    form.patchValue({ catalogId: 2 });
    expect(service.willEraseResults({ form, data })).toBeTrue();
  });

  it('devolve os resultados já lançados ao salvar outra mudança', async () => {
    const results = [{ parameterId: 3, valueA: 5 }];
    const request = spyOn(
      TestBed.inject(HttpService),
      'makeRequestAsync'
    ).and.resolveTo({
      data: {
        protocolId: '0001/2025',
        clientTaxId: '',
        hasResults: true,
        results,
        crops: [1],
        catalogId: 1,
      },
    } as any);

    const data = await service.getEntity('0001/2025');
    expect(request.calls.mostRecent().args[1]).toMatch(/Protocol\/0001\/2025$/);

    const form = service.getFormGroup();
    form.patchValue({ protocolId: '0001/2025', totalPaid: 80 });
    expect(service.getRequestBody({ form, data }).results).toEqual(
      results as any
    );
  });

  it('sem os detalhes, avisa e não abre o protocolo', async () => {
    spyOn(TestBed.inject(HttpService), 'makeRequestAsync').and.rejectWith();
    const notify = spyOn(
      TestBed.inject(NotificationsService),
      'setFetchErrorNotification'
    );

    expect(await service.getEntity('0001/2025')).toBeNull();
    expect(notify).toHaveBeenCalledTimes(1);
  });

  it('exige o tipo de transação quando há valor pago', () => {
    const form = service.getFormGroup();
    service.setPaymentValidators(form);
    expect(form.get('transactionId')?.valid).toBeTrue();

    form.get('totalPaid')?.setValue(60);
    expect(form.get('transactionId')?.valid).toBeFalse();
  });

  describe('download do laudo', () => {
    const today = new Date(2026, 11, 27, 9);
    let getDocument: jasmine.Spy;

    beforeEach(() => {
      jasmine.clock().install().mockDate(today);
      getDocument = spyOn(
        TestBed.inject(HttpService),
        'getDocumentAsync'
      ).and.resolveTo();
    });

    afterEach(() => jasmine.clock().uninstall());

    const download = (reportDate: string | null) =>
      service.getReport({
        protocolId: '0001/2026',
        details: { reportId: 'r1', cashFlowId: 1, reportDate },
      } as any);

    it('é impedido, com erro, quando a data do laudo é futura', async () => {
      await download('2026-12-31T00:00:00');

      const toast = TestBed.inject(NotificationsService).toastNotifications();
      expect(getDocument).not.toHaveBeenCalled();
      expect(toast.toastType).toBe('error');
      expect(toast.notification.message).toContain('31/12/2026');
    });

    it('é permitido com data de hoje, passada ou vazia', async () => {
      await download('2026-12-27T00:00:00');
      await download('2026-12-26T00:00:00');
      await download(null);

      expect(getDocument).toHaveBeenCalledTimes(3);
    });
  });
});
