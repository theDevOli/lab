import {
  AfterViewInit,
  ChangeDetectorRef,
  Component,
  ElementRef,
  inject,
  OnDestroy,
  ViewChild,
} from '@angular/core';
import { FormGroup, ReactiveFormsModule } from '@angular/forms';

import { ReportTypeService } from '../../service/report-type.service';

import { Utils } from '../../../../shared/Utils/Utils';
import { IAnalysisTypeGet } from '../../../../shared/api-contracts/IAnalysisType.interface';

declare var bootstrap: any;

@Component({
  selector: 'app-report-type-modal',
  standalone: true,
  imports: [ReactiveFormsModule],
  templateUrl: './report-type-modal.component.html',
  // A janela do protocolo define a aparência comum das duas.
  styleUrls: [
    '../../../protocol/component/protocol-modal/protocol-modal.component.scss',
    './report-type-modal.component.scss',
  ],
})
export class ReportTypeModalComponent implements AfterViewInit, OnDestroy {
  private _changeDetector = inject(ChangeDetectorRef);
  private _reportTypeService = inject(ReportTypeService);

  @ViewChild('reportTypeModal') modalElement!: ElementRef<HTMLElement>;

  public type: IAnalysisTypeGet | null = null;
  public form = this._reportTypeService.getFormGroup();
  public saving = false;
  public error: string | null = null;

  public inputOptions = [
    { value: 1, label: 'Um valor' },
    { value: 2, label: 'Valor inicial e final' },
    { value: 3, label: 'Valor inicial, final e volume' },
    { value: 0, label: 'Calculado pelo sistema' },
  ];

  private _modal: any;
  private _opener: HTMLElement | null = null;
  private _initialValue = '';
  private _isSaved = false;

  private _onHide = (event: Event) => {
    if (this._isSaved) return;
    if (
      this.saving ||
      (this.hasChanges &&
        !confirm('Há alterações não salvas. Deseja sair sem salvar?'))
    )
      event.preventDefault();
  };
  private _onHidden = () => this._opener?.focus();

  ngAfterViewInit(): void {
    const element = this.modalElement.nativeElement;

    this._modal = new bootstrap.Modal(element);
    element.addEventListener('hide.bs.modal', this._onHide);
    element.addEventListener('hidden.bs.modal', this._onHidden);
  }

  ngOnDestroy(): void {
    const element = this.modalElement.nativeElement;

    element.removeEventListener('hide.bs.modal', this._onHide);
    element.removeEventListener('hidden.bs.modal', this._onHidden);
    this._modal?.dispose();
    Utils.releasePageScroll();
  }

  public open(type?: IAnalysisTypeGet): void {
    this._opener = document.activeElement as HTMLElement | null;
    this.type = type ?? null;
    this.form = this._reportTypeService.getFormGroup(type);
    this._initialValue = JSON.stringify(this.form.getRawValue());
    this._isSaved = false;
    this.error = null;

    this._changeDetector.detectChanges();
    this.modalElement.nativeElement
      .querySelector('.modal-body')
      ?.scrollTo(0, 0);
    this._modal?.show();
  }

  public get hasChanges(): boolean {
    return JSON.stringify(this.form.getRawValue()) !== this._initialValue;
  }

  // Como o tipo e a amostra aparecem no título do laudo.
  public get heading(): string | null {
    const { reportType, sampleType } = this.form.getRawValue();
    if (!reportType?.trim() || !sampleType?.trim()) return null;

    const withoutPreposition = [
      'Física',
      'Físico-Química',
      'Química',
      'Microbiologia',
    ].includes(reportType.trim());
    return `Análise ${
      withoutPreposition ? '' : 'de '
    }${reportType.trim()} em ${sampleType.trim()}`;
  }

  public getEquationHint(inputQuantity: number | null): string {
    const hints: Record<number, string> = {
      1: 'x é o valor digitado.',
      2: 'i é o inicial, f o final e x é f − i.',
      3: 'i é o inicial, f o final, v o volume e x é f − i.',
    };
    return hints[Number(inputQuantity)];
  }

  public addParameter(): void {
    this.form.controls.parameters.push(
      this._reportTypeService.getParameterGroup()
    );
    this.focusLast('parameter');
  }

  public removeParameter(index: number): void {
    this.form.controls.parameters.removeAt(index);
    this.focus('#addParameter');
  }

  public addLegend(): void {
    this.form.controls.legends.push(this._reportTypeService.getLegendGroup());
    this.focusLast('legend');
  }

  public removeLegend(index: number): void {
    this.form.controls.legends.removeAt(index);
    this.focus('#addLegend');
  }

  public isInvalid(group: FormGroup<any>, name: string): boolean {
    const control = group.get(name);
    return !!control && control.touched && control.invalid;
  }

  public async onSave(): Promise<void> {
    if (this.saving) return;

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.error =
        this.form.controls.parameters.length === 0
          ? 'Cadastre pelo menos um ensaio.'
          : 'Confira os campos destacados.';
      this.focus('input.ng-invalid');
      return;
    }

    this.saving = true;
    try {
      this.error = await this._reportTypeService.save(
        this._reportTypeService.getRequestBody(this.form),
        this.type?.catalogId
      );
    } finally {
      this.saving = false;
    }
    if (this.error) return;

    this._isSaved = true;
    this._modal?.hide();
  }

  private focusLast(kind: 'parameter' | 'legend'): void {
    const { parameters, legends } = this.form.controls;
    const list = kind === 'parameter' ? parameters : legends;
    this.focus(`#${kind}${list.length - 1}`);
  }

  private focus(selector: string): void {
    this._changeDetector.detectChanges();
    this.modalElement.nativeElement
      .querySelector<HTMLElement>(selector)
      ?.focus();
  }
}
