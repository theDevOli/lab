import {
  Component,
  DestroyRef,
  inject,
  OnInit,
  ViewChild,
} from '@angular/core';
import { FormGroup } from '@angular/forms';
import { toObservable } from '@angular/core/rxjs-interop';

import { TableComponent } from '../../../core/shell/table/table.component';
import { GlobalDataService } from '../../../core/services/global-data.service';
import { AuthenticationService } from '../../../core/services/authentication.service';

import { ProtocolService } from '../service/protocol.service';
import { ResultsImportComponent } from './results-import/results-import.component';
import { ProtocolModalComponent } from './protocol-modal/protocol-modal.component';

import { IAction } from '../../../shared/interfaces/IAction.interface';
import { ISetForm } from '../../../shared/interfaces/ISetForm.interface';
import { IComponent } from '../../../shared/interfaces/IComponent.interface';
import { IModalForm } from '../../../shared/interfaces/IModalForm.interface';
import { ISubmitForm } from '../../../shared/interfaces/ISubmitForm.interface';
import { IProtocolDetails } from '../../../shared/interfaces/IProtocolDetails.interface';

@Component({
  selector: 'app-protocol',
  standalone: true,
  imports: [TableComponent, ProtocolModalComponent, ResultsImportComponent],
  templateUrl: './protocol.component.html',
})
export class ProtocolComponent implements IComponent, OnInit {
  private _destroyRef = inject(DestroyRef);
  private _protocolService = inject(ProtocolService);
  private _globalDataService = inject(GlobalDataService);
  private _authenticationService = inject(AuthenticationService);
  private _year = this._globalDataService.year;

  @ViewChild(ProtocolModalComponent) modal!: ProtocolModalComponent;

  public datum = this._protocolService.entities;
  public header = this._protocolService.getHeader();
  public id = 'protocolId';
  public title = 'Protocolo';
  public actions: IAction[] = [
    {
      validator: 'hasResults',
      buttonName: 'Laudo',
      func: (data: IProtocolDetails) => {
        this._protocolService.getReport(data).then();
      },
    },
  ];
  public newRecord = 'Novo Protocolo';
  public form: FormGroup<any> = this._protocolService.getFormGroup();
  // O protocolo usa a sua própria janela, no lugar do modal da tabela.
  public modalForm: IModalForm[] = [];
  public permission: boolean | null | undefined =
    this._authenticationService.auth().permission?.protocol;

  // A lista não traz os resultados: sem isto, salvar apagaria o laudo.
  public loadDetails = (data: IProtocolDetails) =>
    this._protocolService.getEntity(data.protocolId);

  constructor() {
    const year$ = toObservable(this._year);
    const subscription = year$.subscribe(async (year) => {
      await this._protocolService.getEntities(year);
    });

    this._destroyRef.onDestroy(() => subscription.unsubscribe());
  }

  ngOnInit(): void {
    this._globalDataService.setIsChipDisabled(false);

    const user = this._authenticationService.auth().user;

    if (user?.partnerId === null && user?.clientId === null)
      this._globalDataService.cacheData();
    else this._globalDataService.setYearOptions();
  }

  onSubmitForm = async (submitForm: ISubmitForm): Promise<boolean> => {
    const { form, data } = submitForm;

    if (!data?.protocolId) {
      const isSaved = await this._protocolService.makeEntityInsertRequest(
        this._protocolService.getProtocolPostBody(
          form,
          form.get('clientId')?.value,
          form.get('propertyId')?.value
        )
      );
      if (isSaved) await this._protocolService.getEntities(this._year());
      return isSaved;
    }

    const body = this._protocolService.getRequestBody(submitForm);

    return this._protocolService.makeEntityUpdateRequest(body, this._year());
  };

  public onSetForm(formData: ISetForm): Promise<void> {
    return this.modal.open(formData);
  }
}
