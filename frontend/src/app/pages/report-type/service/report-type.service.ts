import { inject, Injectable, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import {
  FormArray,
  FormControl,
  FormGroup,
  ValidatorFn,
  Validators,
} from '@angular/forms';

import { Utils } from '../../../shared/Utils/Utils';
import { Constants } from '../../../shared/Utils/Constants';
import { ErrorMessage } from '../../../shared/Utils/ErrorMessage';
import { SuccessMessage } from '../../../shared/Utils/SuccessMessage';
import { AppNotification } from '../../../shared/models/AppNotification.model';
import { IAnalysisTypeDetails } from '../../../shared/interfaces/IAnalysisTypeDetails.interface';
import {
  IAnalysisParameter,
  IAnalysisTypeGet,
  IAnalysisTypeSave,
  ILegend,
} from '../../../shared/api-contracts/IAnalysisType.interface';

import { HttpService } from '../../../core/services/http.service';
import { LoaderService } from '../../../core/services/loader.service';
import { NotificationsService } from '../../../core/services/notifications.service';

const filled = (max: number): ValidatorFn[] => [
  Validators.required,
  Validators.pattern(/\S/),
  Validators.maxLength(max),
];
const trimToNull = (text: string | null): string | null => text?.trim() || null;

@Injectable({
  providedIn: 'root',
})
export class ReportTypeService {
  private _httpService = inject(HttpService);
  private _loaderService = inject(LoaderService);
  private _notificationService = inject(NotificationsService);

  public entities = signal<IAnalysisTypeDetails[]>([]);

  public async getEntities(): Promise<void> {
    try {
      this._loaderService.setLoading();
      const response = await this._httpService.makeRequestAsync<
        IAnalysisTypeGet[]
      >('GET', Constants.ANALYSIS_TYPE_END_POINT);
      if (!response?.data) return;

      this.entities.set(
        response.data
          .map((type) => this.toDetails(type))
          .sort((a, b) => a.labelName.localeCompare(b.labelName))
      );
    } catch (error) {
      this._notificationService.setFetchErrorNotification();
    } finally {
      this._loaderService.setLoading();
    }
  }

  public getHeader(): string[] {
    return ['Laudo', 'Tipo', 'Amostra', 'Preço', 'Ensaios', 'Layout'];
  }

  public getFormGroup(type?: IAnalysisTypeGet) {
    return new FormGroup({
      labelName: new FormControl(type?.labelName ?? '', filled(100)),
      reportType: new FormControl(type?.reportType ?? '', filled(100)),
      sampleType: new FormControl(type?.sampleType ?? '', filled(100)),
      price: new FormControl<number | null>(type?.price ?? null, [
        Validators.required,
        Validators.min(0),
        Validators.max(999.99),
      ]),
      parameters: new FormArray(
        type
          ? type.parameters.map((parameter) => this.getParameterGroup(parameter))
          : [this.getParameterGroup()],
        Validators.required
      ),
      legends: new FormArray(
        (type?.legends ?? []).map((legend) => this.getLegendGroup(legend))
      ),
    });
  }

  public getParameterGroup(parameter?: IAnalysisParameter) {
    const optional = (value?: string | null) =>
      new FormControl(value ?? '', Validators.maxLength(80));

    return new FormGroup({
      parameterId: new FormControl(parameter?.parameterId ?? null),
      parameterName: new FormControl(
        parameter?.parameterName ?? '',
        filled(80)
      ),
      inputQuantity: new FormControl(parameter?.inputQuantity ?? 1),
      unit: optional(parameter?.unit),
      vmp: optional(parameter?.vmp),
      officialDoc: optional(parameter?.officialDoc),
      equation: optional(parameter?.equation),
    });
  }

  public getLegendGroup(legend?: ILegend) {
    return new FormGroup({
      unit: new FormControl(legend?.unit ?? '', filled(80)),
      description: new FormControl(legend?.description ?? '', filled(200)),
    });
  }

  public getRequestBody(
    form: ReturnType<ReportTypeService['getFormGroup']>
  ): IAnalysisTypeSave {
    const value = form.getRawValue();

    return {
      labelName: value.labelName!.trim(),
      reportType: value.reportType!.trim(),
      sampleType: value.sampleType!.trim(),
      price: Number(value.price),
      legends: value.legends.map((legend) => ({
        unit: legend.unit!.trim(),
        description: legend.description!.trim(),
      })),
      parameters: value.parameters.map((parameter) => {
        const inputQuantity = Number(parameter.inputQuantity);
        return {
          parameterId: parameter.parameterId,
          parameterName: parameter.parameterName!.trim(),
          inputQuantity,
          unit: trimToNull(parameter.unit),
          vmp: trimToNull(parameter.vmp),
          officialDoc: trimToNull(parameter.officialDoc),
          // O ensaio calculado pelo sistema não usa equação.
          equation: inputQuantity === 0 ? null : trimToNull(parameter.equation),
        };
      }),
    };
  }

  // Devolve o motivo quando não salva, e nulo quando salva.
  public async save(
    body: IAnalysisTypeSave,
    catalogId?: number
  ): Promise<string | null> {
    try {
      this._loaderService.setLoading();
      await this._httpService.makeRequestAsync(
        catalogId ? 'PUT' : 'POST',
        catalogId
          ? `${Constants.ANALYSIS_TYPE_END_POINT}/${catalogId}`
          : Constants.ANALYSIS_TYPE_END_POINT,
        body
      );
      this._notificationService.openNotification(
        new AppNotification(SuccessMessage.saved, 'success')
      );
      this.getEntities();
      return null;
    } catch (error) {
      const reason =
        error instanceof HttpErrorResponse && [400, 409].includes(error.status)
          ? error.error?.error?.message
          : null;
      return reason ?? ErrorMessage.fetchError.title;
    } finally {
      this._loaderService.setLoading();
    }
  }

  private toDetails(type: IAnalysisTypeGet): IAnalysisTypeDetails {
    return {
      labelName: type.labelName,
      reportType: type.reportType,
      sampleType: type.sampleType,
      price: Utils.toCash(type.price),
      parameterCount: type.parameters.length,
      layout: type.hasOwnLayout ? 'Próprio' : 'Padrão',
      details: type,
    };
  }
}
