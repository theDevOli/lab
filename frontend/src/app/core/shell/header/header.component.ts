import {
  Component,
  computed,
  effect,
  inject,
  Renderer2,
  signal,
} from '@angular/core';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';

import { HttpService } from '../../services/http.service';
import { AuthenticationService } from '../../services/authentication.service';

import { Constants } from '../../../shared/Utils/Constants';
import { GlobalDataService } from '../../services/global-data.service';
import { IProtocolYearGet } from '../../../shared/api-contracts/IProtocolYearGet.interface';
import { IModalForm } from '../../../shared/interfaces/IModalForm.interface';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { comparePasswordValidator } from '../../../shared/validator/comparePassword.validator';
import { IModelFormData } from '../../../shared/interfaces/IModalFormData.interface';
import { IChangePasswordPost } from '../../../shared/api-contracts/IChangePasswordPost.interface';
import { LoaderService } from '../../services/loader.service';
import { NotificationsService } from '../../services/notifications.service';
import { SuccessMessage } from '../../../shared/Utils/SuccessMessage';
import { AppNotification } from '../../../shared/models/AppNotification.model';
import { ErrorMessage } from '../../../shared/Utils/ErrorMessage';
import { FooterComponent } from '../footer/footer.component';
import { PasswordModalComponent } from '../password-modal/password-modal.component';

interface IMenuLink {
  path: string;
  label: string;
  icon: string;
  visible: boolean;
}

@Component({
  selector: 'app-header',
  standalone: true,
  imports: [
    RouterLink,
    RouterLinkActive,
    FooterComponent,
    PasswordModalComponent,
  ],
  templateUrl: './header.component.html',
  styleUrl: './header.component.scss',
})
export class HeaderComponent {
  private _authService = inject(AuthenticationService);
  private _httpService = inject(HttpService);
  private _loaderService = inject(LoaderService);
  private _notificationService = inject(NotificationsService);
  private _globalDataService = inject(GlobalDataService);
  private _renderer = inject(Renderer2);
  private _router = inject(Router);

  public colorTheme: 'light' | 'dark' =
    localStorage.getItem('theme') === 'dark' ? 'dark' : 'light';
  public auth = this._authService.auth;
  public years: number[] = [];
  public selectedYear = this._globalDataService.year;
  public menuOpen = signal(false);
  public collapsed = signal(localStorage.getItem('painel') === 'recolhido');

  // Cada pessoa vê só as áreas que o seu perfil acessa.
  public menu = computed(() => {
    const permission = this.auth().permission;
    const payments = {
      path: '/pagamentos',
      label: 'Pagamentos',
      icon: 'fa-chart-column',
    };
    const groups: { title?: string; links: IMenuLink[] }[] = [
      {
        links: [
          {
            path: '/protocolo',
            label: 'Protocolo',
            icon: 'fa-table-list',
            visible: permission?.protocol !== null,
          },
          {
            path: '/caixa',
            label: 'Caixa',
            icon: 'fa-sack-dollar',
            visible: permission?.cashFlow !== null,
          },
          { ...payments, visible: this.hasRole('projetista') },
          {
            path: '/reagentes',
            label: 'Reagentes',
            icon: 'fa-flask-vial',
            visible: permission?.chemical !== null,
          },
        ],
      },
      {
        title: 'Cadastro',
        links: [
          {
            path: '/clientes',
            label: 'Clientes',
            icon: 'fa-people-group',
            visible: permission?.client !== null,
          },
          {
            path: '/propriedades',
            label: 'Propriedades',
            icon: 'fa-house-chimney-window',
            visible: permission?.property !== null,
          },
          {
            path: '/tipos-de-laudo',
            label: 'Tipos de laudo',
            icon: 'fa-file-lines',
            visible: !!permission?.protocol,
          },
        ],
      },
      {
        title: 'Parceiros',
        links: [
          {
            path: '/escritorios',
            label: 'Escritórios',
            icon: 'fa-building',
            visible: permission?.partner !== null,
          },
          {
            path: '/parceiros',
            label: 'Parceiros',
            icon: 'fa-handshake',
            visible: permission?.partner !== null,
          },
          {
            ...payments,
            visible:
              permission?.partner !== null &&
              this.hasRole('admin', 'recepção'),
          },
        ],
      },
      {
        title: 'Gestão de Usuários',
        links: [
          {
            path: '/usuarios',
            label: 'Usuários',
            icon: 'fa-users',
            visible: permission?.users !== null,
          },
          {
            path: '/permissoes',
            label: 'Permissão',
            icon: 'fa-id-card',
            visible: permission?.users !== null,
          },
        ],
      },
    ];

    return groups
      .map((group) => ({
        ...group,
        links: group.links.filter((link) => link.visible),
      }))
      .filter((group) => group.links.length > 0);
  });

