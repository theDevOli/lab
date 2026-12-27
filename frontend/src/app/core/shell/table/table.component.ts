import {
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  input,
  model,
  OnChanges,
  output,
  ViewChild,
} from '@angular/core';
import { FormGroup } from '@angular/forms';

import { ModalComponent } from '../modal/modal.component';
import { GlobalDataService } from '../../services/global-data.service';
import { PaginationComponent } from '../pagination/pagination.component';

import { Utils } from '../../../shared/Utils/Utils';
import { Month } from '../../../shared/types/Month.type';
import { IAction } from '../../../shared/interfaces/IAction.interface';
import { ISetForm } from '../../../shared/interfaces/ISetForm.interface';
import { IModalForm } from '../../../shared/interfaces/IModalForm.interface';
import { IPagination } from '../../../shared/interfaces/IPagination.interface';
import { GlobalService } from '../../services/global.service';
import { ProtocolService } from '../../../pages/protocol/service/protocol.service';

interface ICell {
  key: string;
  value: string;
  badge: string | null;
}

@Component({
  selector: 'app-table',
  standalone: true,
  imports: [PaginationComponent, ModalComponent],
  templateUrl: './table.component.html',
  styleUrl: './table.component.scss',
})
export class TableComponent implements OnChanges {
  private _currentData: any;
  private _globalDataService = inject(GlobalDataService);
  private _globalService = inject(GlobalService);
  private _protocolService = inject(ProtocolService);
  @ViewChild('quantity') quantity!: ElementRef<HTMLInputElement>;
  @ViewChild(ModalComponent) modal!: ModalComponent;
  @ViewChild(PaginationComponent) pagination!: PaginationComponent;

  public onSetForm = output<ISetForm>();
  public month = this._globalDataService.month;
  public cashFlowFilter = this._globalDataService.cashFlowFilter;
  public transactionFilter = this._globalDataService.transactionFilter;
  public months: Month[] = [
    'Jan',
    'Fev',
    'Mar',
    'Abr',
    'Mai',
    'Jun',
    'Jul',
    'Ago',
    'Set',
    'Out',
    'Nov',
    'Dez',
  ];
  public cashFlowOptions = [
    { value: 'all', label: 'Entradas e saídas' },
    { value: 'in', label: 'Entradas' },
    { value: 'out', label: 'Saídas' },
  ];
  public transactions = computed(() => [
    {
      nameId: 'all',
      label: 'Todas as Transações',
      value: 0,
    },
    ...this._globalDataService.transactionOptions(),
  ].filter((option) => option.value !== 1));
  public totalAmount = Utils.toCash(this._globalDataService.totalAmount());

  public header = input.required<string[]>();
  public datum = model.required<any[]>();
  public actions = input.required<IAction[]>();
  public title = input.required<string>();
  public newRecord = input.required<string | null>();
  public modalForm = input.required<IModalForm[]>();
  public form = input.required<FormGroup<any>>();
  public onSubmitForm = input.required<Function>();
  public permission = input.required<boolean | null | undefined>();
  // A tela que tem janela própria a abre ao receber `onSetForm`.
  public hasOwnModal = input(false);
  public stackedKey = input<string | null>(null);
  // Para listas resumidas: busca o registro completo antes de editar.
  public loadDetails = input<((data: any) => Promise<any | null>) | null>(null);
  public filteredDatum: any[] = [];
  public paginatedDatum: any[] = [];
  public searchTerm = '';
  public modalHeading = '';
  public saving = false;
  public reserving = false;
  private _isLoadingDetails = false;

  ngOnChanges(): void {
    this.applyFilter();
  }

  constructor() {
    effect(() => {
      const totalAmount = this._globalDataService.totalAmount();
      this.totalAmount = Utils.toCash(totalAmount);
    });
  }

  // Junta à coluna anterior o campo que só a complementa.
  public getColumns(data: object): (ICell & { detail?: string })[] {
    const cells = this.getCells(data);
    const index = cells.findIndex((cell) => cell.key === this.stackedKey());
    if (index < 1) return cells;

    const detail = cells[index].value;
    return cells
      .map((cell, i) => (i === index - 1 ? { ...cell, detail } : cell))
      .filter((_cell, i) => i !== index);
  }

  public getCells(data: object): ICell[] {
    return Object.entries(data)
      // Um valor nulo ainda ocupa a sua coluna.
      .filter(([_key, value]) => value === null || typeof value !== 'object')
      .map(([key, value]) => ({
        key,
        value: value ?? '-',
        badge: ['isPaid', 'reportStatus', 'isActive', 'expireStatus'].includes(key)
          ? ['Sim', 'Pronto', 'No prazo'].includes(value)
            ? 'done'
            : 'pending'
          : null,
      }));
  }

  public isActionDisabled(action: IAction, data: any): boolean {
    return action.validator !== null && !data.details[action.validator];
  }

