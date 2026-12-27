import {
  AfterViewInit,
  ChangeDetectorRef,
  Component,
  ElementRef,
  inject,
  input,
  OnDestroy,
  ViewChild,
} from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormGroup, ReactiveFormsModule } from '@angular/forms';

import { ChipInputComponent } from '../../../../core/shell/chip-input/chip-input.component';
import { GlobalDataService } from '../../../../core/services/global-data.service';
import { PropertyNameService } from '../../../../core/services/property-name.service';

import { ProtocolService } from '../../service/protocol.service';

import { Utils } from '../../../../shared/Utils/Utils';
import { ISetForm } from '../../../../shared/interfaces/ISetForm.interface';
import {
  INpkFormulation,
  IRecommendation,
} from '../../../../shared/interfaces/IRecommendation.interface';
import { ISubmitForm } from '../../../../shared/interfaces/ISubmitForm.interface';
import { IRectification } from '../../../../shared/api-contracts/IRectification.interface';
import { IParameterGet } from '../../../../shared/api-contracts/IParameterGet.interface';
import { IModelFormData } from '../../../../shared/interfaces/IModalFormData.interface';
import { IProtocolDetails } from '../../../../shared/interfaces/IProtocolDetails.interface';

declare var bootstrap: any;

@Component({
  selector: 'app-protocol-modal',
  standalone: true,
  imports: [ReactiveFormsModule, ChipInputComponent, DatePipe],
  templateUrl: './protocol-modal.component.html',
  styleUrl: './protocol-modal.component.scss',
})
export class ProtocolModalComponent implements AfterViewInit, OnDestroy {
  private _changeDetector = inject(ChangeDetectorRef);
  private _protocolService = inject(ProtocolService);
  private _globalDataService = inject(GlobalDataService);
  private _propertyNameService = inject(PropertyNameService);

  // Resolve com `false` quando nada foi salvo, para manter a janela aberta.
  public save =
    input.required<(submitForm: ISubmitForm) => Promise<boolean>>();

  @ViewChild('protocolModal') modalElement!: ElementRef<HTMLElement>;
  @ViewChild('totalPaid') totalPaid?: ElementRef<HTMLInputElement>;

  public data: IProtocolDetails | null = null;
  public form: FormGroup<any> = this._protocolService.getFormGroup();
  public parameters: IParameterGet[] = [];
  public view: 'edit' | 'results' = 'edit';
  public isChangingClient = false;
  public saving = false;
  public isPeriodClosed = false;
  public rectifications: IRectification[] | null = [];

  public catalogOptions = this._globalDataService.catalogOptions;
  public clientOptions = this._globalDataService.clientOptions;
  public propertyOptions = this._globalDataService.propertyOptions;
  public partnerOptions = this._globalDataService.partnerOptions;
  public transactionOptions = this._globalDataService.transactionOptions;
  public cropInput: IModelFormData = {
    type: 'chips',
    nameId: 'crops',
    label: 'Culturas',
  };

  public stages = [
    { key: 'base', label: 'adubação de plantio' },
    { key: 'cover', label: 'adubação de cobertura' },
  ] as const;
  public npkFields = [
    { key: 'formulation', label: 'Fórmula NPK' },
    { key: 'quantityInHa', label: 'Correção (kg/ha)' },
    { key: 'quantityInTarefa', label: 'Correção (kg/tarefa)' },
  ] as const;

  private _modal: any;
  private _opener: HTMLElement | null = null;
  private _section: string | null = null;
  private _initialValues: Record<string, string> = {};
  private _resultNames: string[] = [];
  private _isSaved = false;

