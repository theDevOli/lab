import { Component, inject, OnInit } from '@angular/core';
import { FormGroup } from '@angular/forms';

import { ReportTypeService } from '../service/report-type.service';
import { ReportTypeModalComponent } from './report-type-modal/report-type-modal.component';

import { TableComponent } from '../../../core/shell/table/table.component';
import { AuthenticationService } from '../../../core/services/authentication.service';

@Component({
  selector: 'app-report-type',
  standalone: true,
  imports: [TableComponent, ReportTypeModalComponent],
  templateUrl: './report-type.component.html',
})
export class ReportTypeComponent implements OnInit {
  private _reportTypeService = inject(ReportTypeService);

  public datum = this._reportTypeService.entities;
  public header = this._reportTypeService.getHeader();
  public title = 'Tipos de Laudo';
  public newRecord = 'Novo Tipo de Laudo';
  // A recepção só consulta; a API recusa a gravação dos outros perfis.
  public permission = inject(AuthenticationService).hasRole('admin', 'químico');
  // A janela própria guarda e envia o formulário no lugar da tabela.
  public form = new FormGroup({});
  public noSubmit = () => {};

  ngOnInit(): void {
    this._reportTypeService.getEntities();
  }
}
