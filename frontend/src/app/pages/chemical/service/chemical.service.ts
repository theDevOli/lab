import { inject, Injectable, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { FormControl, FormGroup, Validators } from '@angular/forms';

import { Utils } from '../../../shared/Utils/Utils';
import { Constants } from '../../../shared/Utils/Constants';
import { ErrorMessage } from '../../../shared/Utils/ErrorMessage';
import { SuccessMessage } from '../../../shared/Utils/SuccessMessage';
import { AppNotification } from '../../../shared/models/AppNotification.model';
import { IService } from '../../../shared/interfaces/IService.interface';
import { IModalForm } from '../../../shared/interfaces/IModalForm.interface';
import { IHazardGet } from '../../../shared/api-contracts/IHazardGet.interface';
import { IChemicalGet } from '../../../shared/api-contracts/IChemicalGet.interface';
import { IChemicalUpsert } from '../../../shared/api-contracts/IChemicalUpsert.interface';
import { IChemicalDetails } from '../../../shared/interfaces/IChemicalDetails.interface';
import { afterDateValidator } from '../../../shared/validator/afterDate.validator';

import { HttpService } from '../../../core/services/http.service';
import { LoaderService } from '../../../core/services/loader.service';
import { NotificationsService } from '../../../core/services/notifications.service';

@Injectable({
  providedIn: 'root',
})
export class ChemicalService implements IService {
  private _httpService = inject(HttpService);
  private _loaderService = inject(LoaderService);
  private _notificationService = inject(NotificationsService);

  public entities = signal<IChemicalDetails[]>([]);
  private _hazards = signal<IHazardGet[]>([]);

  public async getEntities(): Promise<void> {
    try {
      this._loaderService.setLoading();
      const [chemicalRes, hazardRes] = await Promise.all([
        this._httpService.makeRequestAsync<IChemicalGet[]>(
          'GET',
          Constants.CHEMICAL_END_POINT
        ),
        this._httpService.makeRequestAsync<IHazardGet[]>(
          'GET',
          Constants.HAZARD_END_POINT
        ),
      ]);
      if (!chemicalRes?.data || !hazardRes?.data) return;

      this._hazards.set(
        [...hazardRes.data].sort((a, b) => a.hazardId - b.hazardId)
      );
      this.entities.set(
        chemicalRes.data
          .map((chemical) => this.toDetails(chemical))
          .sort((a, b) => a.chemicalName.localeCompare(b.chemicalName))
      );
    } catch (error) {
      this._notificationService.setFetchErrorNotification();
    } finally {
      this._loaderService.setLoading();
    }
  }

  public getHeader(): string[] {
    return [
      'Reagente',
      'Concentração',
      'Estoque',
      'Controlado por',
      'Perigos',
      'Validade',
      'Situação',
    ];
  }

  public getModalForm(): IModalForm[] {
    return [
      {
        tabName: 'Reagente',
        tabId: 'chemical',
        data: [
          {
            type: 'text',
            nameId: 'chemicalName',
            label: 'Nome do Reagente',
            placeholder: 'Ácido clorídrico',
          },
          {
            type: 'text',
            nameId: 'concentration',
            label: 'Concentração',
            placeholder: '37%',
          },
          {
            type: 'number',
            nameId: 'quantity',
            label: 'Quantidade em estoque',
            placeholder: '500',
            min: 0,
          },
          {
            type: 'text',
            nameId: 'unit',
            label: 'Unidade',
            placeholder: 'mL',
          },
          { type: 'date', nameId: 'entryDate', label: 'Data de Entrada' },
          { type: 'date', nameId: 'expireDate', label: 'Validade' },
          {
            type: 'checkbox',
            nameId: 'isPoliceControlled',
            label: 'Controlado pela Polícia Federal',
          },
          {
            type: 'checkbox',
            nameId: 'isArmyControlled',
            label: 'Controlado pelo Exército',
          },
        ],
      },
      {
        tabName: 'Perigos',
        tabId: 'hazards',
        data: this._hazards().map((hazard) => ({
          type: 'checkbox',
          nameId: this.hazardKey(hazard.hazardId),
          label: `${hazard.hazardClass} - ${hazard.hazardName}`,
        })),
      },
    ];
  }

  public getFormGroup(): FormGroup<any> {
    const form = new FormGroup({
      chemicalName: new FormControl('', [
        Validators.required,
        Validators.maxLength(50),
      ]),
      concentration: new FormControl('', [
        Validators.required,
        Validators.maxLength(50),
      ]),
      quantity: new FormControl<number | null>(null, [
        Validators.required,
        Validators.min(0),
        Validators.max(99999999.99),
      ]),
      unit: new FormControl('', [
        Validators.required,
        Validators.maxLength(15),
      ]),
      entryDate: new FormControl('', Validators.required),
      expireDate: new FormControl('', [
        Validators.required,
        afterDateValidator('entryDate', 'deve ser depois da data de entrada.'),
      ]),
      isPoliceControlled: new FormControl(false),
      isArmyControlled: new FormControl(false),
    });

    // Mudar a entrada pode tornar a validade certa ou errada.
    form.controls.entryDate.valueChanges.subscribe(() =>
      form.controls.expireDate.updateValueAndValidity()
    );

    return form;
  }

  public setFormValues(form: FormGroup<any>, chemical?: IChemicalGet): void {
    // Os perigos vêm do banco, por isso os seus campos só existem agora.
    for (const { hazardId } of this._hazards())
      form.setControl(
        this.hazardKey(hazardId),
        new FormControl(chemical?.hazards.includes(hazardId) ?? false)
      );

    if (chemical) form.patchValue(chemical);
  }

  public getRequestBody(
    form: FormGroup<any>,
    chemicalId?: number
  ): IChemicalUpsert {
    const value = form.getRawValue();

    return {
      ...(chemicalId ? { chemicalId } : {}),
      chemicalName: value.chemicalName.trim(),
      concentration: value.concentration.trim(),
      quantity: Number(value.quantity),
      unit: value.unit.trim(),
      isPoliceControlled: !!value.isPoliceControlled,
      isArmyControlled: !!value.isArmyControlled,
      entryDate: value.entryDate,
      expireDate: value.expireDate,
      hazards: this._hazards()
        .map((hazard) => hazard.hazardId)
        .filter((hazardId) => value[this.hazardKey(hazardId)]),
    };
  }

  public async makeEntityUpsertRequest(
    method: 'PUT' | 'POST',
    data: IChemicalUpsert
  ): Promise<boolean> {
    try {
      this._loaderService.setLoading();
      const url =
        method === 'POST'
          ? Constants.CHEMICAL_END_POINT
          : `${Constants.CHEMICAL_END_POINT}/${data.chemicalId}`;
      const res = await this._httpService.makeRequestAsync(method, url, data);

      if (!res || res.error) return false;

      this._notificationService.openNotification(
        new AppNotification(SuccessMessage.saved, 'success')
      );
      this.getEntities();
      return true;
    } catch (error) {
      if (error instanceof HttpErrorResponse && error.status === 409)
        this._notificationService.openNotification(
          new AppNotification(ErrorMessage.chemicalExists)
        );
      else this._notificationService.setFetchErrorNotification();
      return false;
    } finally {
      this._loaderService.setLoading();
    }
  }

  private hazardKey(hazardId: number): string {
    return `hazard${hazardId}`;
  }

  private toDetails(chemical: IChemicalGet): IChemicalDetails {
    const control = [
      chemical.isPoliceControlled ? 'Polícia Federal' : '',
      chemical.isArmyControlled ? 'Exército' : '',
    ].filter(Boolean);
    const hazards = this._hazards()
      .filter((hazard) => chemical.hazards.includes(hazard.hazardId))
      .map((hazard) => hazard.hazardClass);
    const today = Utils.dateFormatter(new Date(), true);

    return {
      chemicalName: chemical.chemicalName,
      concentration: chemical.concentration,
      stock: `${chemical.quantity.toLocaleString('pt-BR')} ${chemical.unit}`,
      control: control.join(' e ') || null,
      hazardClasses: hazards.join(', ') || null,
      expireDate: Utils.dateFormatter(chemical.expireDate),
      // O reagente ainda vale no próprio dia do vencimento.
      expireStatus:
        Utils.dateFormatter(chemical.expireDate, true) < today
          ? 'Vencido'
          : 'No prazo',
      details: chemical,
    };
  }
}
