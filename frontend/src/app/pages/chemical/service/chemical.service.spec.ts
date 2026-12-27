import { TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';

import { ChemicalService } from './chemical.service';
import { HttpService } from '../../../core/services/http.service';
import { NotificationsService } from '../../../core/services/notifications.service';
import { Constants } from '../../../shared/Utils/Constants';
import { ErrorMessage } from '../../../shared/Utils/ErrorMessage';
import { Utils } from '../../../shared/Utils/Utils';

describe('ChemicalService', () => {
  const day = (offset: number) => {
    const date = new Date();
    date.setDate(date.getDate() + offset);
    return `${Utils.dateFormatter(date, true)}T00:00:00`;
  };
  const acid = {
    chemicalId: 7,
    chemicalName: 'Ácido clorídrico',
    concentration: '37%',
    quantity: 1500.5,
    unit: 'mL',
    isPoliceControlled: true,
    isArmyControlled: true,
    entryDate: day(-30),
    expireDate: day(0),
    hazards: [2, 1],
  };
  const salt = {
    ...acid,
    chemicalId: 8,
    chemicalName: 'Acetato de cálcio',
    isPoliceControlled: false,
    isArmyControlled: false,
    expireDate: day(-1),
    hazards: [],
  };
  const hazards = [
    { hazardId: 2, hazardClass: 'GHS05', hazardName: 'corrosivas' },
    { hazardId: 1, hazardClass: 'GHS01', hazardName: 'explosivas' },
  ];

  let request: jasmine.Spy;
  let service: ChemicalService;

  beforeEach(async () => {
    request = jasmine
      .createSpy('makeRequestAsync')
      .and.callFake(async (_method: string, url: string) => ({
        data: url === Constants.HAZARD_END_POINT ? hazards : [acid, salt],
        error: null,
      }));
    TestBed.configureTestingModule({
      providers: [
        { provide: HttpService, useValue: { makeRequestAsync: request } },
      ],
    });
    service = TestBed.inject(ChemicalService);
    await service.getEntities();
  });

  function editForm() {
    const form = service.getFormGroup();
    service.setFormValues(form, {
      ...acid,
      entryDate: '2026-01-10',
      expireDate: '2027-01-10',
    });
    return form;
  }

  it('lista por nome, com controle, perigos e situação', () => {
    const [first, second] = service.entities();

    expect(first.chemicalName).toBe('Acetato de cálcio');
    expect(first.control).toBeNull();
    expect(first.hazardClasses).toBeNull();
    expect(first.expireStatus).toBe('Vencido');
    expect(second.stock).toBe('1.500,5 mL');
    expect(second.control).toBe('Polícia Federal e Exército');
    expect(second.hazardClasses).toBe('GHS01, GHS05');
    expect(second.expireStatus).toBe('No prazo');
  });

  it('envia os perigos marcados e o identificador na edição', () => {
    const form = editForm();
    form.get('hazard1')?.setValue(false);

    const body = service.getRequestBody(form, 7);

    expect(body.chemicalId).toBe(7);
    expect(body.hazards).toEqual([2]);
    expect(body.quantity).toBe(1500.5);
  });

  it('começa um reagente novo sem os perigos do anterior', () => {
    const form = editForm();
    form.reset();
    service.setFormValues(form);

    expect(form.get('hazard1')?.value).toBeFalse();
    expect(form.get('chemicalName')?.value).toBeNull();
  });

  it('exige validade depois da entrada, mesmo ao mudar a entrada', () => {
    const form = editForm();
    expect(form.valid).toBeTrue();

    form.get('entryDate')?.setValue('2027-01-10');
    expect(form.get('expireDate')?.errors?.['message']).toBeTruthy();

    form.get('entryDate')?.setValue('2026-01-10');
    expect(form.valid).toBeTrue();
  });

  it('explica quando o reagente já existe', async () => {
    const open = spyOn(
      TestBed.inject(NotificationsService),
      'openNotification'
    );
    request.and.rejectWith(new HttpErrorResponse({ status: 409 }));

    const saved = await service.makeEntityUpsertRequest(
      'POST',
      service.getRequestBody(editForm())
    );

    expect(saved).toBeFalse();
    expect(open.calls.mostRecent().args[0].notification).toBe(
      ErrorMessage.chemicalExists
    );
  });
});
