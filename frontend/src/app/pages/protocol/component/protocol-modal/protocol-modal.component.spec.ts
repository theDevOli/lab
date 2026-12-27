import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';

import { ProtocolModalComponent } from './protocol-modal.component';
import { ProtocolService } from '../../service/protocol.service';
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

  async function setup(
    save = async () => true,
    protocolId = '0002/2026',
    reportId: string | null = null
  ) {
    TestBed.configureTestingModule({
      imports: [ProtocolModalComponent],
      providers: [provideHttpClient()],
    });
    const globalData = TestBed.inject(GlobalDataService);
    spyOn(globalData, 'updateClientAndPropertyOptions').and.resolveTo();
    spyOn(globalData, 'getPropertyOptions').and.resolveTo();
    (globalData as any)._parameter.set([
      { parameterId: 11, parameterName: 'Areia', catalogId: 1, inputQuantity: 2 },
      { parameterId: 12, parameterName: 'pH', catalogId: 1, inputQuantity: 1 },
    ]);

    const fixture = TestBed.createComponent(ProtocolModalComponent);
    fixture.componentRef.setInput('save', save);
    fixture.detectChanges();

    const details = {
      reportId,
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
        protocolId,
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

  it('guarda os insumos informados e volta ao automático ao apagar', async () => {
    const { componentInstance: modal } = await setup();
    const type = (field: any, value: string) =>
      modal.onInform(4, 'base', field, { target: { value } } as any);
    modal.form.get('catalogId')?.setValue(3);
    modal.onSetCrops([4]);
    const before = modal.pendingChanges;
    expect(modal.informedCrops.length).toBe(1);

    type('formulation', '00-20-20');
    expect(modal.form.get('recommendations')?.errors?.['message']).toContain(
      'informe a correção'
    );
    type('quantityInHa', '330.5');
    expect(modal.form.get('recommendations')?.value).toEqual([
      {
        cropId: 4,
        base: { formulation: '00-20-20', quantityInHa: 330.5, quantityInTarefa: null },
        cover: null,
      },
    ]);
    expect(modal.form.get('recommendations')?.valid).toBeTrue();
    expect(modal.pendingChanges).toBe(before + 1);

    type('formulation', '');
    type('quantityInHa', '');
    expect(modal.form.get('recommendations')?.value).toEqual([]);
    expect(modal.pendingChanges).toBe(before);
  });

  it('fora do prazo só deixa mudar o pagamento', async () => {
    const { componentInstance: modal, nativeElement } = await setup(
      undefined,
      `0002/${new Date().getFullYear() - 4}`
    );
    const enabled = Object.entries(modal.form.controls)
      .filter(([, control]) => control.enabled)
      .map(([name]) => name);

    expect(enabled.sort()).toEqual(['paymentDate', 'totalPaid', 'transactionId']);
    expect(nativeElement.querySelector('#periodClosed')).not.toBeNull();
    expect(nativeElement.querySelector('#changeClient')).toBeNull();
    expect(nativeElement.querySelector('app-chip-input')).toBeNull();
    expect(nativeElement.querySelector('#cropNames')).not.toBeNull();
  });

  it('mostra o que foi retificado e avisa quando não carrega', async () => {
    const load = spyOn(ProtocolService.prototype, 'getRectifications');
    load.and.resolveTo([
      {
        date: '2026-12-27T10:30:00',
        userName: 'Ana',
        changes: [{ field: 'pH', before: '6,00', after: null }],
      },
    ]);
    const fixture = await setup(undefined, undefined, 'r1');
    fixture.detectChanges();
    const text = () =>
      fixture.nativeElement.querySelector('#rectifications').textContent;
    expect(text()).toMatch(/27\/12\/2026 às 10:30 ·\s+Ana/);
    expect(text()).toMatch(/pH: de 6,00 para\s+vazio/);

    fixture.componentInstance.rectifications = null;
    fixture.detectChanges();
    expect(text()).toContain('Não foi possível carregar');
  });

  it('abre em branco para um protocolo novo, com as datas de hoje', async () => {
    const save = jasmine.createSpy().and.resolveTo(true);
    const fixture = await setup(save);
    const modal = fixture.componentInstance;
    await modal.open({ method: 'POST', data: null, toUpdateData: null });
    fixture.detectChanges();

    expect(modal.heading).toBe('Novo protocolo');
    expect(modal.isChangingClient).toBeTrue();
    expect(modal.pendingChanges).toBe(0);
    expect(modal.form.get('entryDate')?.value).toBeTruthy();
    expect(modal.form.get('clientId')?.value).toBeNull();
    expect(fixture.nativeElement.querySelector('#openResults')).toBeNull();

    await modal.onSave();
    expect(save).not.toHaveBeenCalled();
    expect(modal.errors.length).toBe(3);

    modal.form.patchValue({ clientId: 'c1', catalogId: 1 });
    modal.form.patchValue({ propertyId: 1 });
    await modal.onSave();
    expect(save.calls.mostRecent().args[0].data.protocolId).toBe('');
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