  private _onHide = (event: Event) => {
    if (this._isSaved) return;
    if (
      this.saving ||
      (this.pendingChanges > 0 &&
        !confirm('Há alterações não salvas. Deseja sair sem salvar?'))
    )
      event.preventDefault();
  };
  private _onShown = () => {
    if (this._section !== 'payment') return;
    this.totalPaid?.nativeElement.scrollIntoView({ block: 'center' });
    this.totalPaid?.nativeElement.focus();
  };
  private _onHidden = () => {
    this.data = null;
    this._globalDataService.clearClientOptions();
    this._opener?.focus();
  };

  ngAfterViewInit(): void {
    const element = this.modalElement.nativeElement;

    this._modal = new bootstrap.Modal(element);
    element.addEventListener('hide.bs.modal', this._onHide);
    element.addEventListener('shown.bs.modal', this._onShown);
    element.addEventListener('hidden.bs.modal', this._onHidden);
  }

  ngOnDestroy(): void {
    const element = this.modalElement.nativeElement;

    element.removeEventListener('hide.bs.modal', this._onHide);
    element.removeEventListener('shown.bs.modal', this._onShown);
    element.removeEventListener('hidden.bs.modal', this._onHidden);
    this._modal?.dispose();
    Utils.releasePageScroll();
  }

  public async open({ data, toUpdateData, section }: ISetForm): Promise<void> {
    this._opener = document.activeElement as HTMLElement | null;

    if (!data) {
      data = this._protocolService.getBlankProtocol();
      toUpdateData = data.details;
    }

    await this._globalDataService.updateClientAndPropertyOptions(
      data.details.clientId,
      data.clientTaxId
    );

    this.parameters = this._globalDataService
      .parameter()
      .filter(
        (parameter) =>
          parameter.catalogId === data.details.catalogId &&
          parameter.inputQuantity > 0
      );
    this._resultNames = this.parameters.flatMap((parameter) =>
      this.getResultFields(parameter).map((field) => field.name)
    );

    this.form = this._protocolService.setReactiveForm(this.parameters);
    this._protocolService.disableReadOnlyControls(this.form);
    this._protocolService.setValidatorsOnChange(this.form, this._resultNames);
    this.form.patchValue({
      ...this._protocolService.getReportValues(data, toUpdateData),
      clientTaxId: '',
      toUpdateValue: false,
    });
    this._protocolService.setPropertiesOnChange(this.form);
    this._protocolService.setPriceOnChange(this.form);
    this._protocolService.setPaymentValidators(this.form);

    this._globalDataService.setInitChips(this.form.get('crops')?.value);
    this.cropInput = {
      ...this.cropInput,
      placeholder: 'Digite uma cultura...',
      options: this._globalDataService.cropOptions(),
    };

    this.isPeriodClosed = this._protocolService.isPeriodClosed(data.protocolId);
    if (this.isPeriodClosed)
      for (const [name, control] of Object.entries(this.form.controls))
        if (!['totalPaid', 'transactionId', 'paymentDate'].includes(name))
          control.disable({ emitEvent: false });

    this._initialValues = this.getComparableValues();
    this._section = section ?? null;
    this._isSaved = false;
    this.view = 'edit';
    // Uma vaga reservada ainda não tem cliente para mostrar.
    this.isChangingClient = !data.details.clientId;
    this.data = data;

    this.rectifications = [];
    this._changeDetector.detectChanges();
    this._modal?.show();
    await this.loadRectifications(data);
  }

  private async loadRectifications(data: IProtocolDetails): Promise<void> {
    if (!data.details.reportId) return;

    const rectifications = await this._protocolService.getRectifications(
      data.details.reportId
    );
    // A janela pode já estar mostrando outro protocolo.
    if (this.data === data) this.rectifications = rectifications;
  }

  public get isNew(): boolean {
    return !this.data?.protocolId;
  }

  public get heading(): string {
    if (this.isNew) return 'Novo protocolo';

    const name = [this.data?.protocolId, this.data?.clientName]
      .filter((text) => text)
      .join(' · ');
    return this.view === 'results' ? `Resultados · ${name}` : name;
  }

