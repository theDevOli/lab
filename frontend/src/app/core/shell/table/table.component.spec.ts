import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { FormControl, FormGroup } from '@angular/forms';

import { TableComponent } from './table.component';

describe('TableComponent', () => {
  const client = (clientName: string, clientTaxId: string) => ({
    clientName,
    clientTaxId,
    details: { clientId: clientName },
  });

  // O Bootstrap entra pelo angular.json só no build, não nos testes.
  beforeEach(() => {
    (window as any).bootstrap = {
      Modal: class {
        hide() {}
        dispose() {}
      },
    };
  });

  function setup(onSubmitForm: Function = async () => true) {
    TestBed.configureTestingModule({
      imports: [TableComponent],
      providers: [provideHttpClient()],
    });
    const fixture = TestBed.createComponent(TableComponent);
    const inputs = {
      header: ['Nome', 'CPF/CNPJ'],
      datum: [
        client('José Andrade', '111.222.333-01'),
        client('Maria Santos', '999.888.777-66'),
      ],
      actions: [],
      title: 'Clientes',
      newRecord: 'Novo Cliente',
      modalForm: [],
      form: new FormGroup({ clientName: new FormControl('') }),
      onSubmitForm,
      permission: true,
    };
    for (const [key, value] of Object.entries(inputs))
      fixture.componentRef.setInput(key, value);
    fixture.detectChanges();
    return fixture;
  }

  const search = (fixture: ReturnType<typeof setup>, value: string) => {
    const input = fixture.nativeElement.querySelector('.search');
    input.value = value;
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
  };

  const names = (fixture: ReturnType<typeof setup>) =>
    fixture.componentInstance.paginatedDatum.map((data) => data.clientName);

  it('mostra o CPF embaixo do nome sem perder a pesquisa por ele', () => {
    const fixture = setup();
    fixture.componentRef.setInput('header', ['Nome']);
    fixture.componentRef.setInput('stackedKey', 'clientTaxId');
    fixture.detectChanges();

    const row = fixture.nativeElement.querySelector('tbody tr');
    expect(row.querySelectorAll('td:not(.actions)').length).toBe(1);
    expect(row.querySelector('small').textContent).toBe('111.222.333-01');

    search(fixture, '99988877766');
    expect(fixture.nativeElement.querySelector('tbody').textContent).toContain(
      'Maria Santos'
    );
  });

  it('encontra CPF sem pontuação e nome sem acento', () => {
    const fixture = setup();

    search(fixture, '11122233301');
    expect(names(fixture)).toEqual(['José Andrade']);

    search(fixture, 'jose');
    expect(names(fixture)).toEqual(['José Andrade']);
  });

  it('não procura nos dados que não aparecem na tela', () => {
    const fixture = setup();

    search(fixture, 'object');

    expect(names(fixture)).toEqual([]);
    expect(fixture.nativeElement.textContent).toContain('Nada encontrado');
  });

  it('mostra os dados novos mesmo com uma busca ativa', () => {
    const fixture = setup();
    search(fixture, '111.222');

    fixture.componentRef.setInput('datum', [
      client('José Atualizado', '111.222.333-01'),
    ]);
    fixture.detectChanges();

    expect(names(fixture)).toEqual(['José Atualizado']);
  });

  it('só fecha o modal quando o registro foi salvo', async () => {
    let saved = false;
    const { componentInstance: table } = setup(async () => saved);
    const close = spyOn(table.modal, 'close');

    await table.onModalSave(table.form());
    expect(close).not.toHaveBeenCalled();

    saved = true;
    await table.onModalSave(table.form());
    expect(close).toHaveBeenCalledTimes(1);
  });

  it('reserva uma vez só quando o botão recebe clique duplo', async () => {
    const fixture = setup();
    fixture.componentRef.setInput('title', 'Protocolo');
    fixture.detectChanges();
    const table = fixture.componentInstance;
    let finish = (_ok: boolean) => {};
    const post = spyOn(
      (table as any)._globalService,
      'postProtocolRequest'
    ).and.callFake(() => new Promise<boolean>((resolve) => (finish = resolve)));
    spyOn((table as any)._protocolService, 'getEntities').and.resolveTo();
    const button = fixture.nativeElement.querySelector('.spots button');
    const reserve = () => {
      table.quantity.nativeElement.value = '2';
      return table.addProtocolSpot(new Event('submit'));
    };

    const first = reserve();
    await reserve();
    fixture.detectChanges();
    expect(post).toHaveBeenCalledTimes(1);
    expect(button.disabled).toBeTrue();

    finish(true);
    await first;
    fixture.detectChanges();
    expect(button.disabled).toBeFalse();

    const next = reserve();
    finish(true);
    await next;
    expect(post).toHaveBeenCalledTimes(2);
  });

  it('edita o registro completo, e não abre quando ele não carrega', async () => {
    const fixture = setup();
    const table = fixture.componentInstance;
    const emit = spyOn(table.onSetForm, 'emit');
    const load = jasmine
      .createSpy()
      .and.resolveTo({ clientName: 'Ana', details: { results: [1] } });
    fixture.componentRef.setInput('hasOwnModal', true);
    fixture.componentRef.setInput('loadDetails', load);

    await Promise.all([table.onEditData({}), table.onEditData({})]);
    expect(load).toHaveBeenCalledTimes(1);
    expect(emit).toHaveBeenCalledTimes(1);
    expect(emit.calls.mostRecent().args[0].data.details.results).toEqual([1]);

    load.and.resolveTo(null);
    await table.onEditData({});
    expect(emit).toHaveBeenCalledTimes(1);
  });
});
