import {
  Component,
  ElementRef,
  inject,
  input,
  output,
  ViewChild,
} from '@angular/core';
import { FormGroup, ReactiveFormsModule } from '@angular/forms';
import { MatAutocompleteModule } from '@angular/material/autocomplete';
import { MatChipsModule } from '@angular/material/chips';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';

import { IModalForm } from '../../../shared/interfaces/IModalForm.interface';
import { ChipInputComponent } from '../chip-input/chip-input.component';
import { PropertyNameService } from '../../services/property-name.service';
import { NotificationsService } from '../../services/notifications.service';
import { AppNotification } from '../../../shared/models/AppNotification.model';
import { NotificationMessage } from '../../../shared/models/NotificationMessage.model';
import { GlobalDataService } from '../../services/global-data.service';
import { ProtocolService } from '../../../pages/protocol/service/protocol.service';
import { PropertyService } from '../../../pages/property/service/property.service';

declare var bootstrap: any;
@Component({
  selector: 'app-modal',
  standalone: true,
  imports: [
    MatFormFieldModule,
    MatChipsModule,
    MatIconModule,
    MatAutocompleteModule,
    ReactiveFormsModule,
    ChipInputComponent,
  ],
  templateUrl: './modal.component.html',
  styleUrl: './modal.component.scss',
})
export class ModalComponent {
  private _propertyNameService = inject(PropertyNameService);
  private _notificationService = inject(NotificationsService);
  private _globalDataService = inject(GlobalDataService);
  private _protocolService = inject(ProtocolService);
  private _propertyService = inject(PropertyService);

  public modalTitle = input.required<string>();
  public modalForm = input.required<IModalForm[]>();
  public formGroup = input.required<FormGroup<any>>();
  public heading = input.required<string>();
  public saving = input<boolean>(false);
  public formEmitter = output<FormGroup<any>>();

  @ViewChild('myBootstrapModal') myModalElement!: ElementRef;
  private modalInstance: any;

  private _opener: HTMLElement | null = null;
  private _onHidden = () => {
    this._globalDataService.clearClientOptions();
    this._opener?.focus();
  };

  ngAfterViewInit(): void {
    const element = this.myModalElement.nativeElement;

    this.modalInstance = new bootstrap.Modal(element);
    element.addEventListener('hidden.bs.modal', this._onHidden);
  }

  ngOnDestroy(): void {
    const element = this.myModalElement.nativeElement;

    element.removeEventListener('hidden.bs.modal', this._onHidden);
    this.modalInstance?.dispose();
  }

  public open(initialTab: string | null = null): void {
    this._opener = document.activeElement as HTMLElement | null;
    this.selectTab(initialTab);
    this.modalInstance?.show();
  }

  public close(): void {
    this.modalInstance?.hide();
  }

  public saveData(): void {
    const errors = this.setError();

    if (errors.length > 0) {
      const notification = new AppNotification(
        new NotificationMessage(
          'Confira os campos',
          errors.join(' ')
        )
      );
      this._notificationService.openNotification(notification);
      return;
    }
    this.formEmitter.emit(this.formGroup());
  }

  public setError(): string[] {
    const errors: string[] = [];

    if (!this.formGroup().touched) return [];

    if (this.formGroup().errors)
      errors.push('Nova Senha difere de Confirme a Senha');

    for (const [key, control] of Object.entries(this.formGroup().controls)) {
      if (control.errors)
        errors.push(
          `${this._propertyNameService.getPropertyName(key)}: ${
            control.errors['required'] ? 'preencha' : 'corrija'
          } este campo.`
        );
    }

    return errors;
  }

  public onSetCrops(ids: number[]): void {
    this.formGroup()?.get('crops')?.setValue(ids);
  }

  public async getUser(event: Event) {
    const target = event.target as HTMLInputElement;
    const value = target.value;

    if (this.modalTitle() === 'Protocolo' && target.id === 'clientTaxId') {
      await this._globalDataService.setClientOptionsByTaxId(value);
      this._protocolService.resetForm();
    }

    if (this.modalTitle() === 'Propriedades' && target.id === 'clientTaxId') {
      await this._globalDataService.setClientOptionsByTaxId(value);
      this._propertyService.resetPOSTModalForm();
    }
  }

  private selectTab(tabId: string | null): void {
    const element: HTMLElement = this.myModalElement.nativeElement;
    const index = Math.max(
      this.modalForm().findIndex((form) => form.tabId === tabId),
      0
    );

    for (const selector of ['.nav-link', '.tab-pane'])
      element.querySelectorAll(selector).forEach((tab, tabIndex) => {
        tab.classList.toggle('active', tabIndex === index);
        if (selector === '.nav-link')
          tab.setAttribute('aria-selected', String(tabIndex === index));
      });
  }
}