  public title = signal<string>('Mudar Senha');
  public modalForm = signal<IModalForm[]>([
    {
      tabName: 'Mudar Senha',
      tabId: 'change-password',
      data: [
        {
          type: 'password',
          nameId: 'userPassword',
          label: 'Nova Senha',
          placeholder: '',
        },
        {
          type: 'password',
          nameId: 'confirmPassword',
          label: 'Confirme a Senha',
          placeholder: '',
        },
        {
          type: 'password',
          nameId: 'oldPassword',
          label: 'Senha Antiga',
          placeholder: '',
        },
      ],
    },
  ]);

  public form = signal<FormGroup<any>>(
    new FormGroup(
      {
        userPassword: new FormControl('', Validators.required),
        confirmPassword: new FormControl('', Validators.required),
        oldPassword: new FormControl('', Validators.required),
      },
      { validators: comparePasswordValidator() }
    )
  );

  constructor() {
    this.applyTheme();

    effect(() => {
      // O ano atual aparece mesmo antes do primeiro protocolo dele.
      this.years = [
        ...new Set([
          ...this._globalDataService.years(),
          this.selectedYear(),
        ]),
      ].sort((a, b) => a - b);
    });
  }

  public hasRole(...roles: string[]): boolean {
    return this._authService.hasRole(...roles);
  }

  public toggleCollapsed(): void {
    this.collapsed.set(!this.collapsed());
    localStorage.setItem('painel', this.collapsed() ? 'recolhido' : 'aberto');
  }

  public toggleTheme(): void {
    this.colorTheme = this.colorTheme === 'dark' ? 'light' : 'dark';
    localStorage.setItem('theme', this.colorTheme);
    this.applyTheme();
  }

  private applyTheme(): void {
    this._renderer.setAttribute(
      document.documentElement,
      'data-bs-theme',
      this.colorTheme
    );
  }

  public async getYears(): Promise<void> {
    const response = await this._httpService.makeRequestAsync<
      IProtocolYearGet[]
    >('GET', Constants.PROTOCOL_YEARS_END_POINT);

    if (!response || !response.data) return;
    response.data.forEach((year) => this.years.push(year.year));
  }

  public onChangeYear(event: Event): void {
    const year = (event.target as HTMLSelectElement).value;

    if (!year) return;

    this._globalDataService.setYear(Number(year));
  }

  public onLogout(): void {
    this._authService.logout();
  }

  public onModalSave = async (form: FormGroup): Promise<void> => {
    try {
      this._loaderService.setLoading();
      const userId = this._authService.auth().user?.userId;
      if (!userId) return;
      const body: IChangePasswordPost = {
        userId,
        userPassword: form.get('userPassword')?.value,
        confirmPassword: form.get('confirmPassword')?.value,
        oldPassword: form.get('oldPassword')?.value,
      };

      const response = await this._httpService.makeRequestAsync(
        'POST',
        `${Constants.AUTH_END_POINT}/ChangePassword`,
        body
      );

      if (!response?.error)
        this._notificationService.openNotification(
          new AppNotification(SuccessMessage.changedPassword, 'success')
        );
    } catch (error) {
      if (!this.isLogin) return;

      this._notificationService.openNotification(
        new AppNotification(ErrorMessage.changedPassword, 'error')
      );
    } finally {
      form.reset();
      this._loaderService.setLoading();
    }
  };

  public toggleIcon(input: IModelFormData) {
    const newForm = this.modalForm().map((modal): IModalForm => {
      const data = modal.data.map((d): IModelFormData => {
        if (d.nameId === input.nameId)
          return {
            ...input,
            type: input.type === 'password' ? '' : 'password',
          };
        return d;
      });
      return { ...modal, data };
    });

    this.modalForm.set(newForm);
  }

  public get toSelectYear(): boolean {
    return (
      this._router.url.includes('protocolo') ||
      this._router.url.includes('caixa')
    );
  }

  public get isLogin(): boolean {
    return this._authService.auth().isLogin;
  }

  public get name(): string {
    return this._authService.auth().user?.name!;
  }
}
