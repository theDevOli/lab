import { inject, Injectable, signal } from '@angular/core';

import { HttpService } from '../../../core/services/http.service';
import { LoaderService } from '../../../core/services/loader.service';
import { NotificationsService } from '../../../core/services/notifications.service';

import { Utils } from '../../../shared/Utils/Utils';
import { Constants } from '../../../shared/Utils/Constants';
import { IPaymentReportGet } from '../../../shared/api-contracts/IPaymentReportGet.interface';

@Injectable({
  providedIn: 'root',
})
export class PaymentReportService {
  private _httpService = inject(HttpService);
  private _loaderService = inject(LoaderService);
  private _notificationService = inject(NotificationsService);
  private _lastRequest = 0;

  public report = signal<IPaymentReportGet | null>(null);

  public async getReport(
    year: number | null,
    partnerId: string | null
  ): Promise<void> {
    const request = ++this._lastRequest;
    try {
      this._loaderService.setLoading();
      const response =
        await this._httpService.makeRequestAsync<IPaymentReportGet>(
          'GET',
          Constants.PAYMENT_REPORT_END_POINT,
          null,
          { ...(year && { year }), ...(partnerId && { partnerId }) }
        );
      // Uma resposta atrasada não troca o filtro escolhido depois dela.
      if (response?.data && request === this._lastRequest)
        this.report.set(response.data);
    } catch (error) {
      if (request !== this._lastRequest) return;
      // Os números do filtro anterior não podem passar pelos do atual.
      this.report.set(null);
      this._notificationService.setFetchErrorNotification();
    } finally {
      this._loaderService.setLoading();
    }
  }

  public async downloadPdf(
    year: number | null,
    partnerId: string,
    partnerName: string
  ): Promise<void> {
    try {
      this._loaderService.setLoading();
      const name = Utils.normalize(partnerName).replace(/[^a-z0-9]+/g, '-');
      await this._httpService.getDocumentAsync(
        `${Constants.PAYMENT_REPORT_END_POINT}/${partnerId}/PDF${
          year ? `?year=${year}` : ''
        }`,
        `pagamentos-${name}-${year ?? 'todos-os-anos'}`
      );
    } catch (error) {
      this._notificationService.setFetchErrorNotification();
    } finally {
      this._loaderService.setLoading();
    }
  }
}
