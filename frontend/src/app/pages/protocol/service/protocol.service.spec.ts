import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';

import { ProtocolService } from './protocol.service';
import { GlobalDataService } from '../../../core/services/global-data.service';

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

  it('exige o tipo de transação quando há valor pago', () => {
    const form = service.getFormGroup();
    service.setPaymentValidators(form);
    expect(form.get('transactionId')?.valid).toBeTrue();

    form.get('totalPaid')?.setValue(60);
    expect(form.get('transactionId')?.valid).toBeFalse();
  });
});