  public onFilterSearch(event: Event) {
    this.searchTerm = (event.target as HTMLInputElement).value.trim();
    this.pagination.currentPage.set(1);
    this.applyFilter();
  }

  private applyFilter(): void {
    const term = Utils.normalize(this.searchTerm);
    // CPF, CNPJ e telefone podem ser digitados sem a pontuação.
    const digits = /^[\d\s().\/-]+$/.test(term) ? term.replace(/\D/g, '') : '';

    this.filteredDatum = this.datum().filter((data) =>
      this.getCells(data).some(({ value }) => {
        const text = Utils.normalize(value);
        return (
          text.includes(term) ||
          (digits !== '' && text.replace(/[\s().\/-]/g, '').includes(digits))
        );
      })
    );
  }

  public onAddData(): void {
    this._currentData = null;
    this.modalHeading = this.newRecord() ?? this.title();
    this.form().reset();
    this.onSetForm.emit({ method: 'POST', data: null, toUpdateData: null });
    if (!this.hasOwnModal()) this.modal.open();
  }

  public onSetMonth(month: Month): void {
    this._globalDataService.setMonth(month);
  }

  public async onEditData(data: object, section?: string): Promise<void> {
    const load = this.loadDetails();
    if (load) {
      if (this._isLoadingDetails) return;
      this._isLoadingDetails = true;
      try {
        data = await load(data);
      } finally {
        this._isLoadingDetails = false;
      }
      if (!data) return;
    }

    // As primeiras colunas identificam o registro que está sendo editado.
    this.modalHeading = this.getCells(data)
      .slice(0, this.title() === 'Nível de Permissão' ? 1 : 2)
      .map((cell) => cell.value)
      .join(' · ');
    this.form().reset();

    let updatedData: any = {};

    this._currentData = data;

    for (const [key, value] of Object.entries(data)) {
      if (value && typeof value === 'object' && key !== 'results') {
        for (const [key, valueDetail] of Object.entries(value)) {
          const newValue: any = this.getSanitizedValue(key, valueDetail);
          updatedData = { ...updatedData, ...newValue };
        }
        continue;
      }

      const newValue: any = this.getSanitizedValue(key, value);
      updatedData = { ...updatedData, ...newValue };
    }

    this.onSetForm.emit({
      method: 'PUT',
      data,
      toUpdateData: updatedData,
      section,
    });
    if (!this.hasOwnModal()) this.modal.open();
  }

  private getSanitizedValue(
    key: string,
    value: any
  ): {
    [x: string]: any;
  } {
    let newValue: any = value;

    if (
      typeof value === 'string' &&
      (value.toUpperCase() === 'SIM' || value.toUpperCase() === 'NÃO')
    )
      newValue = value.toUpperCase() === 'SIM' ? true : false;

    if (value === '-') return { [key]: '' };

    // if (
    //   typeof value === 'string' &&
    //   value.includes('R$') &&
    //   !value.includes('protocol')
    // )
    //   newValue = Number(value.replace('R$', '').replace(',', '.'));

    if (key.toUpperCase().includes('DATE') || key.toUpperCase().includes('DAY'))
      newValue = value ? Utils.dateFormatter(value, true) : '';

    return { [key]: newValue };
  }

  public onUpdatePagination(pagination: IPagination): void {
    const { startIndex, endIndex } = pagination;
    const paginated = this.filteredDatum.slice(startIndex, endIndex);
    this.paginatedDatum = paginated;
  }

  public async onModalSave(form: FormGroup<any>): Promise<void> {
    if (this.saving) return;

    this.saving = true;
    try {
      const saved = await this.onSubmitForm()({
        form,
        data: this._currentData,
      });
      if (saved) this.modal.close();
    } finally {
      this.saving = false;
    }
  }

  public onChangeCashFlowFilter(event: Event) {
    const value = (event.target as HTMLSelectElement).value;

    this._globalDataService.setCashFlowFilter(value as 'all' | 'in' | 'out');
  }

  public onChangTransactionFilter(event: Event) {
    const value = (event.target as HTMLSelectElement).value;
    this._globalDataService.setTransactionFilter(Number(value));
  }

  public async addProtocolSpot(event: Event): Promise<void> {
    event.preventDefault();
    // Um clique duplo reservaria as vagas duas vezes.
    if (this.reserving) return;
    const quantity = Number(this.quantity.nativeElement.value);
    if (!Number.isInteger(quantity) || quantity < 1) return;

    this.reserving = true;
    try {
      const ok = await this._globalService.postProtocolRequest(quantity);
      if (ok) {
        this.quantity.nativeElement.value = '';
        const year = this._globalDataService.year();
        await this._protocolService.getEntities(year);
        this._globalDataService.setIsChipDisabled(false);
      }
    } finally {
      this.reserving = false;
    }
  }
}
