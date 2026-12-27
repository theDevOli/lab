import {
  AfterViewInit,
  Component,
  ElementRef,
  inject,
  OnDestroy,
  ViewChild,
} from '@angular/core';

import { GlobalDataService } from '../../../../core/services/global-data.service';
import { ProtocolService } from '../../service/protocol.service';

import { Utils } from '../../../../shared/Utils/Utils';
import { IResultsFile, ResultsCsv } from '../../../../shared/Utils/ResultsCsv';

declare var bootstrap: any;

@Component({
  selector: 'app-results-import',
  standalone: true,
  templateUrl: './results-import.component.html',
  styleUrls: [
    '../protocol-modal/protocol-modal.component.scss',
    './results-import.component.scss',
  ],
})
export class ResultsImportComponent implements AfterViewInit, OnDestroy {
  private _protocolService = inject(ProtocolService);
  private _globalDataService = inject(GlobalDataService);

  @ViewChild('importModal') modalElement!: ElementRef<HTMLElement>;
  @ViewChild('fileInput') fileInput!: ElementRef<HTMLInputElement>;

  public catalogOptions = this._globalDataService.catalogOptions;
  public year = this._globalDataService.year;
  public catalogId: number | null = null;
  public file: IResultsFile | null = null;
  public error: string | null = null;
  public saving = false;

  private _modal: any;
  private _onHide = (event: Event) => {
    if (this.saving) event.preventDefault();
  };

  ngAfterViewInit(): void {
    const element = this.modalElement.nativeElement;
    this._modal = new bootstrap.Modal(element);
    element.addEventListener('hide.bs.modal', this._onHide);
  }

  ngOnDestroy(): void {
    this.modalElement.nativeElement.removeEventListener(
      'hide.bs.modal',
      this._onHide
    );
    this._modal?.dispose();
    Utils.releasePageScroll();
  }

  public open(): void {
    this.catalogId = null;
    this.clearFile();
    this._modal?.show();
  }

  public onChangeCatalog(event: Event): void {
    this.catalogId = Number((event.target as HTMLSelectElement).value) || null;
    this.clearFile();
  }

  public get pendingCount(): number {
    return this.pendingProtocols.length;
  }

  public downloadTemplate(): void {
    const label = this.catalogOptions().find(
      (option) => option.value === this.catalogId
    )?.label;
    const name = Utils.normalize(label).replace(/[^a-z0-9]+/g, '-');
    const url = URL.createObjectURL(
      new Blob(
        [ResultsCsv.buildTemplate(this.parameters, this.pendingProtocols)],
        { type: 'text/csv;charset=utf-8' }
      )
    );
    const link = document.createElement('a');
    link.href = url;
    link.download = `resultados-${name}.csv`;
    link.click();
    URL.revokeObjectURL(url);
  }

  public async onSelectFile(event: Event): Promise<void> {
    const selected = (event.target as HTMLInputElement).files?.[0];
    this.file = null;
    this.error = null;
    if (!selected || !this.catalogId) return;

    this.file = ResultsCsv.read(
      ResultsCsv.decode(await selected.arrayBuffer()),
      this.catalogId,
      this.parameters,
      this._protocolService.entities(),
      this.year()
    );
  }

  public get canImport(): boolean {
    return !this.saving && !!this.file && this.file.errors.length === 0;
  }

  public async onImport(): Promise<void> {
    if (!this.canImport) return;

    this.saving = true;
    try {
      this.error = await this._protocolService.saveResults(
        this.file!.items,
        this.year()
      );
    } finally {
      this.saving = false;
    }
    if (!this.error) this._modal?.hide();
  }

  private get parameters() {
    return this._globalDataService
      .parameter()
      .filter(
        (parameter) =>
          parameter.catalogId === this.catalogId && parameter.inputQuantity > 0
      );
  }

  private get pendingProtocols() {
    return this._protocolService
      .entities()
      .filter(
        (protocol) =>
          protocol.details.catalogId === this.catalogId &&
          !protocol.details.results?.length
      );
  }

  private clearFile(): void {
    this.file = null;
    this.error = null;
    this.fileInput.nativeElement.value = '';
  }
}
