import { TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';

import { ReportTypeModalComponent } from './report-type-modal.component';
import { HttpService } from '../../../../core/services/http.service';
import { Constants } from '../../../../shared/Utils/Constants';

describe('ReportTypeModalComponent', () => {
  const type = {
    catalogId: 4,
    labelName: 'Análise Foliar',
    reportType: 'Foliar',
    sampleType: 'Folha',
    price: 50,
    layoutFile: 'Report_analise_foliar.cshtml',
    hasOwnLayout: false,
    legends: [{ unit: 'ND', description: 'Não detectado' }],
    parameters: [
      {
        parameterId: 9,
        parameterName: 'Ferro',
        inputQuantity: 1,
        unit: 'mg/kg',
        officialDoc: null,
        vmp: null,
        equation: 'x*2',
      },
    ],
  };
  let request: jasmine.Spy;
  let hide: jasmine.Spy;

  function setup() {
    hide = jasmine.createSpy('hide');
    // O Bootstrap entra pelo angular.json só no build, não nos testes.
    (window as any).bootstrap = {
      Modal: class {
        show() {}
        hide = hide;
        dispose() {}
      },
    };
    request = jasmine
      .createSpy('makeRequestAsync')
      .and.resolveTo({ data: [], error: null });
    TestBed.configureTestingModule({
      imports: [ReportTypeModalComponent],
      providers: [
        { provide: HttpService, useValue: { makeRequestAsync: request } },
      ],
    });
    const fixture = TestBed.createComponent(ReportTypeModalComponent);
    fixture.detectChanges();
    return fixture;
  }

  it('cadastra um tipo novo com os ensaios e a legenda', async () => {
    const { componentInstance: modal } = setup();
    modal.open();
    expect(modal.form.controls.parameters.length).toBe(1);

    modal.form.patchValue({
      labelName: ' Análise de Adubo ',
      reportType: 'Adubo',
      sampleType: 'Adubo',
      price: 80,
    });
    modal.form.controls.parameters.at(0).patchValue({
      parameterName: 'Silte',
      inputQuantity: 0,
      equation: 'x*2',
      unit: ' ',
    });
    modal.addLegend();
    modal.form.controls.legends
      .at(0)
      .setValue({ unit: '%', description: 'Porcentagem' });
    expect(modal.heading).toBe('Análise de Adubo em Adubo');
    await modal.onSave();

    const [method, url, body] = request.calls.first().args;
    expect(method).toBe('POST');
    expect(url).toBe(Constants.ANALYSIS_TYPE_END_POINT);
    expect(body.labelName).toBe('Análise de Adubo');
    expect(body.legends).toEqual([{ unit: '%', description: 'Porcentagem' }]);
    expect(body.parameters[0].unit).toBeNull();
    expect(body.parameters[0].equation).toBeNull();
    expect(hide).toHaveBeenCalled();
  });

  it('mantém o identificador do ensaio ao editar', async () => {
    const { componentInstance: modal } = setup();
    modal.open(type);
    expect(modal.hasChanges).toBeFalse();

    modal.addParameter();
    modal.form.controls.parameters.at(1).patchValue({ parameterName: 'Zinco' });
    await modal.onSave();

    const [method, url, body] = request.calls.first().args;
    expect(method).toBe('PUT');
    expect(url).toBe(`${Constants.ANALYSIS_TYPE_END_POINT}/4`);
    expect(body.parameters.map((p: any) => p.parameterId)).toEqual([9, null]);
  });

  it('não envia sem ensaio nem com campo vazio', async () => {
    const { componentInstance: modal } = setup();
    modal.open(type);
    modal.form.controls.labelName.setValue('  ');
    await modal.onSave();
    expect(modal.error).toContain('campos destacados');

    modal.form.controls.labelName.setValue('Foliar');
    modal.removeParameter(0);
    await modal.onSave();
    expect(modal.error).toContain('pelo menos um ensaio');
    expect(request).not.toHaveBeenCalled();
  });

  it('mostra o motivo da recusa e mantém a janela aberta', async () => {
    const fixture = setup();
    const modal = fixture.componentInstance;
    modal.open(type);
    request.and.rejectWith(
      new HttpErrorResponse({
        status: 409,
        error: { error: { message: 'Já existe um tipo de laudo.' } },
      })
    );
    await modal.onSave();
    fixture.detectChanges();

    expect(
      fixture.nativeElement.querySelector('[role=alert]').textContent
    ).toContain('Já existe');
    expect(hide).not.toHaveBeenCalled();
  });
});
