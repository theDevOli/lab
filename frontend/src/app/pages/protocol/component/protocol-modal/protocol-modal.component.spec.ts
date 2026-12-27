import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';

import { ProtocolModalComponent } from './protocol-modal.component';
import { GlobalDataService } from '../../../../core/services/global-data.service';

describe('ProtocolModalComponent', () => {
  beforeEach(() => {
    // O Bootstrap entra pelo angular.json só no build, não nos testes.
    (window as any).bootstrap = {
      Modal: class {
        show() {}
        hide() {}
        dispose() {}
      },
    };
  });

  async function setup(save = async () => true) {
    TestBed.configureTestingModule({
      imports: [ProtocolModalComponent],
      providers: [provideHttpClient()],
    });
    const globalData = TestBed.inject(GlobalDataService);
    spyOn(globalData, 'updateClientAndPropertyOptions').and.resolveTo();
    (globalData as any)._parameter.set([
      { parameterId: 11, parameterName: 'Areia', catalogId: 1, inputQuantity: 2 },
      { parameterId: 12, parameterName: 'pH', catalogId: 1, inputQuantity: 1 },
    ]);

    const fixture = TestBed.createComponent(ProtocolModalComponent);
    fixture.componentRef.setInput('save', save);
    fixture.detectChanges();

    const details = {
      clientId: 'c1',
      propertyId: 1,
      catalogId: 1,
      price: 100,
      totalPaid: 60,
      transactionId: 2,
      results: [
        { parameterId: 11, valueA: 12, valueB: 0 },
        { parameterId: 12, valueA: 6 },
      ],
    };
    await fixture.componentInstance.open({
      method: 'PUT',
      data: {
        protocolId: '0002/2026',
        clientName: 'José',
        clientTaxId: '111.222.333-01',
        isPaid: 'Falta R$ 40,00',
        reportStatus: 'Pronto',
        details,
      },
      toUpdateData: {
        ...details,
        entryDate: '2020-01-01',
        reportDate: '2020-01-04',
      },
    });
    return fixture;
  }

  it('calcula quanto falta enquanto o valor é digitado', async () => {
    const { componentInstance: modal } = await setup();
    expect(modal.balance?.label).toContain('40,00');

    modal.form.get('totalPaid')?.setValue(100);
    expect(modal.balance?.isPaid).toBeTrue();
    expect(modal.pendingChanges).toBe(1);
  });

  it('só envia resultados quando algum mudou, e exige todos', async () => {
    const { componentInstance: modal } = await setup();
    const { form } = modal;
    expect(form.get('11ValueB')?.value).toBe(0);
    expect(form.get('toUpdateValue')?.value).toBeFalse();

    form.get('12ValueA')?.setValue(null);
    modal.onChangeResults();
    expect(form.get('toUpdateValue')?.value).toBeTrue();
    expect(form.invalid).toBeTrue();

    form.get('12ValueA')?.setValue(6);
    modal.onChangeResults();
    expect(form.get('toUpdateValue')?.value).toBeFalse();
    expect(form.valid).toBeTrue();
  });

  it('recusar o aviso mantém o tipo de laudo e o preço', async () => {
    const { componentInstance: modal } = await setup();
    spyOn(window, 'confirm').and.returnValue(false);

    modal.form.get('catalogId')?.setValue(2);
    modal.onChangeCatalog();

    expect(modal.form.get('catalogId')?.value).toBe(1);
    expect(modal.form.get('price')?.value).toBe(100);
  });

  it('não salva com campo obrigatório vazio e diz qual é', async () => {
    const save = jasmine.createSpy().and.resolveTo(true);
    const { componentInstance: modal } = await setup(save);
    modal.form.get('propertyId')?.setValue(null);

    await modal.onSave();

    expect(save).not.toHaveBeenCalled();
    expect(modal.errors.join()).toContain('Propriedade');
    expect(modal.isChangingClient).toBeTrue();
  });
});
