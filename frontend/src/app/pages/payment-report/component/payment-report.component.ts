import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { NgbTooltip } from '@ng-bootstrap/ng-bootstrap';

import { PaymentReportService } from '../service/payment-report.service';

import { AuthenticationService } from '../../../core/services/authentication.service';

import { Utils } from '../../../shared/Utils/Utils';
import { IPaymentTotal } from '../../../shared/api-contracts/IPaymentReportGet.interface';

@Component({
  selector: 'app-payment-report',
  standalone: true,
  imports: [NgbTooltip],
  templateUrl: './payment-report.component.html',
  styleUrl: './payment-report.component.scss',
})
export class PaymentReportComponent implements OnInit {
  private static readonly MAX_BARS = 10;

  private _service = inject(PaymentReportService);

  // O projetista só recebe os próprios dados, então não tem o que escolher.
  public isPartner = inject(AuthenticationService).hasRole('projetista');
  public year = signal<number | null>(new Date().getFullYear());
  public partnerId = signal<string | null>(null);
  public report = this._service.report;
  public toCash = (value: number) => Utils.toCash(value).replace(/^R\$(?=\d)/, 'R$ ');
  public toDate = (value: string) => Utils.dateFormatter(value);

  public years = computed(() =>
    [
      ...new Set([new Date().getFullYear(), ...(this.report()?.years ?? [])]),
    ].sort((a, b) => b - a)
  );

  public partnerOptions = computed(() =>
    [...(this.report()?.partners ?? [])].sort((a, b) =>
      a.label.localeCompare(b.label)
    )
  );

  public pdfPartner = computed(() => {
    const partners = this.report()?.partners ?? [];
    return this.isPartner
      ? partners[0]
      : partners.find(({ partnerId }) => partnerId === this.partnerId());
  });

  public partnerBars = computed(() => {
    const partners = (this.report()?.partners ?? []).filter(
      ({ partnerId }) => !this.partnerId() || partnerId === this.partnerId()
    );
    if (partners.length <= PaymentReportComponent.MAX_BARS) return partners;

    const first = partners.slice(0, PaymentReportComponent.MAX_BARS - 1);
    const others = partners.slice(first.length);
    return [
      ...first,
      {
        label: `Outros ${others.length}`,
        paid: others.reduce((sum, { paid }) => sum + paid, 0),
        pending: others.reduce((sum, { pending }) => sum + pending, 0),
        partnerId: null,
      },
    ];
  });

  public partnerScale = computed(() => this.getScale(this.partnerBars()));
  public periodScale = computed(() =>
    this.getScale(this.report()?.periods ?? [])
  );

  ngOnInit(): void {
    this.load();
  }

  public onChangeYear(event: Event): void {
    this.year.set(Number((event.target as HTMLSelectElement).value) || null);
    this.load();
  }

  public onChangePartner(event: Event): void {
    this.partnerId.set((event.target as HTMLSelectElement).value || null);
    this.load();
  }

  public onDownload(): void {
    const partner = this.pdfPartner();
    if (partner?.partnerId)
      this._service.downloadPdf(this.year(), partner.partnerId, partner.label);
  }

  public describe({ label, paid, pending }: IPaymentTotal): string {
    return `${label}: ${this.toCash(paid)} pago, ${this.toCash(
      pending
    )} pendente`;
  }

  public describeAll(totals: IPaymentTotal[]): string {
    return totals.map((total) => this.describe(total)).join('; ');
  }

  private load(): void {
    this._service.getReport(this.year(), this.partnerId());
  }

  // O topo da escala é um número redondo logo acima da maior barra.
  private getScale(totals: IPaymentTotal[]): number {
    const highest = Math.max(
      ...totals.map(({ paid, pending }) => paid + pending),
      1
    );
    const power = 10 ** Math.floor(Math.log10(highest));
    return [1, 2, 4, 6, 8, 10].find((n) => n * power >= highest)! * power;
  }
}