  public get paymentStatus(): string {
    if (this.data?.isPaid === 'Sim') return 'Pago';
    if (this.data?.isPaid === 'Não') return 'Não pago';
    return this.data?.isPaid ?? '';
  }

  // Acompanha o que está sendo digitado, antes de salvar.
  public get balance(): { label: string; isPaid: boolean } | null {
    const price = Number(this.form.get('price')?.value);
    if (!price) return null;

    const missing = price - Number(this.form.get('totalPaid')?.value);
    return missing > 0
      ? { label: `Falta ${Utils.toCash(missing)}`, isPaid: false }
      : { label: 'Pago', isPaid: true };
  }

  public get isCatalogChanged(): boolean {
    return (
      Number(this.form.get('catalogId')?.value) !==
      Number(this.data?.details.catalogId)
    );
  }

  public get pendingChanges(): number {
    return Object.entries(this.getComparableValues()).filter(
      ([key, value]) => value !== this._initialValues[key]
    ).length;
  }

  public get errors(): string[] {
    return Object.entries(this.form.controls)
      .filter(([_key, control]) => control.touched && control.errors)
      .map(
        ([key, control]) =>
          control.errors?.['message'] ??
          `${this._propertyNameService.getPropertyName(
            key
          )}: preencha este campo.`
      )
      .filter((error, index, errors) => errors.indexOf(error) === index);
  }

  // Só estes tipos imprimem o Relatório de Uso de Insumos.
  public get informedCrops(): { cropId: number; name: string }[] {
    // A API só guarda os insumos de um protocolo que já existe.
    return !this.isNew &&
      [2, 3].includes(Number(this.form.get('catalogId')?.value))
      ? this.crops
      : [];
  }

  public get cropNames(): string {
    return this.crops.map(({ name }) => name).join(', ') || 'nenhuma';
  }

  private get crops(): { cropId: number; name: string }[] {
    const options = this._globalDataService.cropOptions();
    return ((this.form.get('crops')?.value as number[]) ?? []).map((cropId) => ({
      cropId,
      name:
        options.find((option) => Number(option.value) === cropId)?.label ?? '',
    }));
  }

  public getInformed(
    cropId: number,
    stage: 'base' | 'cover',
    field: keyof INpkFormulation
  ): string | number {
    return this.findRecommendation(cropId)?.[stage]?.[field] ?? '';
  }

  public onInform(
    cropId: number,
    stage: 'base' | 'cover',
    field: keyof INpkFormulation,
    event: Event
  ): void {
    const text = (event.target as HTMLInputElement).value.trim();
    const value = text === '' ? null : field === 'formulation' ? text : +text;
    const current = this.findRecommendation(cropId);
    const npk = {
      formulation: null,
      quantityInHa: null,
      quantityInTarefa: null,
      ...current?.[stage],
      [field]: value,
    };
    const isEmpty = Object.values(npk).every((item) => item === null);
    const changed: IRecommendation = {
      cropId,
      base: current?.base ?? null,
      cover: current?.cover ?? null,
      [stage]: isEmpty ? null : npk,
    };

    this.setRecommendations([
      ...this.recommendations.filter((item) => item.cropId !== cropId),
      ...(changed.base || changed.cover ? [changed] : []),
    ]);
  }

  private get recommendations(): IRecommendation[] {
    return this.form.get('recommendations')?.value ?? [];
  }

  private findRecommendation(cropId: number): IRecommendation | undefined {
    return this.recommendations.find((item) => item.cropId === cropId);
  }

  private setRecommendations(items: IRecommendation[]): void {
    this.form
      .get('recommendations')
      ?.setValue([...items].sort((a, b) => a.cropId - b.cropId));
  }

  public get propertyLabel(): string {
    const propertyId = this.form.get('propertyId')?.value;
    if (!propertyId) return 'Propriedade não escolhida';
    return (
      this.propertyOptions().find((option) => option.value === propertyId)
        ?.label ??
      this.data?.fullLocation ??
      ''
    );
  }

