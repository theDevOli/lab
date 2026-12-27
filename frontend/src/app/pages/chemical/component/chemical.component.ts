import { Component, inject, OnInit } from '@angular/core';
import { FormGroup } from '@angular/forms';

import { ChemicalService } from '../service/chemical.service';

import { TableComponent } from '../../../core/shell/table/table.component';
import { AuthenticationService } from '../../../core/services/authentication.service';

import { IAction } from '../../../shared/interfaces/IAction.interface';
import { ISetForm } from '../../../shared/interfaces/ISetForm.interface';
import { IComponent } from '../../../shared/interfaces/IComponent.interface';
import { IModalForm } from '../../../shared/interfaces/IModalForm.interface';
import { ISubmitForm } from '../../../shared/interfaces/ISubmitForm.interface';

@Component({
  selector: 'app-chemical',
  standalone: true,
  imports: [TableComponent],
  templateUrl: './chemical.component.html',
})
export class ChemicalComponent implements IComponent, OnInit {
  private _chemicalService = inject(ChemicalService);
  private _authenticationService = inject(AuthenticationService);
  private _method!: 'POST' | 'PUT';

  public datum = this._chemicalService.entities;
  public header: string[] = this._chemicalService.getHeader();
  public actions: IAction[] = [];
  public title = 'Reagentes Químicos';
  public newRecord = 'Novo Reagente';
  public modalForm: IModalForm[] = [];
  public form: FormGroup<any> = this._chemicalService.getFormGroup();
  public permission: boolean | null | undefined =
    this._authenticationService.auth().permission?.chemical;

  ngOnInit(): void {
    this._chemicalService.getEntities();
  }

  onSubmitForm = async (submitForm: ISubmitForm): Promise<boolean> => {
    const { form, data } = submitForm;
    const body = this._chemicalService.getRequestBody(
      form,
      data?.details?.chemicalId
    );

    return this._chemicalService.makeEntityUpsertRequest(this._method, body);
  };

  public onSetForm(formData: ISetForm): void {
    const { method, toUpdateData } = formData;
    this._method = method;
    this.modalForm = this._chemicalService.getModalForm();
    this._chemicalService.setFormValues(this.form, toUpdateData);
  }
}