  public get clientLabel(): string {
    const clientId = this.form.get('clientId')?.value;
    return (
      this.clientOptions().find((option) => option.value === clientId)?.label ??
      `${this.data?.clientTaxId} | ${this.data?.clientName}`
    );
  }

  public get partnerLabel(): string {
    const partnerId = this.form.get('partnerId')?.value;
    if (!partnerId) return 'nenhum';
    return (
      this.partnerOptions().find((option) => option.value === partnerId)
        ?.label ??
      this.data?.partnerName ??
      ''
    );
  }

  public getResultFields(
    parameter: IParameterGet
  ): { name: string; label: string }[] {
    return ['Valor inicial', 'Valor final', 'Volume da amostra']
      .slice(0, parameter.inputQuantity)
      .map((label, index) => ({
        name: `${parameter.parameterId}Value${'ABC'[index]}`,
        label: parameter.inputQuantity === 1 ? 'Valor' : label,
      }));
  }

  public async onSearchClient(event: Event): Promise<void> {
    const term = (event.target as HTMLInputElement).value.trim();
    if (term) await this._globalDataService.searchClientOptions(term);
  }

  public onChangeCatalog(): void {
    const submitForm = { form: this.form, data: this.data };

    if (
      this._protocolService.willEraseResults(submitForm) &&
      !confirm(
        'Trocar o tipo de laudo apaga os resultados já lançados neste protocolo. Deseja continuar?'
      )
    ) {
      this.form.get('catalogId')?.setValue(this.data?.details.catalogId);
      this.form.get('price')?.setValue(this.data?.details.price);
      return;
    }

    // Os resultados digitados são do tipo anterior.
    if (this.isCatalogChanged) {
      for (const name of this._resultNames)
        this.form.get(name)?.setValue(this._initialValues[name]);
      this.onChangeResults();
    }
    // O campo de culturas é recriado conforme o tipo escolhido.
    this._globalDataService.setInitChips(this.form.get('crops')?.value);
  }

  // Só envia os resultados à API quando algum deles mudou.
  public onChangeResults(): void {
    const values = this.getComparableValues();
    const isChanged = this._resultNames.some(
      (name) => values[name] !== this._initialValues[name]
    );
    const control = this.form.get('toUpdateValue');
    if (control?.value !== isChanged) control?.setValue(isChanged);
  }

  public onSetCrops(ids: number[]): void {
    this.form.get('crops')?.setValue(ids);
    this.setRecommendations(
      this.recommendations.filter(({ cropId }) => ids.includes(cropId))
    );
  }

  public setView(view: 'edit' | 'results'): void {
    this.view = view;
    this._changeDetector.detectChanges();

    const element = this.modalElement.nativeElement;
    element.querySelector('.modal-body')?.scrollTo(0, 0);
    element
      .querySelector<HTMLElement>(
        view === 'results' ? '#results input' : '#openResults'
      )
      ?.focus();
  }

  public async onSave(): Promise<void> {
    if (this.saving) return;

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      if (this.form.get('clientId')?.invalid || this.form.get('propertyId')?.invalid)
        this.isChangingClient = true;
      return;
    }

    this.saving = true;
    try {
      this._isSaved = await this.save()({ form: this.form, data: this.data });
    } finally {
      this.saving = false;
    }
    if (this._isSaved) this._modal?.hide();
  }

  private getComparableValues(): Record<string, string> {
    // Campos de apoio, que não são dados do protocolo.
    const ignored = ['toUpdateValue', 'price', 'clientName', 'clientTaxId'];

    return Object.fromEntries(
      Object.entries(this.form.getRawValue())
        .filter(([key]) => !ignored.includes(key))
        .map(([key, value]) => [
          key,
          key === 'recommendations'
            ? JSON.stringify(value ?? [])
            : String(value || (value === 0 ? 0 : '')),
        ])
    );
  }
}
